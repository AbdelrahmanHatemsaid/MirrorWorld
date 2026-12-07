using MirrorWorld.Core;
using MirrorWorld.Rendering;
using OpenTK.Mathematics;

namespace MirrorWorld.Game;

public sealed class OutcomeScreen : IGameScreen, IDisposable
{
    private readonly GameResources _resources;
    private readonly PlayingScreen _backgroundScreen;
    private readonly bool _won;
    private readonly string _reason;
    private bool _resumedBackground;
    private bool _disposed;

    public OutcomeScreen(GameResources resources, PlayingScreen backgroundScreen, bool won, string reason)
    {
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _backgroundScreen = backgroundScreen ?? throw new ArgumentNullException(nameof(backgroundScreen));
        _won = won;
        _reason = reason;
    }

    public IGameScreen Update(float dt, GameContext c)
    {
        if (c.CurrentInput.Restart)
        {
            _resources.Audio.PlayRestart();
            return new PlayingScreen(_resources, c);
        }

        if (!c.CurrentInput.Jump)
        {
            return this;
        }

        if (_won)
        {
            _resources.Audio.PlayMenuStart();
            if (c.CurrentLevelIndex < GameResources.LevelPaths.Length)
            {
                c.CurrentLevelIndex++;
                return new PlayingScreen(_resources, c);
            }

            c.CurrentLevelIndex = 1;
            return new MenuScreen(_resources);
        }

        if (_backgroundScreen.HasActiveCheckpoint)
        {
            _backgroundScreen.RespawnAtCheckpoint(c);
            _resumedBackground = true;
            return _backgroundScreen;
        }

        _resources.Audio.PlayRestart();
        return new PlayingScreen(_resources, c);
    }

    public void Render(GameContext c)
    {
        _backgroundScreen.Render(c);

        var layout = ViewportLayout.Compute(c.ViewportWidth, c.ViewportHeight);
        ViewportLayout.EndScissorPass(layout.FullContentViewport);

        float halfW = GameConstants.WorldWidth * 0.5f;
        var panel = new Box2(110f, -86f, GameConstants.WorldWidth - 110f, 86f);
        string headline = ResolveHeadline(c.CurrentLevelIndex);
        string prompt = ResolvePrompt(c.CurrentLevelIndex);
        Color4 titleColor = _won
            ? new Color4(0.45f, 0.96f, 0.80f, 1.0f)
            : new Color4(1.00f, 0.42f, 0.52f, 1.0f);

        _resources.Batch.Begin(_resources.Camera.GetUiProjectionMatrix());
        _resources.Batch.Draw(_resources.Tileset, panel, _resources.Tileset.GetGridRegion(0, 3), new Color4(0.05f, 0.06f, 0.13f, 0.90f));
        _resources.Font.DrawCentered(_resources.Batch, headline, halfW, 34f, 1.8f, titleColor);
        _resources.Font.DrawCentered(_resources.Batch, _reason, halfW, -8f, 0.95f, new Color4(0.84f, 0.88f, 0.98f, 1.0f));
        _resources.Font.DrawCentered(_resources.Batch, prompt, halfW, -54f, 1.05f, new Color4(1.0f, 0.85f, 0.42f, 1.0f));
        _resources.Batch.End();

        ViewportLayout.RestoreWindowViewport(c.ViewportWidth, c.ViewportHeight);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (!_resumedBackground)
        {
            _backgroundScreen.Dispose();
        }
        _disposed = true;
    }

    private string ResolveHeadline(int levelIndex) => _won
        ? (levelIndex >= GameResources.LevelPaths.Length ? "ALL LEVELS CLEAR!" : "LEVEL CLEAR!")
        : "SHATTERED!";

    private string ResolvePrompt(int levelIndex) => _won
        ? (levelIndex >= GameResources.LevelPaths.Length
            ? "SPACE: Menu   |   R: Replay"
            : "SPACE: Next Level   |   R: Replay")
        : (_backgroundScreen.HasActiveCheckpoint
            ? "SPACE: Checkpoint   |   R: Full Restart"
            : "R or SPACE: Retry Level");
}
