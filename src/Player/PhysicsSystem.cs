using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Player;

public sealed class PhysicsSystem
{
    private const float FacingDeadzone = 0.01f;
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

        if (input.Jump && character.IsGrounded)
        {
            velocity.Y = GameConstants.JumpSpeed * character.GravitySign;
            character.IsGrounded = false;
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
            clampedDt);

        character.Position = result.Position;
        character.Velocity = result.Velocity;
        character.IsGrounded = result.IsGrounded;
        character.AnimationTime += clampedDt;
    }
}
