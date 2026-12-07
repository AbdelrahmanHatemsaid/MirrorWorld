using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;
using MirrorWorld.Rendering;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Game;

public sealed class MenuScreen : IGameScreen
{
    private readonly GameResources _resources;
    private readonly LevelData _previewLevel;
    private readonly TileMap _previewMap;

    public MenuScreen(GameResources resources)
    {
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _previewLevel = LevelLoader.LoadFromFile(GameResources.GetLevelPath(1));
        _previewMap = new TileMap(_previewLevel);
    }

    public IGameScreen Update(float dt, GameContext c)
    {
        if (c.CurrentInput.Jump)
        {
            _resources.Audio.PlayMenuStart();
            c.CurrentLevelIndex = 1;
            return new PlayingScreen(_resources, c);
        }

        return this;
    }

    public void Render(GameContext c)
    {
        _resources.Camera.Zoom = 1f;
        _resources.Camera.Position = Vector2.Zero;
        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);
        RenderBackgroundPreview(layout, c.ElapsedTime);

        ViewportLayout.EndScissorPass(layout.FullContentViewport);
        RenderMenuOverlay(c.ElapsedTime);
        ViewportLayout.RestoreWindowViewport(c.ViewportWidth, c.ViewportHeight);
    }

    private void RenderBackgroundPreview(ViewportLayout layout, float elapsedTime)
    {
        ViewportLayout.BeginWorldPass(layout.RealViewport, GameConstants.RealWorldClearColor);
        _resources.Batch.Begin(_resources.Camera.GetProjectionMatrix(mirrorY: false));
        _resources.LevelRenderer.RenderWorld(_resources.Batch, _resources.Tileset, _resources.Items, _previewMap, _previewLevel, WorldId.Real, elapsedTime: elapsedTime);
        _resources.Batch.End();

        _resources.ShimmerPass.BeginCapture(layout.MirrorViewport, GameConstants.MirrorWorldClearColor);
        _resources.Batch.Begin(_resources.Camera.GetProjectionMatrix(mirrorY: true), MirrorTransform.ReflectionMatrix);
        _resources.LevelRenderer.RenderWorld(_resources.Batch, _resources.Tileset, _resources.Items, _previewMap, _previewLevel, WorldId.Mirror, elapsedTime: elapsedTime);
        _resources.Batch.End();
        _resources.ShimmerPass.EndCaptureAndRender(layout.MirrorViewport, elapsedTime);
    }

    private void RenderMenuOverlay(float elapsedTime)
    {
        float halfW = GameConstants.WorldWidth * 0.5f;
        float halfH = GameConstants.WorldHeight;
        var backdrop = new Box2(0f, -halfH, GameConstants.WorldWidth, halfH);
        float pulse = 0.70f + 0.30f * MathF.Sin(elapsedTime * 3.5f);

        _resources.Batch.Begin(_resources.Camera.GetUiProjectionMatrix());
        _resources.Batch.Draw(_resources.Tileset, backdrop, _resources.Tileset.GetGridRegion(0, 3), new Color4(0.04f, 0.05f, 0.12f, 0.72f));

        _resources.Font.DrawCentered(_resources.Batch, "MIRROR WORLD", halfW, 92f, 2.5f, new Color4(0.65f, 0.96f, 1.0f, 1.0f));
        _resources.Font.DrawCentered(_resources.Batch, "Same Input. Flipped Physics.", halfW, 46f, 1.15f, new Color4(0.96f, 0.65f, 0.50f, 1.0f));
        _resources.Font.DrawCentered(_resources.Batch, "Move: A/D or Arrows   Jump: Space/W/Up   Restart: R", halfW, -40f, 0.95f, Color4.White);
        _resources.Font.DrawCentered(_resources.Batch, "Press SPACE to Start", halfW, -108f, 1.3f, new Color4(1.0f, 0.85f, 0.42f, pulse));
        _resources.Batch.End();
    }
}
