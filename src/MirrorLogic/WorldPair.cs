using MirrorWorld.Core;
using MirrorWorld.Player;
using MirrorWorld.World;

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
}
