using MirrorWorld.Core;
using MirrorWorld.Rendering;
using OpenTK.Mathematics;

namespace MirrorWorld.Game;

public sealed class HudRenderer
{
    private const float TextScale = 1.0f;
    private const float BarHeight = 26f;
    private const float PaddingX = 10f;

    public static string FormatStatusText(int levelIndex, bool keyCollected)
    {
        int keyCount = keyCollected ? 1 : 0;
        return $"Level {levelIndex} - key {keyCount}/1";
    }

    public void Render(
        SpriteBatch batch,
        BitmapFont font,
        Texture2D tileset,
        Texture2D items,
        Camera2D camera,
        GameContext context,
        string levelName,
        bool checkpointActive = false)
    {
        float topY = GameConstants.WorldHeight;
        float barBottom = topY - BarHeight;
        var barRect = new Box2(0f, barBottom, GameConstants.WorldWidth, topY);
        var barBg = new Color4(0.04f, 0.05f, 0.10f, 0.80f);
        var whiteTile = tileset.GetGridRegion(0, 3);

        batch.Begin(camera.GetUiProjectionMatrix());
        batch.Draw(tileset, barRect, whiteTile, barBg);

        string status = FormatStatusText(context.CurrentLevelIndex, context.KeyCollected);
        string fullLabel = string.IsNullOrEmpty(levelName) ? status : $"{status}  ({levelName})";
        float textY = barBottom + (BarHeight - BitmapFont.CellSize * TextScale) * 0.5f;

        Color4 keyIconColor = context.KeyCollected
            ? Color4.White
            : new Color4(0.45f, 0.50f, 0.65f, 0.65f);
        batch.Draw(items, new Vector2(PaddingX, barBottom + 3f), new Vector2(20f, 20f), items.GetGridRegion(3, 1), keyIconColor);
        font.DrawText(batch, fullLabel, new Vector2(PaddingX + 24f, textY), TextScale, Color4.White);

        if (checkpointActive)
        {
            float cpX = PaddingX + 24f + BitmapFont.MeasureWidth(fullLabel, TextScale) + 14f;
            font.DrawText(batch, "[CP]", new Vector2(cpX, textY), TextScale, new Color4(0.32f, 0.94f, 0.78f, 1.0f));
        }

        const string restartHint = "[R] Restart";
        float hintWidth = BitmapFont.MeasureWidth(restartHint, TextScale);
        font.DrawText(
            batch,
            restartHint,
            new Vector2(GameConstants.WorldWidth - hintWidth - PaddingX, textY),
            TextScale,
            new Color4(0.70f, 0.82f, 0.96f, 0.90f));
        batch.End();
    }
}
