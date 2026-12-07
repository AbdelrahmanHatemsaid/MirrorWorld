using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.Player;
using MirrorWorld.Rendering;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Game;

public sealed class PlayingScreen : IGameScreen, IDisposable
{
    private readonly GameResources _resources;
    private readonly LevelData _level;
    private readonly WorldPair _worldPair;
    private readonly IReadOnlyList<IHazard> _hazards;
    private readonly EnemySystem _enemySystem;
    private readonly CheckpointSystem _checkpointSystem;
    private readonly WinCondition _winCondition;
    private readonly GameplayAudioTracker _audioTracker;
    private readonly MirrorSyncService _syncService = new();
    private readonly HazardEvaluator _hazardEvaluator = new();
    private readonly GameEventBus _eventBus;

    private string _outcomeReason = string.Empty;
    private bool _disposed;

    public PlayingScreen(GameResources resources, GameContext context)
    {
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        ArgumentNullException.ThrowIfNull(context);

        context.ResetLevelFlags();
        _eventBus = context.EventBus;
        _eventBus.Subscribe<LevelOutcomeEvent>(OnLevelOutcome);

        _level = LevelLoader.LoadFromFile(GameResources.GetLevelPath(context.CurrentLevelIndex));
        _worldPair = WorldPair.FromLevel(_level);
        _hazards = HazardEvaluator.BuildFromLevel(_level, _worldPair.Map);
        _enemySystem = EnemySystem.FromLevel(_level, _worldPair.Map);
        _checkpointSystem = CheckpointSystem.FromLevel(_level, _worldPair.Map);
        _winCondition = WinCondition.FromLevel(_level, _worldPair.Map, _eventBus);
        _audioTracker = new GameplayAudioTracker(_resources.Audio, _eventBus);

        _resources.Camera.Zoom = _level.CameraZoom > 0f ? _level.CameraZoom : 1f;
        UpdateCamera();
    }

    public bool HasActiveCheckpoint => _checkpointSystem.HasActiveCheckpoint;

    public void RespawnAtCheckpoint(GameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Checkpoint? active = _checkpointSystem.ActiveCheckpoint;
        if (active == null)
        {
            _worldPair.ResetToSpawns();
            _winCondition.Reset(context);
        }
        else
        {
            _worldPair.RespawnAt(new GridCoord(active.Col, active.RealRow), new GridCoord(active.Col, active.MirrorRow));
            _winCondition.RestoreState(_checkpointSystem.KeyCollectedAtCheckpoint, context);
        }

        _enemySystem.Reset();
        _resources.Audio.PlayRespawn();
        _outcomeReason = string.Empty;
        UpdateCamera();
    }

    public IGameScreen Update(float dt, GameContext c)
    {
        if (c.CurrentInput.Restart)
        {
            _checkpointSystem.Reset();
            _worldPair.ResetToSpawns();
            _enemySystem.Reset();
            _winCondition.Reset(c);
            _resources.Audio.PlayRestart();
            _outcomeReason = string.Empty;
            UpdateCamera();
            return this;
        }

        var (wasRealGrounded, wasMirrorGrounded) = _audioTracker.CapturePreStep(_worldPair, c.CurrentInput);
        _syncService.Step(_worldPair, c.CurrentInput, dt);
        _audioTracker.UpdatePostStep(dt, _worldPair, c.CurrentInput, wasRealGrounded, wasMirrorGrounded);

        _enemySystem.Update(dt, _worldPair.Map, _worldPair.Real.Bounds, _worldPair.Mirror.Bounds);
        if (_enemySystem.EnemiesDefeatedThisStep > 0)
        {
            _resources.Audio.PlayEnemyKill();
        }
        if (_enemySystem.ShotsFiredThisStep > 0)
        {
            _resources.Audio.PlayEnemyShoot();
        }
        UpdateCamera();

        var allHazards = _hazards.Concat(_enemySystem.GetActiveHazards());
        if (!_hazardEvaluator.Evaluate(allHazards, _worldPair.Map, _worldPair.Real.Bounds, _worldPair.Mirror.Bounds, c))
        {
            if (_checkpointSystem.Evaluate(_worldPair.Real.Bounds, _worldPair.Mirror.Bounds, c))
            {
                _resources.Audio.PlayCheckpoint();
            }
            _winCondition.Evaluate(_worldPair.Real.Bounds, _worldPair.Mirror.Bounds, c);
        }

        return c.LevelFinished
            ? new OutcomeScreen(_resources, this, c.LevelWon, _outcomeReason)
            : this;
    }

    public void Render(GameContext c)
    {
        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);

        ViewportLayout.BeginWorldPass(layout.RealViewport, GameConstants.RealWorldClearColor);
        RenderWorldScene(_worldPair.Real, Matrix4.Identity, c.ElapsedTime);

        _resources.ShimmerPass.BeginCapture(layout.MirrorViewport, GameConstants.MirrorWorldClearColor);
        RenderWorldScene(_worldPair.Mirror, MirrorTransform.ReflectionMatrix, c.ElapsedTime);
        _resources.ShimmerPass.EndCaptureAndRender(layout.MirrorViewport, c.ElapsedTime);

        ViewportLayout.EndScissorPass(layout.FullContentViewport);
        RenderMirrorLine();
        _resources.Hud.Render(
            _resources.Batch, _resources.Font, _resources.Tileset,
            _resources.Items, _resources.Camera, c, _level.Name, _checkpointSystem.HasActiveCheckpoint);
        ViewportLayout.RestoreWindowViewport(c.ViewportWidth, c.ViewportHeight);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _audioTracker.Dispose();
        _eventBus.Unsubscribe<LevelOutcomeEvent>(OnLevelOutcome);
        _winCondition.Dispose();
        _disposed = true;
    }

    private void OnLevelOutcome(LevelOutcomeEvent evt) => _outcomeReason = evt.Reason;

    private void UpdateCamera()
    {
        float levelWidth = _worldPair.Map.Columns * _worldPair.Map.TileSize;
        _resources.Camera.FollowHorizontal(_worldPair.Real.Bounds.Center.X, levelWidth);
    }

    private void RenderWorldScene(Character player, Matrix4 transform, float elapsedTime)
    {
        _resources.Batch.Begin(_resources.Camera.GetProjectionMatrix(mirrorY: player.World == WorldId.Mirror), transform);
        _resources.LevelRenderer.RenderWorld(
            _resources.Batch, _resources.Tileset, _resources.Items,
            _worldPair.Map, _level, player.World,
            _winCondition.Key.IsCollected, _winCondition.Door.IsUnlocked, elapsedTime);
        _resources.CheckpointRenderer.DrawWorld(
            _resources.Batch, _resources.Checkpoints, _resources.Tileset,
            _worldPair.Map, _checkpointSystem, player.World, elapsedTime);
        _resources.EnemyRenderer.DrawWorld(_resources.Batch, _resources.Enemies, _enemySystem, player.World);
        _resources.CharacterRenderer.Draw(_resources.Batch, _resources.Characters, player);
        _resources.Batch.End();
    }

    private void RenderMirrorLine()
    {
        var seamRect = new Box2(0f, -1.5f, GameConstants.WorldWidth, 1.5f);
        var whiteTile = _resources.Tileset.GetGridRegion(0, 3);

        _resources.Batch.Begin(_resources.Camera.GetUiProjectionMatrix());
        _resources.Batch.Draw(_resources.Tileset, seamRect, whiteTile, new Color4(0.28f, 0.30f, 0.46f, 0.85f));
        _resources.Batch.End();
    }
}
