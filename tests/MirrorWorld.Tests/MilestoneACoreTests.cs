using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.Player;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class MilestoneACoreTests
{
    private static TileMap CreateTunnelingAndSlidingMap()
    {
        const string json = """
        {
          "id": 100,
          "name": "SlidingAndBoundsTest",
          "tileSize": 32,
          "columns": 10,
          "rows": 8,
          "realSpawn": { "col": 2, "row": 6 },
          "mirrorSpawn": { "col": 2, "row": 1 },
          "realLayer": [
            [2, 2, 2, 2, 2, 2, 2, 2, 2, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 2, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 2, 0, 0, 2],
            [2, 1, 1, 1, 1, 1, 1, 1, 1, 2]
          ],
          "mirrorLayer": [
            [2, 1, 1, 1, 1, 1, 1, 1, 1, 2],
            [2, 0, 0, 0, 0, 0, 2, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 2, 2, 2, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 0, 0, 0, 0, 0, 0, 0, 0, 2],
            [2, 2, 2, 2, 2, 2, 2, 2, 2, 2]
          ]
        }
        """;
        return new TileMap(LevelLoader.LoadFromJson(json));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(384f, 144f)]
    [InlineData(-42.5f, 288f)]
    [InlineData(768f, -96.75f)]
    public void MirrorTransform_DoubleReflectPoint_IsExactIdentity(float x, float y)
    {
        var original = new Vector2(x, y);

        Vector2 doubleReflected = MirrorTransform.ReflectPoint(MirrorTransform.ReflectPoint(original));

        Assert.Equal(original, doubleReflected);
        Assert.Equal(original.Size(), doubleReflected.Size());
    }

    [Fact]
    public void MirrorTransform_ReflectBounds_PreservesWidthAndHeight()
    {
        var bounds = new Box2(48f, 32f, 70f, 58f);

        Box2 mirrored = MirrorTransform.ReflectBounds(bounds);

        Assert.Equal(bounds.Size.X, mirrored.Size.X, 4);
        Assert.Equal(bounds.Size.Y, mirrored.Size.Y, 4);
        Assert.Equal(bounds, MirrorTransform.ReflectBounds(mirrored));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void PhysicsSystem_FallSpeedClampsAtMaxFallSpeedAndClampsLagDeltaTime(float gravitySign)
    {
        TileMap map = CreateTunnelingAndSlidingMap();
        var physics = new PhysicsSystem();
        var world = gravitySign > 0f ? WorldId.Real : WorldId.Mirror;
        var character = new Character(world, new Vector2(224f, gravitySign > 0f ? 180f : -180f), gravitySign);

        // Giant dt (1.0s) must clamp to MaxDeltaTime (0.05s) so velocity/step never explodes
        physics.Step(character, InputCommand.None, map, 1.0f);
        float singleStepExpectedVel = -GameConstants.Gravity * gravitySign * GameConstants.MaxDeltaTime;
        Assert.Equal(singleStepExpectedVel, character.Velocity.Y, 3);

        // Long freefall in open air clamps at MaxFallSpeed
        for (int i = 0; i < 40; i++)
        {
            character.Position = new Vector2(224f, gravitySign > 0f ? 180f : -180f);
            physics.Step(character, InputCommand.None, map, GameConstants.MaxDeltaTime);
        }

        Assert.Equal(-GameConstants.MaxFallSpeed * gravitySign, character.Velocity.Y, 3);
    }

    [Fact]
    public void CollisionResolver_DiagonalSlideAlongFloorAndWall_DoesNotSnagOnTileSeams()
    {
        TileMap map = CreateTunnelingAndSlidingMap();
        var physics = new PhysicsSystem();
        var real = Character.CreateAtSpawn(map, WorldId.Real);

        // Walk right across multiple floor tiles into wall at col 6 (x=192)
        var moveRight = new InputCommand(1f, Jump: false, Restart: false);
        for (int i = 0; i < 60; i++)
        {
            physics.Step(real, moveRight, map, 0.02f);
        }

        Assert.Equal(192f, real.Bounds.Max.X, 2);
        Assert.Equal(32f, real.Position.Y, 2);
        Assert.True(real.IsGrounded);
    }

    [Fact]
    public void CollisionResolver_MirrorWorldDownwardHitOnLowerPlatform_DoesNotSetGrounded()
    {
        TileMap map = CreateTunnelingAndSlidingMap();
        var physics = new PhysicsSystem();
        var mirror = Character.CreateAtSpawn(map, WorldId.Mirror);

        // Position Mirror character just above lower platform at row 3 (y=-128..-96) moving downward
        mirror.Position = new Vector2(100f, -92f);
        mirror.Velocity = new Vector2(0f, -300f);
        mirror.IsGrounded = false;

        physics.Step(mirror, InputCommand.None, map, 0.02f);

        Assert.False(mirror.IsGrounded);
        Assert.Equal(-96f, mirror.Position.Y, 2);
        Assert.Equal(0f, mirror.Velocity.Y, 3);
    }

    [Fact]
    public void WorldPair_SyncAcrossJumpArc_MovesBothHorizontallyWithOpposingVerticalArcs()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        WorldPair pair = WorldPair.FromLevel(level);
        var sync = new MirrorSyncService();

        sync.Step(pair, InputCommand.None, 0.02f);
        sync.Step(pair, new InputCommand(1f, Jump: true, Restart: false), 0.02f);

        for (int i = 0; i < 12; i++)
        {
            sync.Step(pair, new InputCommand(1f, Jump: false, Restart: false), 0.02f);
        }

        Assert.Equal(pair.Real.Position.X, pair.Mirror.Position.X, 2);
        Assert.True(pair.Real.Position.Y > 32f);
        Assert.True(pair.Mirror.Bounds.Max.Y < -32f);
    }

    [Fact]
    public void TileMap_And_LevelLoader_HandleOutOfBoundsAndMalformedJsonSafely()
    {
        TileMap map = CreateTunnelingAndSlidingMap();

        Assert.Equal(TileType.Solid, map.GetTile(WorldId.Real, -1, 0));
        Assert.Equal(TileType.Solid, map.GetTile(WorldId.Mirror, 99, 0));
        Assert.True(map.IsSolid(WorldId.Real, 0, -1));
        Assert.True(map.IsSolid(WorldId.Mirror, 0, 99));

        Assert.Throws<ArgumentException>(() => LevelLoader.LoadFromJson("   "));
        Assert.Throws<InvalidDataException>(() => LevelLoader.LoadFromJson("{ \"columns\": 0, \"rows\": 2, \"tileSize\": 32 }"));
    }
}

internal static class Vector2TestExtensions
{
    public static float Size(this Vector2 v) => v.Length;
}
