using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class SpriteBatch : IDisposable
{
    public const int MaxQuads = 1024;
    public const int VerticesPerQuad = 4;
    public const int IndicesPerQuad = 6;
    public const int FloatsPerVertex = 8;

    private readonly ShaderProgram _shader;
    private readonly float[] _vertices = new float[MaxQuads * VerticesPerQuad * FloatsPerVertex];
    private readonly int _vao;
    private readonly int _vbo;
    private readonly int _ebo;

    private Texture2D? _activeTexture;
    private Matrix4 _projection;
    private Matrix4 _transform;
    private int _quadCount;
    private bool _isDrawing;
    private bool _disposed;

    public SpriteBatch(ShaderProgram shader)
    {
        _shader = shader ?? throw new ArgumentNullException(nameof(shader));
        (_vao, _vbo, _ebo) = CreateBuffers();
    }

    public void Begin(Matrix4 projection, Matrix4? transform = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_isDrawing)
        {
            throw new InvalidOperationException("SpriteBatch.Begin called before End.");
        }

        _projection = projection;
        _transform = transform ?? Matrix4.Identity;
        _activeTexture = null;
        _quadCount = 0;
        _isDrawing = true;
    }

    public void Draw(Texture2D texture, Box2 destination, SpriteRegion region, Color4 color)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(texture);
        if (!_isDrawing)
        {
            throw new InvalidOperationException("SpriteBatch.Draw called before Begin.");
        }

        if (_activeTexture != null && _activeTexture.Handle != texture.Handle)
        {
            Flush();
        }
        else if (_quadCount >= MaxQuads)
        {
            Flush();
        }

        _activeTexture = texture;
        WriteQuadVertices(_vertices, _quadCount, destination, region, color);
        _quadCount++;
    }

    public void Draw(Texture2D texture, Vector2 position, Vector2 size, SpriteRegion region, Color4 color) =>
        Draw(texture, new Box2(position, position + size), region, color);

    public void End()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_isDrawing)
        {
            throw new InvalidOperationException("SpriteBatch.End called before Begin.");
        }

        Flush();
        _isDrawing = false;
        _activeTexture = null;
    }

    public static void WriteQuadVertices(
        Span<float> buffer,
        int quadIndex,
        Box2 dest,
        SpriteRegion uv,
        Color4 color)
    {
        int offset = quadIndex * VerticesPerQuad * FloatsPerVertex;
        WriteVertex(buffer, offset + 0 * FloatsPerVertex, dest.Min.X, dest.Min.Y, uv.U0, uv.VBottom, color);
        WriteVertex(buffer, offset + 1 * FloatsPerVertex, dest.Max.X, dest.Min.Y, uv.U1, uv.VBottom, color);
        WriteVertex(buffer, offset + 2 * FloatsPerVertex, dest.Max.X, dest.Max.Y, uv.U1, uv.VTop, color);
        WriteVertex(buffer, offset + 3 * FloatsPerVertex, dest.Min.X, dest.Max.Y, uv.U0, uv.VTop, color);
    }

    public static uint[] BuildQuadIndices(int quadCapacity)
    {
        var indices = new uint[quadCapacity * IndicesPerQuad];
        for (int i = 0; i < quadCapacity; i++)
        {
            uint baseVertex = (uint)(i * VerticesPerQuad);
            int idx = i * IndicesPerQuad;
            indices[idx + 0] = baseVertex + 0;
            indices[idx + 1] = baseVertex + 1;
            indices[idx + 2] = baseVertex + 2;
            indices[idx + 3] = baseVertex + 2;
            indices[idx + 4] = baseVertex + 3;
            indices[idx + 5] = baseVertex + 0;
        }
        return indices;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        GL.DeleteBuffer(_vbo);
        GL.DeleteBuffer(_ebo);
        GL.DeleteVertexArray(_vao);
        _disposed = true;
    }

    private void Flush()
    {
        if (_quadCount == 0 || _activeTexture == null)
        {
            return;
        }

        _shader.Use();
        _shader.SetMatrix4("uProjection", _projection);
        _shader.SetMatrix4("uTransform", _transform);
        _shader.SetInt("uTexture", 0);
        _activeTexture.Bind(TextureUnit.Texture0);

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        int floatCount = _quadCount * VerticesPerQuad * FloatsPerVertex;
        GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, floatCount * sizeof(float), _vertices);
        GL.DrawElements(PrimitiveType.Triangles, _quadCount * IndicesPerQuad, DrawElementsType.UnsignedInt, 0);
        GL.BindVertexArray(0);

        _quadCount = 0;
    }

    private static void WriteVertex(
        Span<float> buffer, int offset, float x, float y, float u, float v, Color4 color)
    {
        buffer[offset + 0] = x;
        buffer[offset + 1] = y;
        buffer[offset + 2] = u;
        buffer[offset + 3] = v;
        buffer[offset + 4] = color.R;
        buffer[offset + 5] = color.G;
        buffer[offset + 6] = color.B;
        buffer[offset + 7] = color.A;
    }

    private static (int vao, int vbo, int ebo) CreateBuffers()
    {
        int vao = GL.GenVertexArray();
        int vbo = GL.GenBuffer();
        int ebo = GL.GenBuffer();

        GL.BindVertexArray(vao);

        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.BufferData(
            BufferTarget.ArrayBuffer,
            MaxQuads * VerticesPerQuad * FloatsPerVertex * sizeof(float),
            IntPtr.Zero,
            BufferUsageHint.DynamicDraw);

        uint[] indices = BuildQuadIndices(MaxQuads);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);
        GL.BufferData(
            BufferTarget.ElementArrayBuffer,
            indices.Length * sizeof(uint),
            indices,
            BufferUsageHint.StaticDraw);

        int stride = FloatsPerVertex * sizeof(float);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));
        GL.EnableVertexAttribArray(2);
        GL.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, stride, 4 * sizeof(float));

        GL.BindVertexArray(0);
        return (vao, vbo, ebo);
    }
}
