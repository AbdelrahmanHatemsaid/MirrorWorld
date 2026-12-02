using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class SpriteShowcaseSystem : IGameSystem, IDisposable
{
    private readonly Camera2D _camera = new();
    private readonly LevelRenderer _levelRenderer = new();
    private ShaderProgram? _shader;
    private SpriteBatch? _batch;
    private Texture2D? _tileset;
    private Texture2D? _characters;
    private Texture2D? _items;
    private LevelData? _level;
    private TileMap? _tileMap;
    private bool _disposed;

    public void Init(GameContext c)
    {
        _shader = ShaderProgram.FromFiles("assets/shaders/sprite.vert", "assets/shaders/sprite.frag");
        _batch = new SpriteBatch(_shader);
        _tileset = Texture2D.FromFile("assets/sprites/tileset.png");
        _characters = Texture2D.FromFile("assets/sprites/characters.png");
        _items = Texture2D.FromFile("assets/sprites/items.png");
        _level = LevelLoader.LoadFromFile("assets/levels/level1_first_reflection.json");
        _tileMap = new TileMap(_level);
    }

    public void Update(float dt, GameContext c)
    {
    }

    public void Render(GameContext c)
    {
        if (_batch == null || _tileset == null || _characters == null || _items == null
            || _level == null || _tileMap == null)
        {
            return;
        }

        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);
        RenderWorld(layout.RealViewport, GameConstants.RealWorldClearColor, WorldId.Real, Matrix4.Identity);

        var reflect = Matrix4.CreateScale(1f, -1f, 1f);
        RenderWorld(layout.MirrorViewport, GameConstants.MirrorWorldClearColor, WorldId.Mirror, reflect);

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

    private void RenderWorld(ViewportRect viewport, Color4 clearColor, WorldId world, Matrix4 transform)
    {
        ViewportLayout.BeginWorldPass(viewport, clearColor);
        _batch!.Begin(_camera.GetProjectionMatrix(mirrorY: world == WorldId.Mirror), transform);
        _levelRenderer.RenderWorld(_batch, _tileset!, _items!, _tileMap!, _level!, world);

        GridCoord spawn = world == WorldId.Real ? _tileMap!.RealSpawn : _tileMap!.MirrorSpawn;
        Box2 spawnBox = _tileMap.GetLocalTileBounds(world, spawn.Col, spawn.Row);
        int charRow = world == WorldId.Real ? 0 : 1;
        _batch.Draw(_characters!, spawnBox, _characters!.GetGridRegion(0, charRow), Color4.White);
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
