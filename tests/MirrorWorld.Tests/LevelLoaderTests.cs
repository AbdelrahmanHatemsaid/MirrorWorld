using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class LevelLoaderTests
{
    [Theory]
    [InlineData("assets/levels/level1_first_reflection.json", 1, "First Reflection", WorldId.Real, WorldId.Real, 0)]
    [InlineData("assets/levels/level2_different_ground.json", 2, "Different Ground", WorldId.Real, WorldId.Real, 6)]
    [InlineData("assets/levels/level3_key_below.json", 3, "Key Below", WorldId.Mirror, WorldId.Real, 3)]
    [InlineData("assets/levels/level4_crossroads.json", 4, "Crossroads", WorldId.Mirror, WorldId.Real, 9)]
    public void LoadFromFile_LoadsAllFourLevelsWithValidSpawnsAndObjects(
        string path,
        int expectedId,
        string expectedName,
        WorldId expectedKeyWorld,
        WorldId expectedDoorWorld,
        int expectedSpikes)
    {
        LevelData level = LevelLoader.LoadFromFile(path);
        var map = new TileMap(level);

        Assert.Equal(expectedId, level.Id);
        Assert.Equal(expectedName, level.Name);
        Assert.Equal(24, map.Columns);
        Assert.Equal(9, map.Rows);
        Assert.Equal(32, map.TileSize);
        Assert.Equal(expectedKeyWorld, level.Key.World);
        Assert.Equal(expectedDoorWorld, level.Door.World);
        Assert.Equal(expectedSpikes, level.Spikes.Length);
        Assert.False(map.IsSolid(WorldId.Real, map.RealSpawn.Col, map.RealSpawn.Row));
        Assert.False(map.IsSolid(WorldId.Mirror, map.MirrorSpawn.Col, map.MirrorSpawn.Row));
    }

    [Fact]
    public void TileMap_GetTileBounds_MapsRealAboveZeroAndMirrorBelowZero()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        var map = new TileMap(level);

        Box2 realFloor = map.GetTileBounds(WorldId.Real, 1, 8);
        Assert.Equal(new Box2(32f, 0f, 64f, 32f), realFloor);

        Box2 mirrorFloor = map.GetTileBounds(WorldId.Mirror, 1, 0);
        Assert.Equal(new Box2(32f, -32f, 64f, 0f), mirrorFloor);

        Assert.Equal(new Vector2(64f, 32f), map.GetSpawnPosition(WorldId.Real));
        Assert.Equal(new Vector2(64f, -64f), map.GetSpawnPosition(WorldId.Mirror));
    }

    [Fact]
    public void TileMap_GetOverlappingSolidTiles_ReturnsOnlyIntersectingSolidCells()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        var map = new TileMap(level);

        var probe = new Box2(40f, -2f, 70f, 10f);
        List<Box2> hits = map.GetOverlappingSolidTiles(WorldId.Real, probe);

        Assert.Equal(2, hits.Count);
        Assert.Contains(new Box2(32f, 0f, 64f, 32f), hits);
        Assert.Contains(new Box2(64f, 0f, 96f, 32f), hits);
    }

    [Fact]
    public void LoadFromJson_ThrowsOnInvalidDimensionsOrOutOfBoundsSpawn()
    {
        const string badRowsJson = """
        {
          "id": 1, "name": "Bad", "tileSize": 32, "columns": 2, "rows": 2,
          "realSpawn": { "col": 0, "row": 0 },
          "mirrorSpawn": { "col": 0, "row": 0 },
          "realLayer": [[0, 0]],
          "mirrorLayer": [[0, 0], [0, 0]]
        }
        """;
        Assert.Throws<InvalidDataException>(() => LevelLoader.LoadFromJson(badRowsJson));

        const string badSpawnJson = """
        {
          "id": 1, "name": "BadSpawn", "tileSize": 32, "columns": 2, "rows": 2,
          "realSpawn": { "col": 5, "row": 0 },
          "mirrorSpawn": { "col": 0, "row": 0 },
          "realLayer": [[0, 0], [1, 1]],
          "mirrorLayer": [[1, 1], [0, 0]]
        }
        """;
        Assert.Throws<InvalidDataException>(() => LevelLoader.LoadFromJson(badSpawnJson));
    }
}
