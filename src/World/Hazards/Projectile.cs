using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class Projectile : IHazard
{
    public const float HitboxRadius = 5f;

    public Projectile(WorldId world, Vector2 position, Vector2 velocity)
    {
        World = world;
        Position = position;
        Velocity = velocity;
    }

    public WorldId World { get; }
    public Vector2 Position { get; private set; }
    public Vector2 Velocity { get; }
    public bool IsActive { get; private set; } = true;

    public Box2 Bounds => new(
        Position.X - HitboxRadius,
        Position.Y - HitboxRadius,
        Position.X + HitboxRadius,
        Position.Y + HitboxRadius);

    public void Update(float dt, TileMap map)
    {
        if (!IsActive)
        {
            return;
        }

        Position += Velocity * dt;
        float worldW = map.Columns * map.TileSize;
        float worldH = map.Rows * map.TileSize;
        if (Position.X < 0f || Position.X > worldW
            || (World == WorldId.Real && (Position.Y < 0f || Position.Y > worldH))
            || (World == WorldId.Mirror && (Position.Y > 0f || Position.Y < -worldH)))
        {
            IsActive = false;
            return;
        }

        int col = (int)MathF.Floor(Position.X / map.TileSize);
        int row = World == WorldId.Real
            ? map.Rows - 1 - (int)MathF.Floor(Position.Y / map.TileSize)
            : (int)MathF.Floor(-Position.Y / map.TileSize);

        TileType tile = map.GetTile(World, col, row);
        if (tile != TileType.Empty && !TileMap.IsOneWayPlatform(tile))
        {
            IsActive = false;
        }
    }

    public bool Kills(Box2 characterBounds)
    {
        if (!IsActive)
        {
            return false;
        }

        Box2 box = Bounds;
        return box.Min.X < characterBounds.Max.X && box.Max.X > characterBounds.Min.X
            && box.Min.Y < characterBounds.Max.Y && box.Max.Y > characterBounds.Min.Y;
    }
}
