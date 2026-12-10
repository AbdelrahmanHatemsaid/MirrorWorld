using MirrorWorld.Core;

namespace MirrorWorld.Player;

public readonly record struct InputSnapshot(
    bool MoveLeft,
    bool MoveRight,
    bool JumpPressed,
    bool RestartPressed,
    bool DropPressed = false)
{
    public InputCommand ToCommand()
    {
        float moveX = (MoveRight ? 1f : 0f) - (MoveLeft ? 1f : 0f);
        return new InputCommand(moveX, JumpPressed, RestartPressed, DropPressed);
    }
}
