using OpenTK.Graphics.OpenGL4;

namespace MirrorWorld.Rendering;

public sealed class FrameBuffer : IDisposable
{
    private bool _disposed;

    public FrameBuffer(int width, int height)
    {
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
        (FboHandle, ColorTextureHandle) = CreateFramebuffer(Width, Height);
    }

    public int FboHandle { get; private set; }
    public int ColorTextureHandle { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    public void EnsureSize(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        int targetW = Math.Max(1, width);
        int targetH = Math.Max(1, height);
        if (targetW == Width && targetH == Height)
        {
            return;
        }

        Width = targetW;
        Height = targetH;
        GL.BindTexture(TextureTarget.Texture2D, ColorTextureHandle);
        GL.TexImage2D(
            TextureTarget.Texture2D,
            0,
            PixelInternalFormat.Rgba8,
            Width,
            Height,
            0,
            PixelFormat.Rgba,
            PixelType.UnsignedByte,
            IntPtr.Zero);
        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public void Bind()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, FboHandle);
        GL.Disable(EnableCap.ScissorTest);
        GL.Viewport(0, 0, Width, Height);
    }

    public static void Unbind() =>
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

    public void BindColorTexture(TextureUnit unit = TextureUnit.Texture0)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        GL.ActiveTexture(unit);
        GL.BindTexture(TextureTarget.Texture2D, ColorTextureHandle);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (ColorTextureHandle != 0)
        {
            GL.DeleteTexture(ColorTextureHandle);
            ColorTextureHandle = 0;
        }

        if (FboHandle != 0)
        {
            GL.DeleteFramebuffer(FboHandle);
            FboHandle = 0;
        }
        _disposed = true;
    }

    private static (int fbo, int colorTex) CreateFramebuffer(int width, int height)
    {
        int fbo = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, fbo);

        int colorTex = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, colorTex);
        GL.TexImage2D(
            TextureTarget.Texture2D,
            0,
            PixelInternalFormat.Rgba8,
            width,
            height,
            0,
            PixelFormat.Rgba,
            PixelType.UnsignedByte,
            IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.FramebufferTexture2D(
            FramebufferTarget.Framebuffer,
            FramebufferAttachment.ColorAttachment0,
            TextureTarget.Texture2D,
            colorTex,
            0);

        FramebufferErrorCode status = GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer);
        GL.BindTexture(TextureTarget.Texture2D, 0);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

        if (status != FramebufferErrorCode.FramebufferComplete)
        {
            GL.DeleteTexture(colorTex);
            GL.DeleteFramebuffer(fbo);
            throw new InvalidOperationException($"Framebuffer incomplete: {status}");
        }

        return (fbo, colorTex);
    }
}
