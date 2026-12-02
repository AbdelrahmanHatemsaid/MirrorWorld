using MirrorWorld.Core;
using OpenTK.Graphics.OpenGL4;
using StbImageSharp;

namespace MirrorWorld.Rendering;

public sealed class Texture2D : IDisposable
{
    private bool _disposed;

    public Texture2D(int width, int height, byte[] rgbaPixels, bool nearestFilter = true)
    {
        ArgumentNullException.ThrowIfNull(rgbaPixels);
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Texture dimensions must be positive.");
        }

        Width = width;
        Height = height;
        Handle = UploadRgbaTexture(width, height, rgbaPixels, nearestFilter);
    }

    public int Handle { get; private set; }
    public int Width { get; }
    public int Height { get; }

    public static Texture2D FromFile(string path, bool nearestFilter = true)
    {
        string resolved = AssetLocator.Resolve(path);
        StbImage.stbi_set_flip_vertically_on_load(1);
        using var stream = File.OpenRead(resolved);
        ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        return new Texture2D(image.Width, image.Height, image.Data, nearestFilter);
    }

    public void Bind(TextureUnit unit = TextureUnit.Texture0)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        GL.ActiveTexture(unit);
        GL.BindTexture(TextureTarget.Texture2D, Handle);
    }

    public SpriteRegion GetGridRegion(int col, int row, int cellSize = GameConstants.TileSize) =>
        SpriteRegion.FromGrid(Width, Height, col, row, cellSize);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (Handle != 0)
        {
            GL.DeleteTexture(Handle);
            Handle = 0;
        }
        _disposed = true;
    }

    private static int UploadRgbaTexture(int width, int height, byte[] rgbaPixels, bool nearestFilter)
    {
        int handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, handle);

        var filter = nearestFilter ? TextureMinFilter.Nearest : TextureMinFilter.Linear;
        var magFilter = nearestFilter ? TextureMagFilter.Nearest : TextureMagFilter.Linear;
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)filter);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)magFilter);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.TexImage2D(
            TextureTarget.Texture2D,
            0,
            PixelInternalFormat.Rgba8,
            width,
            height,
            0,
            PixelFormat.Rgba,
            PixelType.UnsignedByte,
            rgbaPixels);

        GL.BindTexture(TextureTarget.Texture2D, 0);
        return handle;
    }
}
