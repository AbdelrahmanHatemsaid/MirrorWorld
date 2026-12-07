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
    public float ViewWidth => WorldWidth / _zoom;
    public float ViewHeight => WorldHeight / _zoom;

    public float Zoom
    {
        get => _zoom;
        set => _zoom = MathF.Max(0.05f, value);
    }

    public void FollowHorizontal(float targetCenterX, float levelWidthPixels)
    {
        float maxX = MathF.Max(0f, levelWidthPixels - ViewWidth);
        float clampedX = Math.Clamp(targetCenterX - ViewWidth * 0.5f, 0f, maxX);
        Position = new Vector2(clampedX, 0f);
    }

    public Matrix4 GetProjectionMatrix(bool mirrorY = false)
    {
        float left = Position.X;
        float right = Position.X + ViewWidth;

        if (!mirrorY)
        {
            return Matrix4.CreateOrthographicOffCenter(left, right, Position.Y, Position.Y + ViewHeight, -1f, 1f);
        }

        return Matrix4.CreateOrthographicOffCenter(left, right, -(Position.Y + ViewHeight), -Position.Y, -1f, 1f);
    }

    public Matrix4 GetStackedProjectionMatrix() =>
        Matrix4.CreateOrthographicOffCenter(
            Position.X,
            Position.X + ViewWidth,
            -(Position.Y + ViewHeight),
            Position.Y + ViewHeight,
            -1f,
            1f);

    public Matrix4 GetUiProjectionMatrix() =>
        Matrix4.CreateOrthographicOffCenter(0f, WorldWidth, -WorldHeight, WorldHeight, -1f, 1f);
}
