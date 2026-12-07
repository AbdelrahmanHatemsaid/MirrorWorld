using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class LevelLoaderTests
{
    [Theory]
    [InlineData("assets/levels/level1_first_reflection.json", 1, "First Reflection", 24, 9, WorldId.Real, WorldId.Real, 0, 0)]
    [InlineData("assets/levels/level2_different_ground.json", 2, "Different Ground", 24, 9, WorldId.Real, WorldId.Real, 6, 0)]
    [InlineData("assets/levels/level3_key_below.json", 3, "Key Below", 24, 9, WorldId.Mirror, WorldId.Real, 3, 0)]
    [InlineData("assets/levels/level4_crossroads.json", 4, "Crossroads", 24, 9, WorldId.Mirror, WorldId.Real, 14, 0)]
    [InlineData("assets/levels/level5_mirror_citadel.json", 5, "Mirror Citadel", 44, 11, WorldId.Mirror, WorldId.Real, 30, 3)]
    [InlineData("assets/levels/level6_shattered_span.json", 6, "Shattered Span", 60, 13, WorldId.Real, WorldId.Mirror, 39, 5)]
    [InlineData("assets/levels/level7_abyss_converge.json", 7, "Abyss Converge", 76, 15, WorldId.Mirror, WorldId.Real, 65, 7)]
    public void LoadFromFile_LoadsAllLevelsWithValidSpawnsAndObjects(
        string path,
        int expectedId,
        string expectedName,
        int expectedColumns,
        int expectedRows,
        WorldId expectedKeyWorld,
        WorldId expectedDoorWorld,
        int expectedSpikes,
        int expectedEnemies)
    {
        LevelData level = LevelLoader.LoadFromFile(path);
        var map = new TileMap(level);

        Assert.Equal(expectedId, level.Id);
        Assert.Equal(expectedName, level.Name);
        Assert.Equal(expectedColumns, map.Columns);
        Assert.Equal(expectedRows, map.Rows);
        Assert.Equal(32, map.TileSize);
        Assert.Equal(expectedKeyWorld, level.Key.World);
        Assert.Equal(expectedDoorWorld, level.Door.World);
        Assert.Equal(expectedSpikes, level.Spikes.Length);
        Assert.Equal(expectedEnemies, level.Enemies.Length);
        Assert.False(map.IsSolid(WorldId.Real, map.RealSpawn.Col, map.RealSpawn.Row));
        Assert.False(map.IsSolid(WorldId.Mirror, map.MirrorSpawn.Col, map.MirrorSpawn.Row));
    }

    [Fact]
    public void LoadFromFile_Level5ConfiguresZoomedOutCamera()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level5_mirror_citadel.json");
        Assert.True(level.CameraZoom < 1f && level.CameraZoom >= 0.5f);
    }

    [Fact]
    public void LoadFromFile_Levels6And7_ConfigureProgressivelyZoomedOutCamerasAndMidCheckpoints()
    {
        LevelData level5 = LevelLoader.LoadFromFile("assets/levels/level5_mirror_citadel.json");
        LevelData level6 = LevelLoader.LoadFromFile("assets/levels/level6_shattered_span.json");
        LevelData level7 = LevelLoader.LoadFromFile("assets/levels/level7_abyss_converge.json");

        Assert.True(level7.CameraZoom < level6.CameraZoom && level6.CameraZoom < level5.CameraZoom);
        Assert.True(level7.Columns > level6.Columns && level6.Columns > level5.Columns);

        Assert.Single(level6.Checkpoints);
        Assert.InRange(level6.Checkpoints[0].Col, 20, 40);
        Assert.Single(level7.Checkpoints);
        Assert.InRange(level7.Checkpoints[0].Col, 28, 48);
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
