using OpenTK.Mathematics;

namespace MirrorWorld.MirrorLogic;

public static class MirrorTransform
{
    public static readonly Matrix4 ReflectionMatrix = Matrix4.CreateScale(1f, -1f, 1f);

    public static Vector2 ReflectPoint(Vector2 realPosition) =>
        (new Vector4(realPosition.X, realPosition.Y, 0f, 1f) * ReflectionMatrix).Xy;

    public static Box2 ReflectBounds(Box2 bounds)
    {
        Vector2 min = ReflectPoint(new Vector2(bounds.Min.X, bounds.Max.Y));
        Vector2 max = ReflectPoint(new Vector2(bounds.Max.X, bounds.Min.Y));
        return new Box2(min, max);
    }

    public static float InvertGravity(float realGravity) => -realGravity;

    public static float InvertVerticalVelocity(float velocityY) => -velocityY;
}
