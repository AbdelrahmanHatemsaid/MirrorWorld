using MirrorWorld.Core;
using MirrorWorld.Rendering;

namespace MirrorWorld.Tests;

public class ShimmerPassTests
{
    [Fact]
    public void MirrorShimmerPass_BuildFullscreenQuadVertices_CoversNdcAndUnitUv()
    {
        float[] verts = MirrorShimmerPass.BuildFullscreenQuadVertices();

        Assert.Equal(24, verts.Length);

        // Verify all x/y coordinates lie within [-1, 1] and u/v within [0, 1]
        for (int i = 0; i < verts.Length; i += 4)
        {
            Assert.InRange(verts[i + 0], -1f, 1f);
            Assert.InRange(verts[i + 1], -1f, 1f);
            Assert.InRange(verts[i + 2], 0f, 1f);
            Assert.InRange(verts[i + 3], 0f, 1f);
        }
    }

    [Fact]
    public void MirrorShimmerPass_DefaultParameters_AreWithinReasonableVisualBounds()
    {
        Assert.InRange(MirrorShimmerPass.DefaultShimmerStrength, 0.0005f, 0.02f);
        Assert.InRange(MirrorShimmerPass.DefaultGlowHeight, 0.01f, 0.5f);
        Assert.True(MirrorShimmerPass.DefaultMirrorTint.Z > MirrorShimmerPass.DefaultMirrorTint.X);
    }

    [Fact]
    public void MirrorShaders_ExistAndDeclareExpectedUniforms()
    {
        string vertSource = File.ReadAllText(AssetLocator.Resolve("assets/shaders/mirror.vert"));
        string fragSource = File.ReadAllText(AssetLocator.Resolve("assets/shaders/mirror.frag"));

        Assert.Contains("#version 330 core", vertSource);
        Assert.Contains("uSceneTexture", fragSource);
        Assert.Contains("uTime", fragSource);
        Assert.Contains("uMirrorTint", fragSource);
        Assert.Contains("uShimmerStrength", fragSource);
        Assert.Contains("uGlowHeight", fragSource);
    }
}
