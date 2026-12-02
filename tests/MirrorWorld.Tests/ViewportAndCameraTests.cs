using MirrorWorld.Core;
using MirrorWorld.Rendering;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class ViewportAndCameraTests
{
    [Fact]
    public void ViewportLayout_Compute_StacksRealAboveMirrorWithCenteredAspect()
    {
        var layout = ViewportLayout.Compute(GameConstants.WindowWidth, GameConstants.WindowHeight);

        Assert.Equal(new ViewportRect(160, 360, 960, 360), layout.RealViewport);
        Assert.Equal(new ViewportRect(160, 0, 960, 360), layout.MirrorViewport);
        Assert.Equal(new ViewportRect(160, 0, 960, 720), layout.FullContentViewport);
        Assert.Equal(layout.RealViewport.Y, layout.MirrorViewport.Y + layout.MirrorViewport.Height);
    }

    [Fact]
    public void ViewportLayout_Compute_LetterboxesTallWindowAndClampsZeroSize()
    {
        var narrow = ViewportLayout.Compute(384, 800);
        Assert.Equal(384, narrow.RealViewport.Width);
        Assert.Equal(144, narrow.RealViewport.Height);
        Assert.Equal(narrow.RealViewport.Y, narrow.MirrorViewport.Y + narrow.MirrorViewport.Height);

        var tiny = ViewportLayout.Compute(0, -10);
        Assert.True(tiny.RealViewport.Width >= 1);
        Assert.True(tiny.RealViewport.Height >= 1);
    }

    [Fact]
    public void Camera2D_GetProjectionMatrix_MapsRealAndReflectedMirrorSymmetrically()
    {
        var camera = new Camera2D();
        Matrix4 realProj = camera.GetProjectionMatrix(mirrorY: false);
        Matrix4 mirrorProj = camera.GetProjectionMatrix(mirrorY: true);
        Matrix4 reflect = Matrix4.CreateScale(1f, -1f, 1f);

        var realPoint = new Vector4(128f, 64f, 0f, 1f);
        Vector4 realNdc = realPoint * realProj;

        Vector4 mirrorWorldPoint = realPoint * reflect;
        Vector4 mirrorNdc = mirrorWorldPoint * mirrorProj;

        Assert.Equal(realNdc.X, mirrorNdc.X, 4);
        Assert.Equal(-realNdc.Y, mirrorNdc.Y, 4);
    }

    [Fact]
    public void Camera2D_PositionAndZoom_UpdateProjectionBounds()
    {
        var camera = new Camera2D(768f, 288f)
        {
            Position = new Vector2(100f, 50f),
            Zoom = 2f
        };

        Matrix4 proj = camera.GetProjectionMatrix();
        Vector4 bottomLeftNdc = new Vector4(100f, 50f, 0f, 1f) * proj;
        Vector4 topRightNdc = new Vector4(100f + 384f, 50f + 144f, 0f, 1f) * proj;

        Assert.Equal(-1f, bottomLeftNdc.X, 4);
        Assert.Equal(-1f, bottomLeftNdc.Y, 4);
        Assert.Equal(1f, topRightNdc.X, 4);
        Assert.Equal(1f, topRightNdc.Y, 4);
    }

    [Fact]
    public void Camera2D_Constructor_ThrowsOnNonPositiveDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Camera2D(0f, 288f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Camera2D(768f, -1f));
    }
}
