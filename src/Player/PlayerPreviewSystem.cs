using MirrorWorld.Core;
using MirrorWorld.Rendering;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Player;

public sealed class PlayerPreviewSystem : IGameSystem, IDisposable
{
    private readonly Camera2D _camera = new();
    private readonly LevelRenderer _levelRenderer = new();
    private readonly CharacterRenderer _characterRenderer = new();
    private readonly PhysicsSystem _physics = new();

    private ShaderProgram? _shader;
    private SpriteBatch? _batch;
    private Texture2D? _tileset;
    private Texture2D? _characters;
    private Texture2D? _items;
    private LevelData? _level;
    private TileMap? _tileMap;
    private Character? _realPlayer;
    private Character? _mirrorPlayer;
    private bool _disposed;

    public void Init(GameContext c)
    {
        _shader = ShaderProgram.FromFiles("assets/shaders/sprite.vert", "assets/shaders/sprite.frag");
        _batch = new SpriteBatch(_shader);
        _tileset = Texture2D.FromFile("assets/sprites/tileset.png");
        _characters = Texture2D.FromFile("assets/sprites/characters.png");
        _items = Texture2D.FromFile("assets/sprites/items.png");
        LoadLevel("assets/levels/level1_first_reflection.json");
    }

    public void Update(float dt, GameContext c)
    {
        if (_tileMap == null || _realPlayer == null || _mirrorPlayer == null)
        {
            return;
        }

        if (c.CurrentInput.Restart)
        {
            _realPlayer = Character.CreateAtSpawn(_tileMap, WorldId.Real);
            _mirrorPlayer = Character.CreateAtSpawn(_tileMap, WorldId.Mirror);
            return;
        }

        _physics.Step(_realPlayer, c.CurrentInput, _tileMap, dt);
        _physics.Step(_mirrorPlayer, c.CurrentInput, _tileMap, dt);
    }

    public void Render(GameContext c)
    {
        if (_batch == null || _tileset == null || _characters == null || _items == null
            || _level == null || _tileMap == null || _realPlayer == null || _mirrorPlayer == null)
        {
            return;
        }

        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);
        RenderWorld(layout.RealViewport, GameConstants.RealWorldClearColor, _realPlayer, Matrix4.Identity);

        var reflect = Matrix4.CreateScale(1f, -1f, 1f);
        RenderWorld(layout.MirrorViewport, GameConstants.MirrorWorldClearColor, _mirrorPlayer, reflect);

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

        _batch?.Dispose();
        _items?.Dispose();
        _characters?.Dispose();
        _tileset?.Dispose();
        _shader?.Dispose();
        _disposed = true;
    }

    private void LoadLevel(string path)
    {
        _level = LevelLoader.LoadFromFile(path);
        _tileMap = new TileMap(_level);
        _realPlayer = Character.CreateAtSpawn(_tileMap, WorldId.Real);
        _mirrorPlayer = Character.CreateAtSpawn(_tileMap, WorldId.Mirror);
    }

    private void RenderWorld(ViewportRect viewport, Color4 clearColor, Character player, Matrix4 transform)
    {
        ViewportLayout.BeginWorldPass(viewport, clearColor);
        _batch!.Begin(_camera.GetProjectionMatrix(mirrorY: player.World == WorldId.Mirror), transform);
        _levelRenderer.RenderWorld(_batch, _tileset!, _items!, _tileMap!, _level!, player.World);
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
