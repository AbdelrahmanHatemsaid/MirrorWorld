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
    private readonly WinCondition _winCondition;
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
        _winCondition = WinCondition.FromLevel(_level, _worldPair.Map, _eventBus);

        _resources.Camera.Zoom = _level.CameraZoom > 0f ? _level.CameraZoom : 1f;
        UpdateCamera();
    }

    public IGameScreen Update(float dt, GameContext c)
    {
        if (c.CurrentInput.Restart)
        {
            _worldPair.ResetToSpawns();
            _enemySystem.Reset();
            _winCondition.Reset(c);
            UpdateCamera();
            return this;
        }

        _syncService.Step(_worldPair, c.CurrentInput, dt);
        _enemySystem.Update(dt, _worldPair.Map, _worldPair.Real.Bounds, _worldPair.Mirror.Bounds);
        UpdateCamera();

        var allHazards = _hazards.Concat(_enemySystem.GetActiveHazards());
        if (!_hazardEvaluator.Evaluate(allHazards, _worldPair.Map, _worldPair.Real.Bounds, _worldPair.Mirror.Bounds, c))
        {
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
        RenderMirrorLine(c.ElapsedTime);
        _resources.Hud.Render(
            _resources.Batch, _resources.Font, _resources.Tileset,
            _resources.Items, _resources.Camera, c, _level.Name);
        ViewportLayout.RestoreWindowViewport(c.ViewportWidth, c.ViewportHeight);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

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
        _resources.EnemyRenderer.DrawWorld(_resources.Batch, _resources.Enemies, _enemySystem, player.World);
        _resources.CharacterRenderer.Draw(_resources.Batch, _resources.Characters, player);
        _resources.Batch.End();
    }

    private void RenderMirrorLine(float elapsedTime)
    {
        float pulse = 0.85f + 0.15f * MathF.Sin(elapsedTime * 3.0f);
        float halfThickness = GameConstants.MirrorLineThickness * 0.5f;
        var glowRect = new Box2(0f, -halfThickness * 3f, GameConstants.WorldWidth, halfThickness * 3f);
        var coreRect = new Box2(0f, -halfThickness, GameConstants.WorldWidth, halfThickness);
        var whiteTile = _resources.Tileset.GetGridRegion(0, 3);
        SpriteRegion mirrorStrip = _resources.Tileset.GetGridRegion(7, 0);

        _resources.Batch.Begin(_resources.Camera.GetUiProjectionMatrix());
        _resources.Batch.Draw(_resources.Tileset, glowRect, whiteTile, new Color4(0.40f, 0.90f, 0.98f, 0.25f * pulse));
        _resources.Batch.Draw(_resources.Tileset, coreRect, whiteTile, new Color4(0.65f, 0.98f, 1.00f, 0.95f * pulse));
        float tile = GameConstants.TileSize;
        for (int col = 0; col < GameConstants.LevelColumns; col++)
        {
            _resources.Batch.Draw(_resources.Tileset, new Vector2(col * tile, -tile * 0.5f), new Vector2(tile, tile), mirrorStrip, new Color4(1f, 1f, 1f, 0.45f * pulse));
        }
        _resources.Batch.End();
    }
}
