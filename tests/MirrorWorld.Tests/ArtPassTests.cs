using MirrorWorld.Core;
using MirrorWorld.Rendering;
using MirrorWorld.World;

namespace MirrorWorld.Tests;

public class ArtPassTests
{
    [Fact]
    public void LevelRenderer_ResolveGroundColumn_SelectsCornersAndInterior()
    {
        const string json = """
        {
          "id": 1, "name": "AutoTile", "tileSize": 32, "columns": 5, "rows": 3,
          "realSpawn": { "col": 2, "row": 1 },
          "mirrorSpawn": { "col": 2, "row": 1 },
          "realLayer": [
            [0, 0, 0, 0, 0],
            [0, 0, 0, 0, 0],
            [0, 1, 1, 1, 0]
          ],
          "mirrorLayer": [
            [0, 1, 1, 1, 0],
            [0, 0, 0, 0, 0],
            [0, 0, 0, 0, 0]
          ]
        }
        """;
        var map = new TileMap(LevelLoader.LoadFromJson(json));

        Assert.Equal(2, LevelRenderer.ResolveGroundColumn(map, WorldId.Real, 1, 2));
        Assert.Equal(1, LevelRenderer.ResolveGroundColumn(map, WorldId.Real, 2, 2));
        Assert.Equal(3, LevelRenderer.ResolveGroundColumn(map, WorldId.Real, 3, 2));
    }

    [Fact]
    public void LevelRenderer_ResolveKeyAndDoorColumns_ReflectAnimationAndUnlockState()
    {
        Assert.Equal(0, LevelRenderer.ResolveKeyColumn(0.0f));
        Assert.Equal(1, LevelRenderer.ResolveKeyColumn(0.4f));
        Assert.Equal(0, LevelRenderer.ResolveKeyColumn(0.7f));

        Assert.Equal(2, LevelRenderer.ResolveDoorColumn(false));
        Assert.Equal(3, LevelRenderer.ResolveDoorColumn(true));
    }

    [Fact]
    public void LevelRenderer_ResolveSpikeColumn_AccountsForMirrorReflection()
    {
        Assert.Equal(0, LevelRenderer.ResolveSpikeColumn("Up", WorldId.Real));
        Assert.Equal(1, LevelRenderer.ResolveSpikeColumn("Down", WorldId.Real));
        Assert.Equal(0, LevelRenderer.ResolveSpikeColumn("Down", WorldId.Mirror));
        Assert.Equal(1, LevelRenderer.ResolveSpikeColumn("Up", WorldId.Mirror));
        Assert.Equal(2, LevelRenderer.ResolveSpikeColumn("Left", WorldId.Real));
        Assert.Equal(3, LevelRenderer.ResolveSpikeColumn("Right", WorldId.Mirror));
    }
}
