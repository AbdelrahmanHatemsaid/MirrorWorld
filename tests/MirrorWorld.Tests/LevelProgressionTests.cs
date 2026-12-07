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
        var (pair, hazards, enemies, win, context) = StartLevel("assets/levels/level1_first_reflection.json");
        using (win)
        {
            Assert.Empty(hazards);

            WalkToX(pair, hazards, enemies, win, context, 224f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 45);
            Assert.True(win.Key.IsCollected);

            WalkToX(pair, hazards, enemies, win, context, 672f);
            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    [Fact]
    public void Level2_DifferentGround_IsSolvableFromSpawnWithTimedJumps()
    {
        var (pair, hazards, enemies, win, context) = StartLevel("assets/levels/level2_different_ground.json");
        using (win)
        {
            // Jump cleanly over Real spikes (col 6..7 -> x=192..256) landing at x ~ 280 (before Mirror spikes at x=320)
            WalkToX(pair, hazards, enemies, win, context, 155f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 34);
            Assert.False(context.LevelFinished);

            // Jump under Mirror ceiling spikes (col 10..11 -> x=320..384) onto Real key platform (col 13..15)
            WalkToX(pair, hazards, enemies, win, context, 275f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 52);
            Assert.False(context.LevelFinished);
            Assert.True(win.Key.IsCollected);

            // Walk off platform edge (col 16 -> x=515), drop to floor, then jump over Real spikes (col 17..18) to door_2 (col 21)
            WalkToX(pair, hazards, enemies, win, context, 515f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 38);
            WalkToX(pair, hazards, enemies, win, context, 700f);

            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    [Fact]
    public void Level3_KeyBelow_IsSolvableFromSpawnWithMirrorKeyAndRealDoor()
    {
        var (pair, hazards, enemies, win, context) = StartLevel("assets/levels/level3_key_below.json");
        using (win)
        {
            // Jump over Real spikes (col 7..8 -> x=224..288), landing around x=330
            WalkToX(pair, hazards, enemies, win, context, 185f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 40);
            Assert.False(context.LevelFinished);

            // Jump under Mirror platform (col 11..15), land upside-down, then walk across col 13 to grab key_3
            WalkToX(pair, hazards, enemies, win, context, 355f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 18);
            WalkToX(pair, hazards, enemies, win, context, 525f);
            Assert.False(context.LevelFinished);
            Assert.True(win.Key.IsCollected);

            // Jump onto Real door platform (col 18..21)
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 40);
            WalkToX(pair, hazards, enemies, win, context, 670f);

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

        var (pair, hazards, enemies, win, context) = StartLevel("assets/levels/level4_crossroads.json");
        string lossReason = "";
        context.EventBus.Subscribe<LevelOutcomeEvent>(e => lossReason = $"{e.Reason} (Real={pair.Real.Position}, Mirror={pair.Mirror.Position})");

        using (win)
        {
            // Jump onto Real amber platform (col 5..6 -> x=160..224) before col 7 platform gap
            WalkToX(pair, hazards, enemies, win, context, 95f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 26);
            Assert.False(context.LevelFinished, lossReason);

            // Jump across col 7 platform gap onto Real cols 8..9 (x=256..320) & Mirror cols 9..10 (x=288..352)
            WalkToX(pair, hazards, enemies, win, context, 210f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 22);
            Assert.False(context.LevelFinished, lossReason);

            // Walk off Real col 9 onto floor row 8 (col 10) and wait until grounded before jumping onto Mirror key_4
            WalkToX(pair, hazards, enemies, win, context, 336f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 22);
            Assert.False(context.LevelFinished, lossReason);
            Assert.True(win.Key.IsCollected);

            // Jump across Real col 14 platform gap onto Real cols 15..16 (x=480..544)
            WalkToX(pair, hazards, enemies, win, context, 434f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 20);
            Assert.False(context.LevelFinished);

            // Finale jump onto Real row 5 (col 19..21) + Mirror row 2 (col 17..20) over spikes, then enter door_4
            WalkToX(pair, hazards, enemies, win, context, 525f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 42);
            WalkToX(pair, hazards, enemies, win, context, 690f);

            Assert.True(context.LevelFinished);
            Assert.True(context.LevelWon);
        }
    }

    [Fact]
    public void Level4_PlatformGap_DropsCharacterOntoSpikes()
    {
        var (pair, hazards, enemies, win, context) = StartLevel("assets/levels/level4_crossroads.json");
        using (win)
        {
            WalkToX(pair, hazards, enemies, win, context, 95f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 26);
            Assert.False(context.LevelFinished);

            // Keep walking right into the col 7 gap (stopping at col 7 center x=230 before col 8 platform) -> falls onto spikes
            WalkToX(pair, hazards, enemies, win, context, 232f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);

            Assert.True(context.LevelFinished, $"Real={pair.Real.Position}, Grounded={pair.Real.IsGrounded}, Mirror={pair.Mirror.Position}, GroundedM={pair.Mirror.IsGrounded}");
            Assert.False(context.LevelWon);
        }
    }

    [Fact]
    public void Level5_MirrorCitadel_IsSolvableWithEnemiesGapsAndScrolling()
    {
        var (pair, hazards, enemies, win, context) = StartLevel("assets/levels/level5_mirror_citadel.json");
        string lossReason = "";
        context.EventBus.Subscribe<LevelOutcomeEvent>(e => lossReason = $"{e.Reason} (Real={pair.Real.Position}, Mirror={pair.Mirror.Position})");

        using (win)
        {
            Assert.Equal(3, enemies.Enemies.Count);

            // Jump onto Real row 8 amber platform (col 5..6 -> x=160..224)
            WalkToX(pair, hazards, enemies, win, context, 95f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 26);
            Assert.False(context.LevelFinished, lossReason);

            // Jump across Real col 7 platform gap onto Real col 8..9 (x=256..320) & Mirror col 8..9
            WalkToX(pair, hazards, enemies, win, context, 208f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 22);
            Assert.False(context.LevelFinished, lossReason);

            // Jump across Mirror col 10 gap onto Mirror col 11..12 (x=352..416)
            WalkToX(pair, hazards, enemies, win, context, 304f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 22);
            Assert.False(context.LevelFinished, lossReason);

            // Walk to end of Mirror col 12 / Real col 13, jump onto Real row 7 platform (col 13..14 -> x=416..480)
            WalkToX(pair, hazards, enemies, win, context, 390f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 18);
            Assert.False(context.LevelFinished, lossReason);

            // Jump across Real col 15 gap onto col 16..17, then clear Mirror sentinel bolt while hopping onto col 22
            WalkToX(pair, hazards, enemies, win, context, 464f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 20);
            Assert.False(context.LevelFinished, lossReason);

            // Pause briefly on col 17 so the slower Mirror bolt misses below, then vault over Real sentinel onto col 22
            WalkToX(pair, hazards, enemies, win, context, 560f);
            WaitFrames(pair, hazards, enemies, win, context, frames: 25);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 42);
            WalkToX(pair, hazards, enemies, win, context, 726f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            Assert.False(context.LevelFinished, lossReason);

            // Jump across Real col 23 gap onto Real col 24 / Mirror col 24, collect key_5 at col 23, then jump under Mirror sentinel onto col 29
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 12);
            WalkToX(pair, hazards, enemies, win, context, 774f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            Assert.False(context.LevelFinished, lossReason);
            Assert.True(win.Key.IsCollected);

            // Jump from x~774 over Mirror sentinel (col 25) and spikes (col 27..29) onto Real row 7 col 29..30 / Mirror row 2 col 29
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 44);
            WalkToX(pair, hazards, enemies, win, context, 974f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            Assert.False(context.LevelFinished, lossReason);

            // Cross Real col 31 gap -> col 32 -> col 34..36 high amber platform over third sentinel
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 20);
            WalkToX(pair, hazards, enemies, win, context, 1040f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 22);
            WalkToX(pair, hazards, enemies, win, context, 1168f);
            StepUntilGrounded(pair, hazards, enemies, win, context, moveX: 0f);
            Assert.False(context.LevelFinished, lossReason);

            // Final jump onto Real row 6 col 38..41 (x=1216..1344) and reach door_5 at col 41
            JumpRight(pair, hazards, enemies, win, context, holdMoveFrames: 24);
            WalkToX(pair, hazards, enemies, win, context, 1320f);

            Assert.True(context.LevelFinished, $"Expected win at door_5; last loss={lossReason}; Real={pair.Real.Position}, Mirror={pair.Mirror.Position}");
            Assert.True(context.LevelWon, lossReason);
        }
    }

    private static (WorldPair pair, IReadOnlyList<IHazard> hazards, EnemySystem enemies, WinCondition win, GameContext context)
        StartLevel(string path)
    {
        LevelData level = LevelLoader.LoadFromFile(path);
        WorldPair pair = WorldPair.FromLevel(level);
        IReadOnlyList<IHazard> hazards = HazardEvaluator.BuildFromLevel(level, pair.Map);
        EnemySystem enemies = EnemySystem.FromLevel(level, pair.Map);
        var context = new GameContext();
        WinCondition win = WinCondition.FromLevel(level, pair.Map, context.EventBus);
        StepOnce(pair, hazards, enemies, win, context, InputCommand.None);
        return (pair, hazards, enemies, win, context);
    }

    private static void WalkToX(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        EnemySystem enemies,
        WinCondition win,
        GameContext context,
        float targetX)
    {
        var cmd = new InputCommand(1f, Jump: false, Restart: false);
        for (int i = 0; i < 300 && !context.LevelFinished && pair.Real.Position.X < targetX; i++)
        {
            StepOnce(pair, hazards, enemies, win, context, cmd);
        }
    }

    private static void JumpRight(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        EnemySystem enemies,
        WinCondition win,
        GameContext context,
        int holdMoveFrames)
    {
        StepOnce(pair, hazards, enemies, win, context, new InputCommand(1f, Jump: true, Restart: false));
        for (int i = 1; i < 120 && !context.LevelFinished && (!pair.Real.IsGrounded || !pair.Mirror.IsGrounded); i++)
        {
            float moveX = i < holdMoveFrames ? 1f : 0f;
            StepOnce(pair, hazards, enemies, win, context, new InputCommand(moveX, Jump: false, Restart: false));
        }
    }

    private static void WaitFrames(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        EnemySystem enemies,
        WinCondition win,
        GameContext context,
        int frames)
    {
        for (int i = 0; i < frames && !context.LevelFinished; i++)
        {
            StepOnce(pair, hazards, enemies, win, context, InputCommand.None);
        }
    }

    private static void StepUntilGrounded(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        EnemySystem enemies,
        WinCondition win,
        GameContext context,
        float moveX)
    {
        var cmd = new InputCommand(moveX, Jump: false, Restart: false);
        for (int i = 0; i < 120 && !context.LevelFinished && (!pair.Real.IsGrounded || !pair.Mirror.IsGrounded); i++)
        {
            StepOnce(pair, hazards, enemies, win, context, cmd);
        }
    }

    private static void StepOnce(
        WorldPair pair,
        IReadOnlyList<IHazard> hazards,
        EnemySystem enemies,
        WinCondition win,
        GameContext context,
        InputCommand command)
    {
        var sync = new MirrorSyncService();
        var hazardEval = new HazardEvaluator();

        sync.Step(pair, command, StepDt);
        enemies.Update(StepDt, pair.Map, pair.Real.Bounds, pair.Mirror.Bounds);
        if (!hazardEval.Evaluate(hazards.Concat(enemies.GetActiveHazards()), pair.Map, pair.Real.Bounds, pair.Mirror.Bounds, context))
        {
            win.Evaluate(pair.Real.Bounds, pair.Mirror.Bounds, context);
        }
    }
}
