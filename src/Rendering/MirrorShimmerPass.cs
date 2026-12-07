using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class MirrorShimmerPass : IDisposable
{
    public static readonly Vector3 DefaultMirrorTint = new(0.76f, 0.82f, 1.15f);
    public const float DefaultShimmerStrength = 0.0032f;
    public const float DefaultGlowHeight = 0.14f;
    private const int FloatsPerVertex = 4;

    private readonly ShaderProgram _shader;
    private readonly FrameBuffer _frameBuffer;
    private readonly int _vao;
    private readonly int _vbo;
    private bool _disposed;

    public MirrorShimmerPass(int initialWidth, int initialHeight)
    {
        _shader = ShaderProgram.FromFiles("assets/shaders/mirror.vert", "assets/shaders/mirror.frag");
        _frameBuffer = new FrameBuffer(initialWidth, initialHeight);
        (_vao, _vbo) = CreateFullscreenQuad();
    }

    public Vector3 MirrorTint { get; set; } = DefaultMirrorTint;
    public float ShimmerStrength { get; set; } = DefaultShimmerStrength;
    public float GlowHeight { get; set; } = DefaultGlowHeight;

    public void BeginCapture(ViewportRect targetViewport, Color4 clearColor)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _frameBuffer.EnsureSize(targetViewport.Width, targetViewport.Height);
        _frameBuffer.Bind();
        GL.ClearColor(clearColor);
        GL.Clear(ClearBufferMask.ColorBufferBit);
    }

    public void EndCaptureAndRender(ViewportRect targetViewport, float elapsedTime)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        FrameBuffer.Unbind();
        GL.Viewport(targetViewport.X, targetViewport.Y, targetViewport.Width, targetViewport.Height);

        _shader.Use();
        _shader.SetInt("uSceneTexture", 0);
        _shader.SetFloat("uTime", elapsedTime);
        _shader.SetVector3("uMirrorTint", MirrorTint);
        _shader.SetFloat("uShimmerStrength", ShimmerStrength);
        _shader.SetFloat("uGlowHeight", GlowHeight);
        _frameBuffer.BindColorTexture(TextureUnit.Texture0);

        GL.BindVertexArray(_vao);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        GL.BindVertexArray(0);
    }

    public static float[] BuildFullscreenQuadVertices() => new[]
    {
        -1f, -1f, 0f, 0f,
         1f, -1f, 1f, 0f,
         1f,  1f, 1f, 1f,
         1f,  1f, 1f, 1f,
        -1f,  1f, 0f, 1f,
        -1f, -1f, 0f, 0f
    };

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
        _frameBuffer.Dispose();
        _shader.Dispose();
        _disposed = true;
    }

    private static (int vao, int vbo) CreateFullscreenQuad()
    {
        float[] vertices = BuildFullscreenQuadVertices();
        int vao = GL.GenVertexArray();
        int vbo = GL.GenBuffer();

        GL.BindVertexArray(vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);

        int stride = FloatsPerVertex * sizeof(float);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));

        GL.BindVertexArray(0);
        return (vao, vbo);
    }
}
