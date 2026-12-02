using MirrorWorld.Core;
using MirrorWorld.Player;

namespace MirrorWorld;

public static class Program
{
    public static void Main(string[] args)
    {
        var context = new GameContext(new GameEventBus());
        context.RegisterSystem(new PlayerPreviewSystem());

        using var window = new GameWindow(context);
        context.InputProvider = new KeyboardInputProvider(() => window.KeyboardState);
        window.Run();
    }
}
