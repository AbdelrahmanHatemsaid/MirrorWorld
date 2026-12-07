using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public enum SpikeDirection
{
    Up,
    Down,
    Left,
    Right
}

public sealed class Spike : IHazard
{
    public const float SideInset = 4f;
    public const float Reach = 20f;

    public Spike(WorldId world, Box2 cellBounds, SpikeDirection direction)
    {
        World = world;
        Direction = direction;
        Hitbox = ComputeHitbox(cellBounds, direction);
    }

    public WorldId World { get; }
    public SpikeDirection Direction { get; }
    public Box2 Hitbox { get; }

    public static Spike FromData(SpikeData data, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        SpikeDirection direction = Enum.TryParse<SpikeDirection>(data.Direction, ignoreCase: true, out var parsed)
            ? parsed
            : SpikeDirection.Up;
        Box2 cell = map.GetTileBounds(data.World, data.Col, data.Row);
        return new Spike(data.World, cell, direction);
    }

    public bool Kills(Box2 characterBounds) =>
        Hitbox.Min.X < characterBounds.Max.X &&
        Hitbox.Max.X > characterBounds.Min.X &&
        Hitbox.Min.Y < characterBounds.Max.Y &&
        Hitbox.Max.Y > characterBounds.Min.Y;

    private static Box2 ComputeHitbox(Box2 cell, SpikeDirection direction) => direction switch
    {
        SpikeDirection.Up => new Box2(cell.Min.X + SideInset, cell.Min.Y, cell.Max.X - SideInset, cell.Min.Y + Reach),
        SpikeDirection.Down => new Box2(cell.Min.X + SideInset, cell.Max.Y - Reach, cell.Max.X - SideInset, cell.Max.Y),
        SpikeDirection.Left => new Box2(cell.Max.X - Reach, cell.Min.Y + SideInset, cell.Max.X, cell.Max.Y - SideInset),
        SpikeDirection.Right => new Box2(cell.Min.X, cell.Min.Y + SideInset, cell.Min.X + Reach, cell.Max.Y - SideInset),
        _ => cell
    };
}
