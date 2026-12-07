using MirrorWorld.Core;
using MirrorWorld.Rendering;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class EnemyAndCameraTests
{
    [Fact]
    public void ShooterEnemy_FacesTargetAndFiresProjectileInsideDetectionRange()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        var map = new TileMap(level);
        var enemy = new ShooterEnemy(
            WorldId.Real,
            new Vector2(200f, 34f),
            patrolRangePixels: 0f,
            fireInterval: 1f,
            projectileSpeed: 180f);

        var farPlayer = new Box2(700f, 32f, 722f, 60f);
        Projectile? noneTooFar = enemy.Update(1.0f, map, farPlayer);
        Assert.Null(noneTooFar);

        var nearPlayer = new Box2(340f, 32f, 362f, 60f);
        Projectile? shot = enemy.Update(0.1f, map, nearPlayer);
        Assert.NotNull(shot);
        Assert.True(enemy.FacingRight);
        Assert.True(enemy.IsFiring);
        Assert.Equal(WorldId.Real, shot.World);
        Assert.True(shot.Velocity.X > 0f);
    }

    [Fact]
    public void ShooterEnemy_PatrolReversesAtBoundsAndResetRestoresSpawn()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        var map = new TileMap(level);
        var enemy = new ShooterEnemy(
            WorldId.Real,
            new Vector2(200f, 34f),
            patrolRangePixels: 20f,
            fireInterval: 2f,
            projectileSpeed: 180f);

        var distantTarget = new Box2(700f, 32f, 722f, 60f);
        for (int i = 0; i < 60; i++)
        {
            enemy.Update(1f / 60f, map, distantTarget);
        }

        Assert.InRange(enemy.Position.X, 180f, 220f);
        enemy.Reset();
        Assert.Equal(new Vector2(200f, 34f), enemy.Position);
    }

    [Fact]
    public void Projectile_MovesThroughAirAndDespawnsOnSolidWall()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        var map = new TileMap(level);
        var projectile = new Projectile(WorldId.Real, new Vector2(680f, 48f), new Vector2(200f, 0f));

        Assert.True(projectile.Kills(new Box2(678f, 40f, 690f, 60f)));
        projectile.Update(0.05f, map);
        Assert.True(projectile.IsActive);

        // Col 23 is boundary wall at x = 736
        for (int i = 0; i < 30 && projectile.IsActive; i++)
        {
            projectile.Update(1f / 60f, map);
        }

        Assert.False(projectile.IsActive);
        Assert.False(projectile.Kills(new Box2(720f, 40f, 745f, 60f)));
    }

    [Fact]
    public void EnemySystem_SpawnsProjectilesExposesHazardsAndResets()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level5_mirror_citadel.json");
        var map = new TileMap(level);
        EnemySystem system = EnemySystem.FromLevel(level, map);

        Assert.Equal(3, system.Enemies.Count);
        Box2 firstRealTarget = system.Enemies[0].Bounds;
        var shiftedTarget = new Box2(firstRealTarget.Min.X - 120f, firstRealTarget.Min.Y, firstRealTarget.Min.X - 98f, firstRealTarget.Max.Y);
        var farMirrorTarget = new Box2(64f, -64f, 86f, -36f);

        for (int i = 0; i < 150; i++)
        {
            system.Update(1f / 60f, map, shiftedTarget, farMirrorTarget);
        }

        Assert.NotEmpty(system.Projectiles);
        Assert.Equal(system.Projectiles.Count, system.GetActiveHazards().Count());

        system.Reset();
        Assert.Empty(system.Projectiles);
    }

    [Fact]
    public void EnemySystem_TouchingEnemy_KillsEnemyWithoutKillingPlayerAndResetsOnRespawn()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level5_mirror_citadel.json");
        var map = new TileMap(level);
        EnemySystem system = EnemySystem.FromLevel(level, map);
        ShooterEnemy firstEnemy = system.Enemies[0];

        Assert.True(firstEnemy.IsAlive);
        Box2 overlappingPlayer = firstEnemy.Bounds;
        var safeMirror = new Box2(64f, -64f, 86f, -38f);

        system.Update(1f / 60f, map, overlappingPlayer, safeMirror);
        Assert.Equal(1, system.EnemiesDefeatedThisStep);
        Assert.False(firstEnemy.IsAlive);
        Assert.Equal(0, system.ShotsFiredThisStep);

        var evaluator = new HazardEvaluator();
        var context = new GameContext();
        bool playerDied = evaluator.Evaluate(system.GetActiveHazards(), overlappingPlayer, safeMirror, context);
        Assert.False(playerDied);
        Assert.False(context.LevelFinished);

        system.Reset();
        Assert.True(firstEnemy.IsAlive);
    }

    [Fact]
    public void HazardEvaluator_TriggersLossWhenCharacterFallsThroughPitGap()
    {
        LevelData level = LevelLoader.LoadFromFile("assets/levels/level4_crossroads.json");
        var map = new TileMap(level);
        var evaluator = new HazardEvaluator();

        var realPitContext = new GameContext();
        bool lostReal = evaluator.Evaluate(
            Array.Empty<IHazard>(),
            map,
            realBounds: new Box2(200f, -20f, 222f, -1f),
            mirrorBounds: new Box2(64f, -60f, 86f, -32f),
            realPitContext);
        Assert.True(lostReal);
        Assert.False(realPitContext.LevelWon);

        var mirrorPitContext = new GameContext();
        bool lostMirror = evaluator.Evaluate(
            Array.Empty<IHazard>(),
            map,
            realBounds: new Box2(64f, 32f, 86f, 60f),
            mirrorBounds: new Box2(132f, 5f, 154f, 30f),
            mirrorPitContext);
        Assert.True(lostMirror);
        Assert.False(mirrorPitContext.LevelWon);
    }

    [Fact]
    public void Camera2D_FollowHorizontalClampsToLevelBoundsWhileUiProjectionRemainsFixed()
    {
        var camera = new Camera2D(768f, 288f)
        {
            Zoom = 0.818f
        };

        float levelWidth = 44f * 32f; // 1408 px
        Assert.True(camera.ViewWidth > camera.WorldWidth);

        camera.FollowHorizontal(targetCenterX: 100f, levelWidth);
        Assert.Equal(0f, camera.Position.X, precision: 3);

        camera.FollowHorizontal(targetCenterX: 1350f, levelWidth);
        Assert.Equal(levelWidth - camera.ViewWidth, camera.Position.X, precision: 2);

        Matrix4 uiAfter = camera.GetUiProjectionMatrix();
        camera.FollowHorizontal(targetCenterX: 600f, levelWidth);
        Assert.Equal(uiAfter, camera.GetUiProjectionMatrix());
    }
}
