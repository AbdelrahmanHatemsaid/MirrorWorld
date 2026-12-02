using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class MirrorLogicTests
{
    [Fact]
    public void MirrorTransform_DoubleReflection_ReturnsIdentity()
    {
        Matrix4 doubled = MirrorTransform.ReflectionMatrix * MirrorTransform.ReflectionMatrix;
        Assert.Equal(Matrix4.Identity, doubled);

        var point = new Vector2(123.5f, 64.25f);
        Vector2 once = MirrorTransform.ReflectPoint(point);
        Vector2 twice = MirrorTransform.ReflectPoint(once);

        Assert.Equal(new Vector2(123.5f, -64.25f), once);
        Assert.Equal(point, twice);

        var bounds = new Box2(10f, 32f, 32f, 58f);
        Box2 reflectedBounds = MirrorTransform.ReflectBounds(bounds);
        Assert.Equal(new Box2(10f, -58f, 32f, -32f), reflectedBounds);
        Assert.Equal(bounds, MirrorTransform.ReflectBounds(reflectedBounds));
    }

    [Fact]
    public void MirrorTransform_InvertGravityAndVelocity_FlipSigns()
    {
        Assert.Equal(-GameConstants.Gravity, MirrorTransform.InvertGravity(GameConstants.Gravity));
        Assert.Equal(GameConstants.Gravity, MirrorTransform.InvertGravity(-GameConstants.Gravity));
        Assert.Equal(-420f, MirrorTransform.InvertVerticalVelocity(420f));
    }

    [Fact]
    public void WorldPair_FromLevel_SpawnsBothCharactersWithOppositeGravitySigns()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        WorldPair pair = WorldPair.FromLevel(level);

        Assert.Equal(WorldId.Real, pair.Real.World);
        Assert.Equal(1f, pair.Real.GravitySign);
        Assert.Equal(WorldId.Mirror, pair.Mirror.World);
        Assert.Equal(-1f, pair.Mirror.GravitySign);
        Assert.Same(pair.Real, pair.GetCharacter(WorldId.Real));
        Assert.Same(pair.Mirror, pair.GetCharacter(WorldId.Mirror));
    }

    [Fact]
    public void MirrorSyncService_Step_SynchronizesHorizontalMoveAndInvertsJump()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        WorldPair pair = WorldPair.FromLevel(level);
        var sync = new MirrorSyncService();

        // Settle both onto their starting surfaces
        sync.Step(pair, InputCommand.None, 0.02f);
        float startRealX = pair.Real.Position.X;
        float startMirrorX = pair.Mirror.Position.X;

        sync.Step(pair, new InputCommand(1f, Jump: true, Restart: false), 0.02f);

        Assert.Equal(pair.Real.Position.X - startRealX, pair.Mirror.Position.X - startMirrorX, 3);
        Assert.True(pair.Real.Position.X > startRealX);
        Assert.True(pair.Real.Velocity.Y > 0f);
        Assert.True(pair.Mirror.Velocity.Y < 0f);
    }

    [Fact]
    public void MirrorSyncService_Step_RestartResetsBothCharactersToSpawn()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        WorldPair pair = WorldPair.FromLevel(level);
        var sync = new MirrorSyncService();
        Vector2 initialReal = pair.Real.Position;
        Vector2 initialMirror = pair.Mirror.Position;

        for (int i = 0; i < 10; i++)
        {
            sync.Step(pair, new InputCommand(1f, Jump: false, Restart: false), 0.02f);
        }

        Assert.NotEqual(initialReal, pair.Real.Position);
        Assert.NotEqual(initialMirror, pair.Mirror.Position);

        sync.Step(pair, new InputCommand(0f, Jump: false, Restart: true), 0.02f);

        Assert.Equal(initialReal, pair.Real.Position);
        Assert.Equal(initialMirror, pair.Mirror.Position);
        Assert.Equal(Vector2.Zero, pair.Real.Velocity);
        Assert.Equal(Vector2.Zero, pair.Mirror.Velocity);
    }
}
