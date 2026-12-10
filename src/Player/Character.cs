using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Player;

public sealed class Character
{
    public const float DefaultWidth = 22f;
    public const float DefaultHeight = 26f;

    public Character(WorldId world, Vector2 position, float gravitySign)
    {
        World = world;
        Position = position;
        GravitySign = gravitySign >= 0f ? 1f : -1f;
        Size = new Vector2(DefaultWidth, DefaultHeight);
    }

    public WorldId World { get; }
    public float GravitySign { get; }
    public Vector2 Position { get; set; }
    public Vector2 Size { get; }
    public Vector2 Velocity { get; set; }
    public bool IsGrounded { get; set; }
    public bool FacingRight { get; set; } = true;
    public float AnimationTime { get; set; }
    public float DropThroughTimer { get; set; }

    public Box2 Bounds => new(Position, Position + Size);

    public static Character CreateAtSpawn(TileMap map, WorldId world)
    {
        ArgumentNullException.ThrowIfNull(map);
        GridCoord spawn = world == WorldId.Real ? map.RealSpawn : map.MirrorSpawn;
        Box2 cell = map.GetTileBounds(world, spawn.Col, spawn.Row);

        float x = cell.Min.X + (map.TileSize - DefaultWidth) * 0.5f;
        float y = world == WorldId.Real ? cell.Min.Y : cell.Max.Y - DefaultHeight;
        float gravitySign = world == WorldId.Real ? 1f : -1f;
        return new Character(world, new Vector2(x, y), gravitySign);
    }

    public void Reset(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;
        IsGrounded = false;
        FacingRight = true;
        AnimationTime = 0f;
        DropThroughTimer = 0f;
    }
}
