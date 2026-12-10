using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public readonly record struct CollisionResult(Vector2 Position, Vector2 Velocity, bool IsGrounded);

public sealed class CollisionResolver
{
    private const float EdgeEpsilon = 0.001f;
    private const float SupportFootInset = 7f;
    private const float OneWayTolerance = 1.5f;
    private const float HorizontalFaceTolerance = 4f;

    public CollisionResult MoveAndCollide(
        TileMap map,
        WorldId world,
        Vector2 position,
        Vector2 size,
        Vector2 velocity,
        float gravitySign,
        float dt,
        bool ignoreOneWay = false)
    {
        ArgumentNullException.ThrowIfNull(map);

        Vector2 previousPos = position;
        Vector2 nextPos = position;
        Vector2 nextVel = velocity;

        nextPos.X += nextVel.X * dt;
        ResolveHorizontal(map, world, size, previousPos, ref nextPos, ref nextVel);

        nextPos.Y += nextVel.Y * dt;
        bool grounded = ResolveVertical(map, world, size, previousPos, gravitySign, ref nextPos, ref nextVel, ignoreOneWay);

        return new CollisionResult(nextPos, nextVel, grounded);
    }

    private static void ResolveHorizontal(
        TileMap map, WorldId world, Vector2 size, Vector2 previousPos, ref Vector2 pos, ref Vector2 vel)
    {
        float maxWorldX = map.Columns * map.TileSize - size.X;
        if (pos.X < 0f)
        {
            pos.X = 0f;
            vel.X = 0f;
        }
        else if (pos.X > maxWorldX)
        {
            pos.X = maxWorldX;
            vel.X = 0f;
        }

        var bounds = new Box2(pos.X, pos.Y + EdgeEpsilon, pos.X + size.X, pos.Y + size.Y - EdgeEpsilon);
        foreach (TileHit hit in map.GetOverlappingTiles(world, bounds))
        {
            if (TileMap.IsOneWayPlatform(hit.Type))
            {
                continue;
            }

            if (vel.X > 0f && previousPos.X + size.X <= hit.Bounds.Min.X + HorizontalFaceTolerance)
            {
                pos.X = MathF.Min(pos.X, hit.Bounds.Min.X - size.X);
                vel.X = 0f;
            }
            else if (vel.X < 0f && previousPos.X >= hit.Bounds.Max.X - HorizontalFaceTolerance)
            {
                pos.X = MathF.Max(pos.X, hit.Bounds.Max.X);
                vel.X = 0f;
            }
        }
    }

    private static bool ResolveVertical(
        TileMap map,
        WorldId world,
        Vector2 size,
        Vector2 previousPos,
        float gravitySign,
        ref Vector2 pos,
        ref Vector2 vel,
        bool ignoreOneWay)
    {
        bool grounded = false;
        var footBounds = new Box2(pos.X + SupportFootInset, pos.Y, pos.X + size.X - SupportFootInset, pos.Y + size.Y);

        foreach (TileHit hit in map.GetOverlappingTiles(world, footBounds))
        {
            if (TileMap.IsOneWayPlatform(hit.Type))
            {
                if (!ignoreOneWay)
                {
                    grounded |= ResolveOneWayVertical(hit.Bounds, size, previousPos, gravitySign, ref pos, ref vel);
                }
                continue;
            }

            if (vel.Y <= 0f && gravitySign > 0f)
            {
                pos.Y = MathF.Max(pos.Y, hit.Bounds.Max.Y);
                vel.Y = 0f;
                grounded = true;
            }
            else if (vel.Y >= 0f && gravitySign < 0f)
            {
                pos.Y = MathF.Min(pos.Y, hit.Bounds.Min.Y - size.Y);
                vel.Y = 0f;
                grounded = true;
            }
        }

        var fullBounds = new Box2(pos.X + EdgeEpsilon, pos.Y, pos.X + size.X - EdgeEpsilon, pos.Y + size.Y);
        foreach (TileHit hit in map.GetOverlappingTiles(world, fullBounds))
        {
            if (TileMap.IsOneWayPlatform(hit.Type))
            {
                continue;
            }

            if (vel.Y > 0f && gravitySign > 0f)
            {
                pos.Y = MathF.Min(pos.Y, hit.Bounds.Min.Y - size.Y);
                vel.Y = 0f;
            }
            else if (vel.Y < 0f && gravitySign < 0f)
            {
                pos.Y = MathF.Max(pos.Y, hit.Bounds.Max.Y);
                vel.Y = 0f;
            }
            else if (!grounded)
            {
                NudgePastLedgeCorner(hit.Bounds, size, previousPos, gravitySign, ref pos);
            }
        }

        return grounded;
    }

    private static void NudgePastLedgeCorner(
        Box2 tile,
        Vector2 size,
        Vector2 previousPos,
        float gravitySign,
        ref Vector2 pos)
    {
        bool tippedFromAbove = gravitySign > 0f
            ? previousPos.Y >= tile.Max.Y - OneWayTolerance && pos.Y < tile.Max.Y
            : previousPos.Y + size.Y <= tile.Min.Y + OneWayTolerance && pos.Y + size.Y > tile.Min.Y;

        if (!tippedFromAbove)
        {
            return;
        }

        float charCenterX = pos.X + size.X * 0.5f;
        pos.X = charCenterX >= tile.Center.X
            ? MathF.Max(pos.X, tile.Max.X)
            : MathF.Min(pos.X, tile.Min.X - size.X);
    }

    private static bool ResolveOneWayVertical(
        Box2 tile,
        Vector2 size,
        Vector2 previousPos,
        float gravitySign,
        ref Vector2 pos,
        ref Vector2 vel)
    {
        if (gravitySign > 0f && vel.Y <= 0f && previousPos.Y >= tile.Max.Y - OneWayTolerance)
        {
            pos.Y = MathF.Max(pos.Y, tile.Max.Y);
            vel.Y = 0f;
            return true;
        }

        if (gravitySign < 0f && vel.Y >= 0f && previousPos.Y + size.Y <= tile.Min.Y + OneWayTolerance)
        {
            pos.Y = MathF.Min(pos.Y, tile.Min.Y - size.Y);
            vel.Y = 0f;
            return true;
        }

        return false;
    }
}
