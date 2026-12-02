using MirrorWorld.Core;
using MirrorWorld.Player;

namespace MirrorWorld.Tests;

public class InputProviderTests
{
    [Theory]
    [InlineData(false, false, 0f)]
    [InlineData(true, false, -1f)]
    [InlineData(false, true, 1f)]
    [InlineData(true, true, 0f)]
    public void InputSnapshot_ToCommand_MapsHorizontalMovement(bool left, bool right, float expectedMoveX)
    {
        var snapshot = new InputSnapshot(left, right, JumpPressed: false, RestartPressed: false);

        InputCommand cmd = snapshot.ToCommand();

        Assert.Equal(expectedMoveX, cmd.MoveX);
        Assert.False(cmd.Jump);
        Assert.False(cmd.Restart);
    }

    [Fact]
    public void InputSnapshot_ToCommand_PreservesJumpAndRestartFlags()
    {
        var snapshot = new InputSnapshot(MoveLeft: false, MoveRight: true, JumpPressed: true, RestartPressed: true);

        InputCommand cmd = snapshot.ToCommand();

        Assert.Equal(1f, cmd.MoveX);
        Assert.True(cmd.Jump);
        Assert.True(cmd.Restart);
    }

    [Fact]
    public void KeyboardInputProvider_Poll_UsesInjectedSnapshotSource()
    {
        var current = new InputSnapshot(MoveLeft: true, MoveRight: false, JumpPressed: true, RestartPressed: false);
        IInputProvider provider = new KeyboardInputProvider(() => current);

        InputCommand first = provider.Poll();
        Assert.Equal(new InputCommand(-1f, true, false), first);

        current = new InputSnapshot(MoveLeft: false, MoveRight: false, JumpPressed: false, RestartPressed: true);
        InputCommand second = provider.Poll();
        Assert.Equal(new InputCommand(0f, false, true), second);
    }

    [Fact]
    public void KeyboardInputProvider_Constructor_ThrowsOnNullSource()
    {
        Assert.Throws<ArgumentNullException>(() => new KeyboardInputProvider((Func<InputSnapshot>)null!));
        Assert.Throws<ArgumentNullException>(() =>
            new KeyboardInputProvider((Func<OpenTK.Windowing.GraphicsLibraryFramework.KeyboardState>)null!));
    }

    [Fact]
    public void GameContext_SupportsInjectedInputProvider()
    {
        var context = new GameContext();
        Assert.Equal(InputCommand.None, context.CurrentInput);

        IInputProvider stub = new KeyboardInputProvider(() => new InputSnapshot(false, true, true, false));
        context.InputProvider = stub;
        context.CurrentInput = context.InputProvider.Poll();

        Assert.Equal(new InputCommand(1f, true, false), context.CurrentInput);
    }
}
