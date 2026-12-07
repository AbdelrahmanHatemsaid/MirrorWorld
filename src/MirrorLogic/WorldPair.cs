using MirrorWorld.Core;
using MirrorWorld.Player;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.MirrorLogic;

public sealed class WorldPair
{
    public WorldPair(TileMap map, Character real, Character mirror)
    {
        Map = map ?? throw new ArgumentNullException(nameof(map));
        Real = real ?? throw new ArgumentNullException(nameof(real));
        Mirror = mirror ?? throw new ArgumentNullException(nameof(mirror));
    }

    public TileMap Map { get; }
    public Character Real { get; }
    public Character Mirror { get; }

    public static WorldPair FromLevel(LevelData level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var map = new TileMap(level);
        var real = Character.CreateAtSpawn(map, WorldId.Real);
        var mirror = Character.CreateAtSpawn(map, WorldId.Mirror);
        return new WorldPair(map, real, mirror);
    }

    public Character GetCharacter(WorldId world) =>
        world == WorldId.Real ? Real : Mirror;

    public void ResetToSpawns()
    {
        var spawnedReal = Character.CreateAtSpawn(Map, WorldId.Real);
        var spawnedMirror = Character.CreateAtSpawn(Map, WorldId.Mirror);
        Real.Reset(spawnedReal.Position);
        Mirror.Reset(spawnedMirror.Position);
    }

    public void RespawnAt(GridCoord realCell, GridCoord mirrorCell)
    {
        Box2 realBox = Map.GetTileBounds(WorldId.Real, realCell.Col, realCell.Row);
        Box2 mirrorBox = Map.GetTileBounds(WorldId.Mirror, mirrorCell.Col, mirrorCell.Row);

        float realX = realBox.Min.X + (Map.TileSize - Character.DefaultWidth) * 0.5f;
        float mirrorX = mirrorBox.Min.X + (Map.TileSize - Character.DefaultWidth) * 0.5f;

        Real.Reset(new OpenTK.Mathematics.Vector2(realX, realBox.Min.Y));
        Mirror.Reset(new OpenTK.Mathematics.Vector2(mirrorX, mirrorBox.Max.Y - Character.DefaultHeight));
    }
}
