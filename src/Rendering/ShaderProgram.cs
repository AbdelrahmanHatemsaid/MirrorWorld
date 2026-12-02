using MirrorWorld.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class ShaderProgram : IDisposable
{
    private readonly Dictionary<string, int> _uniformLocations = new();
    private bool _disposed;

    public ShaderProgram(string vertexSource, string fragmentSource)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vertexSource);
        ArgumentException.ThrowIfNullOrWhiteSpace(fragmentSource);

        int vertexShader = CompileShader(ShaderType.VertexShader, vertexSource);
        int fragmentShader = CompileShader(ShaderType.FragmentShader, fragmentSource);
        Handle = LinkProgram(vertexShader, fragmentShader);
    }

    public int Handle { get; private set; }

    public static ShaderProgram FromFiles(string vertexPath, string fragmentPath)
    {
        string resolvedVert = AssetLocator.Resolve(vertexPath);
        string resolvedFrag = AssetLocator.Resolve(fragmentPath);
        return new ShaderProgram(File.ReadAllText(resolvedVert), File.ReadAllText(resolvedFrag));
    }

    public void Use()
    {
        ThrowIfDisposed();
        GL.UseProgram(Handle);
    }

    public void SetInt(string name, int value)
    {
        ThrowIfDisposed();
        GL.Uniform1(GetUniformLocation(name), value);
    }

    public void SetFloat(string name, float value)
    {
        ThrowIfDisposed();
        GL.Uniform1(GetUniformLocation(name), value);
    }

    public void SetVector3(string name, Vector3 value)
    {
        ThrowIfDisposed();
        GL.Uniform3(GetUniformLocation(name), value);
    }

    public void SetMatrix4(string name, Matrix4 value)
    {
        ThrowIfDisposed();
        GL.UniformMatrix4(GetUniformLocation(name), false, ref value);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (Handle != 0)
        {
            GL.DeleteProgram(Handle);
            Handle = 0;
        }
        _disposed = true;
    }

    private int GetUniformLocation(string name)
    {
        if (_uniformLocations.TryGetValue(name, out int location))
        {
            return location;
        }

        location = GL.GetUniformLocation(Handle, name);
        _uniformLocations[name] = location;
        return location;
    }

    private static int CompileShader(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int status);

        if (status == 0)
        {
            string log = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new InvalidOperationException($"{type} compilation failed: {log}");
        }
        return shader;
    }

    private static int LinkProgram(int vertexShader, int fragmentShader)
    {
        int program = GL.CreateProgram();
        GL.AttachShader(program, vertexShader);
        GL.AttachShader(program, fragmentShader);
        GL.LinkProgram(program);

        GL.DetachShader(program, vertexShader);
        GL.DetachShader(program, fragmentShader);
        GL.DeleteShader(vertexShader);
        GL.DeleteShader(fragmentShader);

        GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int status);
        if (status == 0)
        {
            string log = GL.GetProgramInfoLog(program);
            GL.DeleteProgram(program);
            throw new InvalidOperationException($"Shader program link failed: {log}");
        }
        return program;
    }

    private void ThrowIfDisposed() =>
        ObjectDisposedException.ThrowIf(_disposed, this);
}
