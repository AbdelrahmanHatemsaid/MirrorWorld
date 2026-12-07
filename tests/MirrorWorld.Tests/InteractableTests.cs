using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class InteractableTests
{
    [Fact]
    public void Key_OnTrigger_SetsContextFlagAndPublishesKeyCollectedEventOnce()
    {
        var context = new GameContext();
        var keyEvents = new List<KeyCollectedEvent>();
        context.EventBus.Subscribe<KeyCollectedEvent>(e => keyEvents.Add(e));

        var key = new Key("key_3", WorldId.Mirror, new Box2(320f, -160f, 352f, -128f));
        var playerBounds = new Box2(325f, -154f, 347f, -128f);

        Assert.True(key.IsTriggeredBy(playerBounds));
        key.OnTrigger(context, context.EventBus);

        Assert.True(key.IsCollected);
        Assert.True(context.KeyCollected);
        Assert.Single(keyEvents);
        Assert.Equal(new KeyCollectedEvent("key_3", WorldId.Mirror), keyEvents[0]);

        // Once collected, key does not re-trigger
        Assert.False(key.IsTriggeredBy(playerBounds));
    }

    [Fact]
    public void Door_RemainsLockedUntilKeyCollectedEvent_ThenPublishesWinOutcome()
    {
        var context = new GameContext();
        var outcomes = new List<LevelOutcomeEvent>();
        context.EventBus.Subscribe<LevelOutcomeEvent>(e => outcomes.Add(e));

        using var door = new Door("door_3", WorldId.Real, new Box2(640f, 96f, 672f, 128f));
        door.SubscribeToKeyEvents(context.EventBus);

        var doorOverlap = new Box2(644f, 96f, 666f, 122f);
        Assert.False(door.IsUnlocked);
        Assert.False(door.IsTriggeredBy(doorOverlap));

        // Direct OnTrigger while locked does nothing
        door.OnTrigger(context, context.EventBus);
        Assert.False(context.LevelFinished);
        Assert.Empty(outcomes);

        // Key collected in Mirror world unlocks Door in Real world via EventBus
        context.EventBus.Publish(new KeyCollectedEvent("key_3", WorldId.Mirror));

        Assert.True(door.IsUnlocked);
        Assert.True(door.IsTriggeredBy(doorOverlap));

        door.OnTrigger(context, context.EventBus);
        Assert.True(context.LevelFinished);
        Assert.True(context.LevelWon);
        Assert.Single(outcomes);
        Assert.True(outcomes[0].Won);
    }

    [Fact]
    public void WinCondition_Level3CrossWorldMirrorKeyUnlocksRealDoor()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level3_key_below.json");
        var map = new TileMap(level);
        var context = new GameContext();
        var outcomes = new List<LevelOutcomeEvent>();
        context.EventBus.Subscribe<LevelOutcomeEvent>(e => outcomes.Add(e));

        using WinCondition win = WinCondition.FromLevel(level, map, context.EventBus);

        // Mirror key is at col 13, row 4; Real door is at col 20, row 5
        Box2 doorCell = map.GetTileBounds(WorldId.Real, level.Door.Col, level.Door.Row);
        Box2 keyCell = map.GetTileBounds(WorldId.Mirror, level.Key.Col, level.Key.Row);
        var realAtDoor = new Box2(doorCell.Min.X + 5f, doorCell.Min.Y, doorCell.Min.X + 27f, doorCell.Min.Y + 26f);
        var mirrorSafe = new Box2(64f, -58f, 86f, -32f);

        // Reaching Real door before collecting Mirror key does not win
        win.Evaluate(realAtDoor, mirrorSafe, context);
        Assert.False(context.LevelFinished);
        Assert.False(win.Door.IsUnlocked);

        // Mirror character collects Mirror key
        var mirrorAtKey = new Box2(keyCell.Min.X + 5f, keyCell.Max.Y - 26f, keyCell.Min.X + 27f, keyCell.Max.Y);
        var realSafe = new Box2(64f, 32f, 86f, 58f);
        win.Evaluate(realSafe, mirrorAtKey, context);
        Assert.True(win.Key.IsCollected);
        Assert.True(win.Door.IsUnlocked);
        Assert.False(context.LevelFinished);

        // Now Real character enters unlocked Real door -> Win!
        win.Evaluate(realAtDoor, mirrorSafe, context);
        Assert.True(context.LevelFinished);
        Assert.True(context.LevelWon);
        Assert.Single(outcomes);
        Assert.True(outcomes[0].Won);

        // Reset restores key, locks door, and clears flags
        win.Reset(context);
        Assert.False(win.Key.IsCollected);
        Assert.False(win.Door.IsUnlocked);
        Assert.False(context.KeyCollected);
        Assert.False(context.LevelFinished);
    }

    [Fact]
    public void Level3_SimulatedJumpsReachBothMirrorKeyPlatformAndRealDoorPlatform()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level3_key_below.json");
        var pair = MirrorWorld.MirrorLogic.WorldPair.FromLevel(level);
        var sync = new MirrorWorld.MirrorLogic.MirrorSyncService();
        var context = new GameContext();
        using WinCondition win = WinCondition.FromLevel(level, pair.Map, context.EventBus);

        // Settle, then jump under Mirror key platform at col 13, row 2 (y=-96)
        pair.Real.Position = new Vector2(360f, 32f);
        pair.Mirror.Position = new Vector2(360f, -58f);
        sync.Step(pair, InputCommand.None, 0.016f);

        sync.Step(pair, new InputCommand(1f, Jump: true, Restart: false), 0.016f);
        for (int i = 0; i < 45; i++)
        {
            sync.Step(pair, new InputCommand(1f, Jump: false, Restart: false), 0.016f);
            win.Evaluate(pair.Real.Bounds, pair.Mirror.Bounds, context);
        }

        Assert.True(win.Key.IsCollected);
        Assert.True(win.Door.IsUnlocked);

        // Walk to Real door platform approach (col 15, x=480) and jump up onto row 6 (y=96)
        pair.Real.Position = new Vector2(480f, 32f);
        pair.Mirror.Position = new Vector2(480f, -58f);
        sync.Step(pair, InputCommand.None, 0.016f);
        sync.Step(pair, new InputCommand(1f, Jump: true, Restart: false), 0.016f);
        for (int i = 0; i < 60; i++)
        {
            sync.Step(pair, new InputCommand(1f, Jump: false, Restart: false), 0.016f);
            win.Evaluate(pair.Real.Bounds, pair.Mirror.Bounds, context);
        }

        Assert.True(context.LevelFinished);
        Assert.True(context.LevelWon);
    }
}
