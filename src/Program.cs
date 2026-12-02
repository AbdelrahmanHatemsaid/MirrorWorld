using MirrorWorld.Core;
using MirrorWorld.Game;
using MirrorWorld.Player;

namespace MirrorWorld;

public static class Program
{
    public static void Main(string[] args)
    {
        var context = new GameContext(new GameEventBus());
        context.RegisterSystem(new GamePreviewSystem());

        using var window = new GameWindow(context);
        context.InputProvider = new KeyboardInputProvider(() => window.KeyboardState);
        window.Run();
    }
}
