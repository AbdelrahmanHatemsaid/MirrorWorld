using MirrorWorld.Audio;
using MirrorWorld.Core;
using MirrorWorld.Player;
using MirrorWorld.Rendering;

namespace MirrorWorld.Game;

public sealed class GameResources : IDisposable
{
    public static readonly string[] LevelPaths =
    {
        "assets/levels/level1_first_reflection.json",
        "assets/levels/level2_different_ground.json",
        "assets/levels/level3_key_below.json",
        "assets/levels/level4_crossroads.json",
        "assets/levels/level5_mirror_citadel.json",
        "assets/levels/level6_shattered_span.json",
        "assets/levels/level7_abyss_converge.json"
    };

    private bool _disposed;

    public GameResources(int initialViewportWidth, int initialViewportHeight)
    {
        Shader = ShaderProgram.FromFiles("assets/shaders/sprite.vert", "assets/shaders/sprite.frag");
        Batch = new SpriteBatch(Shader);

        var layout = ViewportLayout.Compute(initialViewportWidth, initialViewportHeight);
        ShimmerPass = new MirrorShimmerPass(layout.MirrorViewport.Width, layout.MirrorViewport.Height);

        Tileset = Texture2D.FromFile("assets/sprites/tileset.png");
        Characters = Texture2D.FromFile("assets/sprites/characters.png");
        Items = Texture2D.FromFile("assets/sprites/items.png");
        Checkpoints = Texture2D.FromFile("assets/sprites/checkpoints.png");
        Enemies = Texture2D.FromFile("assets/sprites/enemies.png");
        FontTexture = Texture2D.FromFile("assets/sprites/font.png");

        Font = new BitmapFont(FontTexture);
        Hud = new HudRenderer();
        Camera = new Camera2D();
        LevelRenderer = new LevelRenderer();
        CharacterRenderer = new CharacterRenderer();
        EnemyRenderer = new EnemyRenderer();
        CheckpointRenderer = new CheckpointRenderer();
        Audio = new SoundBank();
        Audio.StartMusic();
    }

    public ShaderProgram Shader { get; }
    public SpriteBatch Batch { get; }
    public MirrorShimmerPass ShimmerPass { get; }
    public Texture2D Tileset { get; }
    public Texture2D Characters { get; }
    public Texture2D Items { get; }
    public Texture2D Checkpoints { get; }
    public Texture2D Enemies { get; }
    public Texture2D FontTexture { get; }
    public BitmapFont Font { get; }
    public HudRenderer Hud { get; }
    public Camera2D Camera { get; }
    public LevelRenderer LevelRenderer { get; }
    public CharacterRenderer CharacterRenderer { get; }
    public EnemyRenderer EnemyRenderer { get; }
    public CheckpointRenderer CheckpointRenderer { get; }
    public SoundBank Audio { get; }

    public static string GetLevelPath(int levelIndex)
    {
        int clamped = Math.Clamp(levelIndex, 1, LevelPaths.Length);
        return LevelPaths[clamped - 1];
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        ShimmerPass.Dispose();
        Audio.Dispose();
        Batch.Dispose();
        FontTexture.Dispose();
        Enemies.Dispose();
        Checkpoints.Dispose();
        Items.Dispose();
        Characters.Dispose();
        Tileset.Dispose();
        Shader.Dispose();
        _disposed = true;
    }
}
