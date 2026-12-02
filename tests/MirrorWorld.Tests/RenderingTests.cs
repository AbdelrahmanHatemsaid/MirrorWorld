using MirrorWorld.Core;
using MirrorWorld.Rendering;
using OpenTK.Mathematics;

namespace MirrorWorld.Tests;

public class RenderingTests
{
    [Fact]
    public void SpriteRegion_FromGrid_MapsTopLeftPngCellToOpenGlUv()
    {
        // 256x128 tileset, cell (0,0) of 32x32 sits at top-left (vTop=1.0, vBottom=0.75)
        var region = SpriteRegion.FromGrid(256, 128, 0, 0, 32);

        Assert.Equal(0f, region.U0, 4);
        Assert.Equal(0.125f, region.U1, 4);
        Assert.Equal(1.0f, region.VTop, 4);
        Assert.Equal(0.75f, region.VBottom, 4);
    }

    [Fact]
    public void SpriteRegion_FromGrid_MapsBottomRightCellCorrectly()
    {
        // 128x64 items sheet, cell (3,1) of 32x32 sits at bottom-right (vTop=0.5, vBottom=0.0)
        var region = SpriteRegion.FromGrid(128, 64, 3, 1, 32);

        Assert.Equal(0.75f, region.U0, 4);
        Assert.Equal(1.0f, region.U1, 4);
        Assert.Equal(0.5f, region.VTop, 4);
        Assert.Equal(0.0f, region.VBottom, 4);
    }

    [Fact]
    public void SpriteRegion_FromPixels_ThrowsOnNonPositiveDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteRegion.FromPixels(0, 64, 0, 0, 32, 32));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteRegion.FromPixels(64, 0, 0, 0, 32, 32));
    }

    [Fact]
    public void SpriteBatch_WriteQuadVertices_PacksFourVerticesWithUvAndColor()
    {
        var buffer = new float[SpriteBatch.VerticesPerQuad * SpriteBatch.FloatsPerVertex];
        var dest = new Box2(10f, 20f, 42f, 52f);
        var uv = new SpriteRegion(0.25f, 0.5f, 0.5f, 0.75f);
        var color = new Color4(0.5f, 0.25f, 0.75f, 1.0f);

        SpriteBatch.WriteQuadVertices(buffer, 0, dest, uv, color);

        // Bottom-left vertex (index 0)
        Assert.Equal(10f, buffer[0], 4);
        Assert.Equal(20f, buffer[1], 4);
        Assert.Equal(0.25f, buffer[2], 4);
        Assert.Equal(0.5f, buffer[3], 4);
        Assert.Equal(0.5f, buffer[4], 4);

        // Top-right vertex (index 2)
        int v2 = 2 * SpriteBatch.FloatsPerVertex;
        Assert.Equal(42f, buffer[v2 + 0], 4);
        Assert.Equal(52f, buffer[v2 + 1], 4);
        Assert.Equal(0.5f, buffer[v2 + 2], 4);
        Assert.Equal(0.75f, buffer[v2 + 3], 4);
        Assert.Equal(1.0f, buffer[v2 + 7], 4);
    }

    [Fact]
    public void SpriteBatch_BuildQuadIndices_CreatesTwoTrianglesPerQuad()
    {
        uint[] indices = SpriteBatch.BuildQuadIndices(2);

        Assert.Equal(12, indices.Length);
        Assert.Equal(new uint[] { 0, 1, 2, 2, 3, 0, 4, 5, 6, 6, 7, 4 }, indices);
    }

    [Fact]
    public void AssetLocator_ResolvesShaderAndSpriteAssets()
    {
        string vert = AssetLocator.Resolve("assets/shaders/sprite.vert");
        string frag = AssetLocator.Resolve("assets/shaders/sprite.frag");
        string tiles = AssetLocator.Resolve("assets/sprites/tileset.png");

        Assert.True(File.Exists(vert));
        Assert.True(File.Exists(frag));
        Assert.True(File.Exists(tiles));
    }
}
