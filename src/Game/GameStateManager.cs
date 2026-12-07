using MirrorWorld.Core;

namespace MirrorWorld.Game;

public sealed class GameStateManager : IGameSystem, IDisposable
{
    private readonly Func<GameContext, IGameScreen>? _initialScreenFactory;
    private GameResources? _resources;
    private IGameScreen? _currentScreen;
    private bool _disposed;

    public GameStateManager(Func<GameContext, IGameScreen>? initialScreenFactory = null)
    {
        _initialScreenFactory = initialScreenFactory;
    }

    public IGameScreen? CurrentScreen => _currentScreen;

    public void Init(GameContext c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (_initialScreenFactory != null)
        {
            _currentScreen = _initialScreenFactory(c);
            return;
        }

        _resources = new GameResources(c.ViewportWidth, c.ViewportHeight);
        _currentScreen = new MenuScreen(_resources);
    }

    public void Update(float dt, GameContext c)
    {
        if (_currentScreen == null)
        {
            return;
        }

        IGameScreen next = _currentScreen.Update(dt, c);
        if (!ReferenceEquals(next, _currentScreen))
        {
            if (_currentScreen is IDisposable oldDisposable && next is not OutcomeScreen)
            {
                oldDisposable.Dispose();
            }

            _currentScreen = next;
        }
    }

    public void Render(GameContext c) => _currentScreen?.Render(c);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_currentScreen is IDisposable screenDisposable)
        {
            screenDisposable.Dispose();
            _currentScreen = null;
        }

        _resources?.Dispose();
        _resources = null;
        _disposed = true;
    }
}
