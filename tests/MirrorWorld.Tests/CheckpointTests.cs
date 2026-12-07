using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class CheckpointTests
{
    [Fact]
    public void CheckpointSystem_ActivatesOnceAndTracksKeyState()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level6_shattered_span.json");
        var map = new TileMap(level);
        CheckpointSystem system = CheckpointSystem.FromLevel(level, map);
        var context = new GameContext();

        Assert.Single(system.Checkpoints);
        Assert.False(system.HasActiveCheckpoint);

        Box2 cpRealCell = map.GetTileBounds(WorldId.Real, 29, 11);
        var farMirror = new Box2(64f, -60f, 86f, -32f);
        context.KeyCollected = true;

        bool activated = system.Evaluate(cpRealCell, farMirror, context);
        Assert.True(activated);
        Assert.True(system.HasActiveCheckpoint);
        Assert.True(system.Checkpoints[0].IsActivated);
        Assert.True(system.KeyCollectedAtCheckpoint);

        // Second evaluation does not re-trigger
        Assert.False(system.Evaluate(cpRealCell, farMirror, context));

        system.Reset();
        Assert.False(system.HasActiveCheckpoint);
        Assert.False(system.Checkpoints[0].IsActivated);
        Assert.False(system.KeyCollectedAtCheckpoint);
    }

    [Fact]
    public void WorldPair_RespawnAt_PlacesCharactersOnSafeRealAndMirrorCheckpointCells()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level6_shattered_span.json");
        WorldPair pair = WorldPair.FromLevel(level);

        pair.RespawnAt(new GridCoord(29, 11), new GridCoord(29, 1));

        Box2 realCell = pair.Map.GetTileBounds(WorldId.Real, 29, 11);
        Box2 mirrorCell = pair.Map.GetTileBounds(WorldId.Mirror, 29, 1);
        Assert.InRange(pair.Real.Position.X, realCell.Min.X, realCell.Max.X);
        Assert.Equal(realCell.Min.Y, pair.Real.Position.Y, precision: 3);
        Assert.InRange(pair.Mirror.Position.X, mirrorCell.Min.X, mirrorCell.Max.X);
        Assert.Equal(mirrorCell.Max.Y, pair.Mirror.Bounds.Max.Y, precision: 3);
    }

    [Fact]
    public void WinCondition_RestoreState_SynchronizesKeyAndDoorStateOnRespawn()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level6_shattered_span.json");
        var map = new TileMap(level);
        var context = new GameContext();
        using WinCondition win = WinCondition.FromLevel(level, map, context.EventBus);

        win.RestoreState(keyCollected: true, context);
        Assert.True(win.Key.IsCollected);
        Assert.True(win.Door.IsUnlocked);
        Assert.True(context.KeyCollected);

        win.RestoreState(keyCollected: false, context);
        Assert.False(win.Key.IsCollected);
        Assert.False(win.Door.IsUnlocked);
        Assert.False(context.KeyCollected);
    }
}
