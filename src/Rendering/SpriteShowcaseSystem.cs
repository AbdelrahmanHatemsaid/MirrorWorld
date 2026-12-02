using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class SpriteShowcaseSystem : IGameSystem, IDisposable
{
    private const float SpriteScale = 2f;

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

        float halfHeight = GameConstants.WorldHeight;
        var projection = Matrix4.CreateOrthographicOffCenter(
            0f, GameConstants.WorldWidth, -halfHeight, halfHeight, -1f, 1f);
        float tile = GameConstants.TileSize;
        float spriteSize = tile * SpriteScale;

        _batch.Begin(projection);
        DrawGroundStrip(_batch, _tileset, tile);
        _batch.Draw(
            _characters,
            new Vector2(tile * 4f, tile),
            new Vector2(spriteSize, spriteSize),
            _characters.GetGridRegion(0, 0),
            Color4.White);
        _batch.Draw(
            _items,
            new Vector2(tile * 16f, tile * 2f),
            new Vector2(spriteSize, spriteSize),
            _items.GetGridRegion(0, 0),
            Color4.White);
        _batch.End();

        var reflect = Matrix4.CreateScale(1f, -1f, 1f);
        _batch.Begin(projection, reflect);
        _batch.Draw(
            _characters,
            new Vector2(tile * 4f, tile),
            new Vector2(spriteSize, spriteSize),
            _characters.GetGridRegion(0, 1),
            Color4.White);
        _batch.End();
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

    private static void DrawGroundStrip(SpriteBatch batch, Texture2D tileset, float tile)
    {
        var realGround = tileset.GetGridRegion(1, 0);
        var mirrorGround = tileset.GetGridRegion(1, 1);
        var mirrorLine = tileset.GetGridRegion(7, 0);

        for (int col = 0; col < GameConstants.LevelColumns; col++)
        {
            float x = col * tile;
            batch.Draw(tileset, new Vector2(x, 0f), new Vector2(tile, tile), realGround, Color4.White);
            batch.Draw(tileset, new Vector2(x, -tile), new Vector2(tile, tile), mirrorGround, Color4.White);
            batch.Draw(tileset, new Vector2(x, -tile * 0.5f), new Vector2(tile, tile), mirrorLine, Color4.White);
        }
    }
}
