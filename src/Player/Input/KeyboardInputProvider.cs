using MirrorWorld.Core;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace MirrorWorld.Player;

public sealed class KeyboardInputProvider : IInputProvider
{
    private readonly Func<InputSnapshot> _snapshotSource;

    public KeyboardInputProvider(Func<KeyboardState> keyboardSource)
    {
        ArgumentNullException.ThrowIfNull(keyboardSource);
        _snapshotSource = () => ReadKeyboard(keyboardSource());
    }

    public KeyboardInputProvider(Func<InputSnapshot> snapshotSource)
    {
        _snapshotSource = snapshotSource ?? throw new ArgumentNullException(nameof(snapshotSource));
    }

    public InputCommand Poll() => _snapshotSource().ToCommand();

    private static InputSnapshot ReadKeyboard(KeyboardState state)
    {
        bool left = state.IsKeyDown(Keys.A) || state.IsKeyDown(Keys.Left);
        bool right = state.IsKeyDown(Keys.D) || state.IsKeyDown(Keys.Right);
        bool jump = state.IsKeyPressed(Keys.Space)
            || state.IsKeyPressed(Keys.W)
            || state.IsKeyPressed(Keys.Up);
        bool drop = state.IsKeyPressed(Keys.S) || state.IsKeyPressed(Keys.Down);
        bool restart = state.IsKeyPressed(Keys.R);
        return new InputSnapshot(left, right, jump, restart, drop);
    }
}
