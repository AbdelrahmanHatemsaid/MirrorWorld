using MirrorWorld.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public readonly record struct ViewportRect(int X, int Y, int Width, int Height);

public sealed class ViewportLayout
{
    public ViewportLayout(
        ViewportRect realViewport,
        ViewportRect mirrorViewport,
        ViewportRect fullContentViewport)
    {
        RealViewport = realViewport;
        MirrorViewport = mirrorViewport;
        FullContentViewport = fullContentViewport;
    }

    public ViewportRect RealViewport { get; }
    public ViewportRect MirrorViewport { get; }
    public ViewportRect FullContentViewport { get; }

    public static ViewportLayout Compute(int windowWidth, int windowHeight)
    {
        int safeWidth = Math.Max(1, windowWidth);
        int safeHeight = Math.Max(1, windowHeight);

        float logicalWidth = GameConstants.WorldWidth;
        float logicalTotalHeight = GameConstants.WorldHeight * 2f;
        float scale = MathF.Min(safeWidth / logicalWidth, safeHeight / logicalTotalHeight);

        int contentWidth = Math.Max(1, (int)MathF.Round(logicalWidth * scale));
        int halfHeight = Math.Max(1, (int)MathF.Round(GameConstants.WorldHeight * scale));

        int offsetX = (safeWidth - contentWidth) / 2;
        int offsetY = (safeHeight - halfHeight * 2) / 2;

        var mirror = new ViewportRect(offsetX, offsetY, contentWidth, halfHeight);
        var real = new ViewportRect(offsetX, offsetY + halfHeight, contentWidth, halfHeight);
        var full = new ViewportRect(offsetX, offsetY, contentWidth, halfHeight * 2);
        return new ViewportLayout(real, mirror, full);
    }

    public static void BeginWorldPass(ViewportRect viewport, Color4 clearColor)
    {
        GL.Enable(EnableCap.ScissorTest);
        GL.Viewport(viewport.X, viewport.Y, viewport.Width, viewport.Height);
        GL.Scissor(viewport.X, viewport.Y, viewport.Width, viewport.Height);
        GL.ClearColor(clearColor);
        GL.Clear(ClearBufferMask.ColorBufferBit);
    }

    public static void EndScissorPass(ViewportRect viewport)
    {
        GL.Disable(EnableCap.ScissorTest);
        GL.Viewport(viewport.X, viewport.Y, viewport.Width, viewport.Height);
    }

    public static void RestoreWindowViewport(int windowWidth, int windowHeight)
    {
        GL.Disable(EnableCap.ScissorTest);
        GL.Viewport(0, 0, Math.Max(1, windowWidth), Math.Max(1, windowHeight));
    }
}
