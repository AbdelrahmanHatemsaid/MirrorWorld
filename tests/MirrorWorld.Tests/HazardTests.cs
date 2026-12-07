using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class HazardTests
{
    [Fact]
    public void Spike_Kills_RespectsForgivingSideInsetAndSpikeReach()
    {
        var cell = new Box2(64f, 32f, 96f, 64f);
        IHazard spike = new Spike(WorldId.Real, cell, SpikeDirection.Up);

        // Touching spike core kills
        Assert.True(spike.Kills(new Box2(70f, 32f, 90f, 58f)));

        // Standing outside side inset (on left edge) does not kill
        Assert.False(spike.Kills(new Box2(44f, 32f, 66f, 58f)));

        // Hovering above spike reach does not kill
        Assert.False(spike.Kills(new Box2(70f, 53f, 90f, 79f)));
    }

    [Fact]
    public void Spike_DownInMirrorWorld_KillsCeilingWalkerAndAllowsSafeJumpUnderneath()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level2_different_ground.json");
        var map = new TileMap(level);
        IReadOnlyList<IHazard> hazards = HazardEvaluator.BuildFromLevel(level, map);

        // Mirror spike at col 10, row 1 (cell x=320..352, y=-64..-32)
        IHazard mirrorSpike = hazards.First(h => h.World == WorldId.Mirror);

        // Character walking along Mirror row 0 ceiling (y=-58..-32) at x=325..347 hits spike
        Assert.True(mirrorSpike.Kills(new Box2(325f, -58f, 347f, -32f)));

        // Character jumping down below spike reach (y=-90..-64) passes safely
        Assert.False(mirrorSpike.Kills(new Box2(325f, -90f, 347f, -64f)));
    }

    [Fact]
    public void HazardEvaluator_Evaluate_PublishesLossEventOnceWhenEitherWorldTouchesSpike()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level2_different_ground.json");
        var map = new TileMap(level);
        IReadOnlyList<IHazard> hazards = HazardEvaluator.BuildFromLevel(level, map);
        var evaluator = new HazardEvaluator();
        var context = new GameContext();
        var events = new List<LevelOutcomeEvent>();
        context.EventBus.Subscribe<LevelOutcomeEvent>(e => events.Add(e));

        // Safe positions in both worlds
        var safeReal = new Box2(64f, 32f, 86f, 58f);
        var safeMirror = new Box2(64f, -58f, 86f, -32f);
        Assert.False(evaluator.Evaluate(hazards, safeReal, safeMirror, context));
        Assert.Empty(events);

        // Real player hits spike at col 6, row 7 (x=192..224, y=32..64)
        var lethalReal = new Box2(198f, 32f, 220f, 58f);
        Assert.True(evaluator.Evaluate(hazards, lethalReal, safeMirror, context));
        Assert.True(context.LevelFinished);
        Assert.False(context.LevelWon);
        Assert.Single(events);
        Assert.False(events[0].Won);

        // Subsequent evaluation after level finished does not duplicate event
        Assert.False(evaluator.Evaluate(hazards, lethalReal, safeMirror, context));
        Assert.Single(events);
    }

    [Fact]
    public void HazardEvaluator_Evaluate_PublishesLossWhenMirrorTouchesHazardWhileRealIsSafe()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level3_key_below.json");
        var map = new TileMap(level);
        IReadOnlyList<IHazard> hazards = HazardEvaluator.BuildFromLevel(level, map);
        var evaluator = new HazardEvaluator();
        var context = new GameContext();
        LevelOutcomeEvent? outcome = null;
        context.EventBus.Subscribe<LevelOutcomeEvent>(e => outcome = e);

        var safeReal = new Box2(64f, 32f, 86f, 58f);
        // Mirror spike at col 13, row 1 (x=416..448, y=-64..-32)
        var lethalMirror = new Box2(422f, -58f, 444f, -32f);

        Assert.True(evaluator.Evaluate(hazards, safeReal, lethalMirror, context));
        Assert.NotNull(outcome);
        Assert.False(outcome.Value.Won);
        Assert.Contains("Mirror", outcome.Value.Reason);
    }
}
