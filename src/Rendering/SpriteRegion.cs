namespace MirrorWorld.Rendering;

public readonly record struct SpriteRegion(float U0, float VBottom, float U1, float VTop)
{
    public static SpriteRegion Full => new(0f, 0f, 1f, 1f);

    public static SpriteRegion FromPixels(
        int textureWidth,
        int textureHeight,
        int x,
        int y,
        int width,
        int height)
    {
        if (textureWidth <= 0 || textureHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(textureWidth), "Texture dimensions must be positive.");
        }

        float u0 = x / (float)textureWidth;
        float u1 = (x + width) / (float)textureWidth;
        float vTop = 1f - (y / (float)textureHeight);
        float vBottom = 1f - ((y + height) / (float)textureHeight);
        return new SpriteRegion(u0, vBottom, u1, vTop);
    }

    public static SpriteRegion FromGrid(
        int textureWidth,
        int textureHeight,
        int col,
        int row,
        int cellSize) =>
        FromPixels(textureWidth, textureHeight, col * cellSize, row * cellSize, cellSize, cellSize);
}
