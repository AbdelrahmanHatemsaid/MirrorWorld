using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.Player;
using MirrorWorld.Rendering;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Game;

public sealed class GamePreviewSystem : IGameSystem, IDisposable
{
    private const string DefaultLevelPath = "assets/levels/level3_key_below.json";

    private readonly Camera2D _camera = new();
    private readonly LevelRenderer _levelRenderer = new();
    private readonly CharacterRenderer _characterRenderer = new();
    private readonly MirrorSyncService _syncService = new();
    private readonly HazardEvaluator _hazardEvaluator = new();

    private ShaderProgram? _shader;
    private SpriteBatch? _batch;
    private Texture2D? _tileset;
    private Texture2D? _characters;
    private Texture2D? _items;
    private LevelData? _level;
    private WorldPair? _worldPair;
    private WinCondition? _winCondition;
    private IReadOnlyList<IHazard> _hazards = Array.Empty<IHazard>();
    private bool _disposed;

    public void Init(GameContext c)
    {
        _shader = ShaderProgram.FromFiles("assets/shaders/sprite.vert", "assets/shaders/sprite.frag");
        _batch = new SpriteBatch(_shader);
        _tileset = Texture2D.FromFile("assets/sprites/tileset.png");
        _characters = Texture2D.FromFile("assets/sprites/characters.png");
        _items = Texture2D.FromFile("assets/sprites/items.png");
        _level = LevelLoader.LoadFromFile(DefaultLevelPath);
        _worldPair = WorldPair.FromLevel(_level);
        _hazards = HazardEvaluator.BuildFromLevel(_level, _worldPair.Map);
        _winCondition = WinCondition.FromLevel(_level, _worldPair.Map, c.EventBus);
    }

    public void Update(float dt, GameContext c)
    {
        if (_worldPair == null || _winCondition == null)
        {
            return;
        }

        if (c.CurrentInput.Restart)
        {
            _worldPair.ResetToSpawns();
            _winCondition.Reset(c);
            return;
        }

        if (c.LevelFinished)
        {
            return;
        }

        _syncService.Step(_worldPair, c.CurrentInput, dt);
        if (!_hazardEvaluator.Evaluate(_hazards, _worldPair.Real.Bounds, _worldPair.Mirror.Bounds, c))
        {
            _winCondition.Evaluate(_worldPair.Real.Bounds, _worldPair.Mirror.Bounds, c);
        }
    }

    public void Render(GameContext c)
    {
        if (_batch == null || _tileset == null || _characters == null || _items == null
            || _level == null || _worldPair == null || _winCondition == null)
        {
            return;
        }

        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);
        RenderWorld(layout.RealViewport, GameConstants.RealWorldClearColor, _worldPair.Real, Matrix4.Identity);
        RenderWorld(
            layout.MirrorViewport,
            GameConstants.MirrorWorldClearColor,
            _worldPair.Mirror,
            MirrorTransform.ReflectionMatrix);

        ViewportLayout.EndScissorPass(layout.FullContentViewport);
        RenderMirrorLine(_batch, _tileset);
        ViewportLayout.RestoreWindowViewport(c.ViewportWidth, c.ViewportHeight);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _winCondition?.Dispose();
        _batch?.Dispose();
        _items?.Dispose();
        _characters?.Dispose();
        _tileset?.Dispose();
        _shader?.Dispose();
        _disposed = true;
    }

    private void RenderWorld(ViewportRect viewport, Color4 clearColor, Character player, Matrix4 transform)
    {
        ViewportLayout.BeginWorldPass(viewport, clearColor);
        _batch!.Begin(_camera.GetProjectionMatrix(mirrorY: player.World == WorldId.Mirror), transform);
        _levelRenderer.RenderWorld(
            _batch,
            _tileset!,
            _items!,
            _worldPair!.Map,
            _level!,
            player.World,
            _winCondition!.Key.IsCollected,
            _winCondition.Door.IsUnlocked);
        _characterRenderer.Draw(_batch, _characters!, player);
        _batch.End();
    }

    private void RenderMirrorLine(SpriteBatch batch, Texture2D tileset)
    {
        float halfThickness = GameConstants.MirrorLineThickness * 0.5f;
        var lineRect = new Box2(0f, -halfThickness, GameConstants.WorldWidth, halfThickness);
        var lineColor = new Color4(0.55f, 0.96f, 0.98f, 0.95f);

        batch.Begin(_camera.GetStackedProjectionMatrix());
        batch.Draw(tileset, lineRect, tileset.GetGridRegion(0, 3), lineColor);
        batch.End();
    }
}
