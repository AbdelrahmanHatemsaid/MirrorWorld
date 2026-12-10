using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Player;

public sealed class PhysicsSystem
{
    private const float FacingDeadzone = 0.01f;
    private const float DropThroughDuration = 0.16f;
    private const float DropThroughInitialSpeed = 45f;
    private const float FootProbeInset = 7f;
    private readonly CollisionResolver _resolver;

    public PhysicsSystem(CollisionResolver? resolver = null)
    {
        _resolver = resolver ?? new CollisionResolver();
    }

    public void Step(Character character, InputCommand input, TileMap tileMap, float dt)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(tileMap);

        float clampedDt = Math.Clamp(dt, 0f, GameConstants.MaxDeltaTime);
        Vector2 velocity = character.Velocity;

        float moveX = Math.Clamp(input.MoveX, -1f, 1f);
        velocity.X = moveX * GameConstants.MoveSpeed;
        if (MathF.Abs(velocity.X) > FacingDeadzone)
        {
            character.FacingRight = velocity.X > 0f;
        }

        if (character.DropThroughTimer > 0f)
        {
            character.DropThroughTimer = MathF.Max(0f, character.DropThroughTimer - clampedDt);
        }

        if (input.Jump && character.IsGrounded)
        {
            velocity.Y = GameConstants.JumpSpeed * character.GravitySign;
            character.IsGrounded = false;
            character.DropThroughTimer = 0f;
        }
        else if (input.DropThrough && character.IsGrounded && IsStandingOnOneWayPlatform(character, tileMap))
        {
            character.DropThroughTimer = DropThroughDuration;
            character.IsGrounded = false;
            velocity.Y = -DropThroughInitialSpeed * character.GravitySign;
        }

        velocity.Y -= GameConstants.Gravity * character.GravitySign * clampedDt;
        velocity.Y = character.GravitySign > 0f
            ? MathF.Max(velocity.Y, -GameConstants.MaxFallSpeed)
            : MathF.Min(velocity.Y, GameConstants.MaxFallSpeed);

        CollisionResult result = _resolver.MoveAndCollide(
            tileMap,
            character.World,
            character.Position,
            character.Size,
            velocity,
            character.GravitySign,
            clampedDt,
            ignoreOneWay: character.DropThroughTimer > 0f);

        character.Position = result.Position;
        character.Velocity = result.Velocity;
        character.IsGrounded = result.IsGrounded;
        character.AnimationTime += clampedDt;
    }

    private static bool IsStandingOnOneWayPlatform(Character character, TileMap tileMap)
    {
        float minX = character.Position.X + FootProbeInset;
        float maxX = character.Position.X + character.Size.X - FootProbeInset;
        Box2 probe = character.GravitySign > 0f
            ? new Box2(minX, character.Position.Y - 2f, maxX, character.Position.Y + 1f)
            : new Box2(minX, character.Position.Y + character.Size.Y - 1f, maxX, character.Position.Y + character.Size.Y + 2f);

        bool foundOneWay = false;
        foreach (TileHit hit in tileMap.GetOverlappingTiles(character.World, probe))
        {
            if (!TileMap.IsOneWayPlatform(hit.Type))
            {
                return false;
            }
            foundOneWay = true;
        }
        return foundOneWay;
    }
}
