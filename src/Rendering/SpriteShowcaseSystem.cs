using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class SpriteShowcaseSystem : IGameSystem, IDisposable
{
    private const float SpriteScale = 1f;

    private readonly Camera2D _camera = new();
    private ShaderProgram? _shader;
    private SpriteBatch? _batch;
    private Texture2D? _tileset;
    private Texture2D? _characters;
    private Texture2D? _items;
    private bool _disposed;

    public void Init(GameContext c)
    {
        _shader = ShaderProgram.FromFiles("assets/shaders/sprite.vert", "assets/shaders/sprite.frag");
        _batch = new SpriteBatch(_shader);
        _tileset = Texture2D.FromFile("assets/sprites/tileset.png");
        _characters = Texture2D.FromFile("assets/sprites/characters.png");
        _items = Texture2D.FromFile("assets/sprites/items.png");
    }

    public void Update(float dt, GameContext c)
    {
    }

    public void Render(GameContext c)
    {
        if (_batch == null || _tileset == null || _characters == null || _items == null)
        {
            return;
        }

        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);
        float tile = GameConstants.TileSize;

        ViewportLayout.BeginWorldPass(layout.RealViewport, GameConstants.RealWorldClearColor);
        RenderRealWorld(_batch, _tileset, _characters, _items, tile);

        ViewportLayout.BeginWorldPass(layout.MirrorViewport, GameConstants.MirrorWorldClearColor);
        RenderMirrorWorld(_batch, _tileset, _characters, tile);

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

    private void RenderRealWorld(
        SpriteBatch batch, Texture2D tileset, Texture2D characters, Texture2D items, float tile)
    {
        batch.Begin(_camera.GetProjectionMatrix(mirrorY: false));
        DrawRow(batch, tileset, tileset.GetGridRegion(1, 0), 0f, tile);
        batch.Draw(characters, new Vector2(tile * 2f, tile), new Vector2(tile * SpriteScale), characters.GetGridRegion(0, 0), Color4.White);
        batch.Draw(items, new Vector2(tile * 20f, tile), new Vector2(tile * SpriteScale), items.GetGridRegion(2, 0), Color4.White);
        batch.End();
    }

    private void RenderMirrorWorld(SpriteBatch batch, Texture2D tileset, Texture2D characters, float tile)
    {
        var reflect = Matrix4.CreateScale(1f, -1f, 1f);
        batch.Begin(_camera.GetProjectionMatrix(mirrorY: true), reflect);
        DrawRow(batch, tileset, tileset.GetGridRegion(1, 1), 0f, tile);
        batch.Draw(characters, new Vector2(tile * 2f, tile), new Vector2(tile * SpriteScale), characters.GetGridRegion(0, 1), Color4.White);
        batch.End();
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

    private static void DrawRow(SpriteBatch batch, Texture2D tileset, SpriteRegion region, float y, float tile)
    {
        var size = new Vector2(tile, tile);
        for (int col = 0; col < GameConstants.LevelColumns; col++)
        {
            batch.Draw(tileset, new Vector2(col * tile, y), size, region, Color4.White);
        }
    }
}
