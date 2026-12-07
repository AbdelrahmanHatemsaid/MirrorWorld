using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.World;

namespace MirrorWorld.Tests;

public class LevelProgressionTests
{
    private const float StepDt = 1f / 60f;

    [Fact]
    public void Level1_FirstReflection_IsSolvableFromSpawn()
    {
        var (pair, hazards, win, context) = StartLevel("assets/levels/level1_first_reflection.json");
        using (win)
        {
            Assert.Empty(hazards);

            WalkToX(pair, hazards, win, context, 224f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 45);
            Assert.True(win.Key.IsCollected);

            WalkToX(pair, hazards, win, context, 672f);
            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    [Fact]
    public void Level2_DifferentGround_IsSolvableFromSpawnWithTimedJumps()
    {
        var (pair, hazards, win, context) = StartLevel("assets/levels/level2_different_ground.json");
        using (win)
        {
            // Jump cleanly over Real spikes (col 6..7 -> x=192..256) landing at x ~ 280 (before Mirror spikes at x=320)
            WalkToX(pair, hazards, win, context, 155f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 34);
            Assert.False(context.LevelFinished);

            // Jump under Mirror ceiling spikes (col 10..11 -> x=320..384) onto Real key platform (col 13..15)
            WalkToX(pair, hazards, win, context, 275f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 52);
            Assert.False(context.LevelFinished);
            Assert.True(win.Key.IsCollected);

            // Walk off platform edge (col 16 -> x=515), drop to floor, then jump over Real spikes (col 17..18) to door_2 (col 21)
            WalkToX(pair, hazards, win, context, 515f);
            StepUntilGrounded(pair, hazards, win, context, moveX: 0f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 38);
            WalkToX(pair, hazards, win, context, 700f);

            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    [Fact]
    public void Level3_KeyBelow_IsSolvableFromSpawnWithMirrorKeyAndRealDoor()
    {
        var (pair, hazards, win, context) = StartLevel("assets/levels/level3_key_below.json");
        using (win)
        {
            // Jump over Real spikes (col 7..8 -> x=224..288), landing around x=330
            WalkToX(pair, hazards, win, context, 185f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 40);
            Assert.False(context.LevelFinished);

            // Jump under Mirror platform (col 11..15), land upside-down, then walk across col 13 to grab key_3
            WalkToX(pair, hazards, win, context, 355f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 18);
            WalkToX(pair, hazards, win, context, 525f);
            Assert.False(context.LevelFinished);
            Assert.True(win.Key.IsCollected);

            // Jump onto Real door platform (col 18..21)
            JumpRight(pair, hazards, win, context, holdMoveFrames: 40);
            WalkToX(pair, hazards, win, context, 670f);

            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    [Fact]
    public void Level4_Crossroads_UsesWorldOnlyPlatformsAndIsSolvableFromSpawn()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level4_crossroads.json");
        Assert.Contains(level.RealLayer.SelectMany(r => r), tile => tile == (int)TileType.WorldOnlyPlatform);
        Assert.Contains(level.MirrorLayer.SelectMany(r => r), tile => tile == (int)TileType.WorldOnlyPlatform);

        var (pair, hazards, win, context) = StartLevel("assets/levels/level4_crossroads.json");
        using (win)
        {
            // Jump under Mirror spike at col 4 (x=128..160), landing on Real world-only platform (col 6..8 -> x=192..288)
            WalkToX(pair, hazards, win, context, 100f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 36);
            Assert.False(context.LevelFinished);

            // Hop from Real platform onto Mirror cyan platform (col 10..13 -> x=320..448) to grab key_4
            WalkToX(pair, hazards, win, context, 285f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 40);
            Assert.False(context.LevelFinished);
            Assert.True(win.Key.IsCollected);

            // Walk off Mirror platform (col 14), jump onto Real amber platform (col 14..16 -> x=448..544)
            WalkToX(pair, hazards, win, context, 435f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 24);
            Assert.False(context.LevelFinished);

            // Finale jump onto Real row 5 (col 19..21) + Mirror row 2 (col 17..20) simultaneously, then enter door_4
            WalkToX(pair, hazards, win, context, 525f);
            JumpRight(pair, hazards, win, context, holdMoveFrames: 36);
            WalkToX(pair, hazards, win, context, 690f);

            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    private static (WorldPair pair, IReadOnlyList<IHazard> hazards, WinCondition win, GameContext context)
        StartLevel(string path)
    {
        LevelData level = LevelLoader.LoadFromFile(path);
        WorldPair pair = WorldPair.FromLevel(level);
        IReadOnlyList<IHazard> hazards = HazardEvaluator.BuildFromLevel(level, pair.Map);
        var context = new GameContext();
        WinCondition win = WinCondition.FromLevel(level, pair.Map, context.EventBus);
        StepOnce(pair, hazards, win, context, InputCommand.None);
        return (pair, hazards, win, context);
    }

    private static void WalkToX(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        WinCondition win,
        GameContext context,
        float targetX)
    {
        var cmd = new InputCommand(1f, Jump: false, Restart: false);
        for (int i = 0; i < 300 && !context.LevelFinished && pair.Real.Position.X < targetX; i++)
        {
            StepOnce(pair, hazards, win, context, cmd);
        }
    }

    private static void JumpRight(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        WinCondition win,
        GameContext context,
        int holdMoveFrames)
    {
        StepOnce(pair, hazards, win, context, new InputCommand(1f, Jump: true, Restart: false));
        for (int i = 1; i < 120 && !context.LevelFinished && (!pair.Real.IsGrounded || !pair.Mirror.IsGrounded); i++)
        {
            float moveX = i < holdMoveFrames ? 1f : 0f;
            StepOnce(pair, hazards, win, context, new InputCommand(moveX, Jump: false, Restart: false));
        }
    }

    private static void StepUntilGrounded(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        WinCondition win,
        GameContext context,
        float moveX)
    {
        var cmd = new InputCommand(moveX, Jump: false, Restart: false);
        for (int i = 0; i < 120 && !context.LevelFinished && (!pair.Real.IsGrounded || !pair.Mirror.IsGrounded); i++)
        {
            StepOnce(pair, hazards, win, context, cmd);
        }
    }

    private static void StepOnce(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        WinCondition win,
        GameContext context,
        InputCommand command)
    {
        var sync = new MirrorSyncService();
        var hazardEval = new HazardEvaluator();

        sync.Step(pair, command, StepDt);
        if (!hazardEval.Evaluate(hazards, pair.Real.Bounds, pair.Mirror.Bounds, context))
        {
            win.Evaluate(pair.Real.Bounds, pair.Mirror.Bounds, context);
        }
    }
}
