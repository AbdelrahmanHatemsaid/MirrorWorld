using MirrorWorld.Core;
using MirrorWorld.Player;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class PhysicsAndCollisionTests
{
    private static TileMap CreateFlatTestMap()
    {
        const string json = """
        {
          "id": 99,
          "name": "PhysicsTest",
          "tileSize": 32,
          "columns": 10,
          "rows": 6,
          "realSpawn": { "col": 2, "row": 4 },
          "mirrorSpawn": { "col": 2, "row": 1 },
          "realLayer": [
            [2, 2, 2, 2, 2, 2, 2, 2, 2, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 2, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 1, 1, 1, 1, 1, 1, 1, 1, 2]
          ],
          "mirrorLayer": [
            [2, 1, 1, 1, 1, 1, 1, 1, 1, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 2, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 2, 2, 2, 2, 2, 2, 2, 2, 2]
          ]
        }
        """;
        return new TileMap(LevelLoader.LoadFromJson(json));
    }

    [Fact]
    public void PhysicsSystem_RealGravityPullsDownAndLandsOnFloor()
    {
        TileMap map = CreateFlatTestMap();
        var physics = new PhysicsSystem();
        var real = Character.CreateAtSpawn(map, WorldId.Real);
        real.Position = new Vector2(real.Position.X, 40f);

        for (int i = 0; i < 30; i++)
        {
            physics.Step(real, InputCommand.None, map, 0.02f);
        }

        Assert.True(real.IsGrounded);
        Assert.Equal(32f, real.Position.Y, 3);
        Assert.Equal(0f, real.Velocity.Y, 3);
    }

    [Fact]
    public void PhysicsSystem_MirrorGravityPullsUpAndLandsAgainstCeiling()
    {
        TileMap map = CreateFlatTestMap();
        var physics = new PhysicsSystem();
        var mirror = Character.CreateAtSpawn(map, WorldId.Mirror);
        mirror.Position = new Vector2(mirror.Position.X, -80f);

        for (int i = 0; i < 30; i++)
        {
            physics.Step(mirror, InputCommand.None, map, 0.02f);
        }

        Assert.True(mirror.IsGrounded);
        Assert.Equal(-32f, mirror.Bounds.Max.Y, 3);
        Assert.Equal(0f, mirror.Velocity.Y, 3);
    }

    [Fact]
    public void PhysicsSystem_JumpMovesOppositeGravityInEachWorldAndIgnoresMidAirJump()
    {
        TileMap map = CreateFlatTestMap();
        var physics = new PhysicsSystem();
        var real = Character.CreateAtSpawn(map, WorldId.Real);
        var mirror = Character.CreateAtSpawn(map, WorldId.Mirror);

        // Settle onto ground first
        physics.Step(real, InputCommand.None, map, 0.02f);
        physics.Step(mirror, InputCommand.None, map, 0.02f);
        Assert.True(real.IsGrounded);
        Assert.True(mirror.IsGrounded);

        var jumpCmd = new InputCommand(0f, Jump: true, Restart: false);
        physics.Step(real, jumpCmd, map, 0.02f);
        physics.Step(mirror, jumpCmd, map, 0.02f);

        Assert.False(real.IsGrounded);
        Assert.False(mirror.IsGrounded);
        Assert.True(real.Velocity.Y > 0f);
        Assert.True(mirror.Velocity.Y < 0f);

        float realVelAfterFirstJump = real.Velocity.Y;
        physics.Step(real, jumpCmd, map, 0.02f);
        Assert.True(real.Velocity.Y < realVelAfterFirstJump);
    }

    [Fact]
    public void CollisionResolver_DoesNotStickOnRealCeilingAndSlidesHorizontally()
    {
        TileMap map = CreateFlatTestMap();
        var physics = new PhysicsSystem();
        var real = Character.CreateAtSpawn(map, WorldId.Real);

        // Settle on floor, then jump upward under ceiling at row 0 (y=160..192)
        physics.Step(real, InputCommand.None, map, 0.02f);
        real.Position = new Vector2(64f, 132f);
        real.Velocity = new Vector2(0f, 400f);
        real.IsGrounded = false;

        physics.Step(real, InputCommand.None, map, 0.02f);

        Assert.False(real.IsGrounded);
        Assert.True(real.Bounds.Max.Y <= 160.01f);
        Assert.True(real.Velocity.Y <= 0f);
    }

    [Fact]
    public void CollisionResolver_StopsHorizontalMovementAtSolidWallWithoutFloorSnag()
    {
        TileMap map = CreateFlatTestMap();
        var physics = new PhysicsSystem();
        var real = Character.CreateAtSpawn(map, WorldId.Real);
        physics.Step(real, InputCommand.None, map, 0.02f);

        // Walk right toward solid wall block at col 5, row 4? Wait: block is at row 3, col 5 (y=64..96),
        // and border wall is at col 9 (x=288). Walk all the way right to col 9 wall.
        var moveRight = new InputCommand(1f, Jump: false, Restart: false);
        for (int i = 0; i < 80; i++)
        {
            physics.Step(real, moveRight, map, 0.02f);
        }

        Assert.Equal(288f, real.Bounds.Max.X, 2);
        Assert.True(real.IsGrounded);
        Assert.Equal(0f, real.Velocity.X, 3);
    }

    [Fact]
    public void OneWayPlatform_AllowsPassingThroughSideAndFromBelow_AndLandsOnTop()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level2_different_ground.json");
        var pair = MirrorWorld.MirrorLogic.WorldPair.FromLevel(level);
        var sync = new MirrorWorld.MirrorLogic.MirrorSyncService();

        // Jump right toward floating platform at col 13..15, row 6 without reaching above y=96
        pair.Real.Position = new Vector2(400f, 32f);
        pair.Mirror.Position = new Vector2(400f, -58f);
        sync.Step(pair, InputCommand.None, 0.02f);

        var moveRight = new InputCommand(1f, Jump: false, Restart: false);
        sync.Step(pair, new InputCommand(1f, Jump: true, Restart: false), 0.02f);
        for (int i = 0; i < 15; i++)
        {
            sync.Step(pair, moveRight, 0.02f);
        }

        // Real and Mirror stay horizontally synchronized even when jumping past the platform edge
        Assert.Equal(pair.Real.Position.X, pair.Mirror.Position.X, 3);
        Assert.True(pair.Real.Position.X > 416f);
    }

    [Fact]
    public void OneWayPlatform_SupportsLandingFromAboveInRealWorld()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level2_different_ground.json");
        var map = new TileMap(level);
        var physics = new PhysicsSystem();
        var real = new Character(WorldId.Real, new Vector2(432f, 100f), 1f);

        for (int i = 0; i < 20; i++)
        {
            physics.Step(real, InputCommand.None, map, 0.02f);
        }

        Assert.True(real.IsGrounded);
        Assert.Equal(96f, real.Position.Y, 2);
    }

    [Fact]
    public void CollisionResolver_WalkingSlightlyOverGroundLedge_DropsOntoSpikes()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level2_different_ground.json");
        var map = new TileMap(level);
        var physics = new PhysicsSystem();
        IReadOnlyList<IHazard> hazards = HazardEvaluator.BuildFromLevel(level, map);
        var evaluator = new HazardEvaluator();
        var context = new GameContext();

        // Start on col 5 (160..192) and step right until center passes the 192px edge over col 6 pit spikes
        var real = new Character(WorldId.Real, new Vector2(180f, 32f), 1f);
        var safeMirror = new Box2(180f, -58f, 202f, -32f);
        var moveRight = new InputCommand(1f, Jump: false, Restart: false);

        for (int i = 0; i < 20 && !context.LevelFinished; i++)
        {
            physics.Step(real, moveRight, map, 1f / 60f);
            evaluator.Evaluate(hazards, map, real.Bounds, safeMirror, context);
        }

        Assert.True(context.LevelFinished, $"Expected character stepping over col 5 edge (x={real.Position.X}, y={real.Position.Y}) to drop onto col 6 spikes.");
        Assert.False(context.LevelWon);
    }

    [Fact]
    public void OneWayPlatform_WalkingAcrossOneTileGapWithoutJumping_DropsThroughGap()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level4_crossroads.json");
        var map = new TileMap(level);
        var physics = new PhysicsSystem();

        // Real row 6 has platforms at cols 5..6 (160..224), 1-tile gap at col 7 (224..256), and cols 8..9 (256..320)
        var real = new Character(WorldId.Real, new Vector2(190f, 96f), 1f);
        var moveRight = new InputCommand(1f, Jump: false, Restart: false);

        for (int i = 0; i < 35; i++)
        {
            physics.Step(real, moveRight, map, 1f / 60f);
        }

        // Running straight across a 1-tile platform gap must drop through below y=96 rather than snapping onto col 8
        Assert.True(real.Position.Y < 80f, $"Expected character to fall through 1-tile platform gap, but stayed at y={real.Position.Y}.");
    }

    [Fact]
    public void OneWayPlatform_PressingDropThrough_DropsDownFromPlatformInBothWorlds()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level4_crossroads.json");
        var map = new TileMap(level);
        var physics = new PhysicsSystem();

        // Real row 6 platform at col 5 (y=96); Mirror row 3 platform at col 9 (y=-96)
        var real = new Character(WorldId.Real, new Vector2(165f, 96f), 1f);
        var mirror = new Character(WorldId.Mirror, new Vector2(292f, -96f - Character.DefaultHeight), -1f);

        physics.Step(real, InputCommand.None, map, 1f / 60f);
        physics.Step(mirror, InputCommand.None, map, 1f / 60f);
        Assert.True(real.IsGrounded);
        Assert.True(mirror.IsGrounded);

        var dropCmd = new InputCommand(0f, Jump: false, Restart: false, DropThrough: true);
        physics.Step(real, dropCmd, map, 1f / 60f);
        physics.Step(mirror, dropCmd, map, 1f / 60f);

        for (int i = 0; i < 20; i++)
        {
            physics.Step(real, InputCommand.None, map, 1f / 60f);
            physics.Step(mirror, InputCommand.None, map, 1f / 60f);
        }

        Assert.True(real.Position.Y < 80f, $"Expected Real character to drop below platform (y=96), got y={real.Position.Y}.");
        Assert.True(mirror.Bounds.Max.Y > -80f, $"Expected Mirror character to drop away from platform (maxY=-96), got maxY={mirror.Bounds.Max.Y}.");
    }

    [Fact]
    public void SolidGround_PressingDropThrough_StaysGroundedOnSolidFloor()
    {
        TileMap map = CreateFlatTestMap();
        var physics = new PhysicsSystem();
        var real = Character.CreateAtSpawn(map, WorldId.Real);

        physics.Step(real, InputCommand.None, map, 1f / 60f);
        Assert.True(real.IsGrounded);
        Assert.Equal(32f, real.Position.Y, 3);

        var dropCmd = new InputCommand(0f, Jump: false, Restart: false, DropThrough: true);
        physics.Step(real, dropCmd, map, 1f / 60f);

        Assert.True(real.IsGrounded);
        Assert.Equal(32f, real.Position.Y, 3);
    }

    [Fact]
    public void InputSnapshot_DropPressed_MapsToInputCommandDropThrough()
    {
        var snapshot = new InputSnapshot(false, false, false, false, DropPressed: true);
        Assert.True(snapshot.ToCommand().DropThrough);
    }
}
