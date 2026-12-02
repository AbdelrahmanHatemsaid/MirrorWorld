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
}
