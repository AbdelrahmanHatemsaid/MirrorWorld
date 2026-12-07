using MirrorWorld.Rendering;
using OpenTK.Mathematics;

namespace MirrorWorld.Game;

public sealed class BitmapFont
{
    public const int CellSize = 16;
    public const int Columns = 16;
    public const int MinAscii = 32;
    public const int MaxAscii = 127;
    public const float AdvanceRatio = 0.875f;

    private readonly Texture2D _texture;

    public BitmapFont(Texture2D fontTexture)
    {
        _texture = fontTexture ?? throw new ArgumentNullException(nameof(fontTexture));
    }

    public static SpriteRegion GetGlyphRegion(char ch, int textureWidth, int textureHeight)
    {
        int code = Math.Clamp((int)ch, MinAscii, MaxAscii) - MinAscii;
        int col = code % Columns;
        int row = code / Columns;
        return SpriteRegion.FromGrid(textureWidth, textureHeight, col, row, CellSize);
    }

    public static float MeasureWidth(string text, float scale = 1f)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0f;
        }

        return text.Length * CellSize * AdvanceRatio * scale;
    }

    public void DrawText(SpriteBatch batch, string text, Vector2 bottomLeft, float scale, Color4 color)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        float size = CellSize * scale;
        float step = size * AdvanceRatio;
        var glyphSize = new Vector2(size, size);

        for (int i = 0; i < text.Length; i++)
        {
            SpriteRegion region = GetGlyphRegion(text[i], _texture.Width, _texture.Height);
            var pos = new Vector2(bottomLeft.X + i * step, bottomLeft.Y);
            batch.Draw(_texture, pos, glyphSize, region, color);
        }
    }

    public void DrawCentered(SpriteBatch batch, string text, float centerX, float bottomY, float scale, Color4 color)
    {
        float width = MeasureWidth(text, scale);
        DrawText(batch, text, new Vector2(centerX - width * 0.5f, bottomY), scale, color);
    }
}
