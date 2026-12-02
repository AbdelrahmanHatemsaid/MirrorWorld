using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class Camera2D
{
    private float _zoom = 1f;

    public Camera2D(
        float worldWidth = GameConstants.WorldWidth,
        float worldHeight = GameConstants.WorldHeight)
    {
        if (worldWidth <= 0f || worldHeight <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(worldWidth), "World dimensions must be positive.");
        }

        WorldWidth = worldWidth;
        WorldHeight = worldHeight;
    }

    public Vector2 Position { get; set; }
    public float WorldWidth { get; }
    public float WorldHeight { get; }

    public float Zoom
    {
        get => _zoom;
        set => _zoom = MathF.Max(0.05f, value);
    }

    public Matrix4 GetProjectionMatrix(bool mirrorY = false)
    {
        float viewWidth = WorldWidth / _zoom;
        float viewHeight = WorldHeight / _zoom;
        float left = Position.X;
        float right = Position.X + viewWidth;

        if (!mirrorY)
        {
            return Matrix4.CreateOrthographicOffCenter(left, right, Position.Y, Position.Y + viewHeight, -1f, 1f);
        }

        return Matrix4.CreateOrthographicOffCenter(left, right, -(Position.Y + viewHeight), -Position.Y, -1f, 1f);
    }

    public Matrix4 GetStackedProjectionMatrix()
    {
        float viewWidth = WorldWidth / _zoom;
        float viewHeight = WorldHeight / _zoom;
        return Matrix4.CreateOrthographicOffCenter(
            Position.X,
            Position.X + viewWidth,
            -(Position.Y + viewHeight),
            Position.Y + viewHeight,
            -1f,
            1f);
    }
}
