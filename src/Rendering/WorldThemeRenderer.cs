using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public static class WorldThemeRenderer
{
    private const int PillarSpacing = 6;

    public static void DrawBackdrop(
        SpriteBatch batch,
        Texture2D tileset,
        TileMap map,
        WorldId world,
        int spriteRow,
        float elapsedTime)
    {
        if (world == WorldId.Real)
        {
            DrawUpperWorldTheme(batch, tileset, map, spriteRow, elapsedTime);
        }
        else
        {
            DrawUnderworldCreepyTheme(batch, tileset, map, spriteRow, elapsedTime);
        }
    }

    private static void DrawUpperWorldTheme(
        SpriteBatch batch, Texture2D tileset, TileMap map, int spriteRow, float elapsedTime)
    {
        float mapW = map.Columns * map.TileSize;
        float mapH = map.Rows * map.TileSize;
        SpriteRegion white = tileset.GetGridRegion(0, 3);
        SpriteRegion glow = tileset.GetGridRegion(1, 3);
        SpriteRegion star = tileset.GetGridRegion(3, 3);

        // Warm golden-dusk horizon bands (y=0 is bottom near mirror line, y=mapH is top sky)
        batch.Draw(tileset, new Box2(0f, 0f, mapW, mapH * 0.42f), white, new Color4(0.95f, 0.68f, 0.35f, 0.06f));
        batch.Draw(tileset, new Box2(0f, 0f, mapW, mapH * 0.18f), white, new Color4(1.00f, 0.78f, 0.42f, 0.07f));

        // Soft warm sun/sanctuary halo in the upper sky
        var sunCenter = new Vector2(mapW * 0.70f, mapH * 0.72f);
        DrawCentered(batch, tileset, glow, sunCenter, 130f, new Color4(1.0f, 0.80f, 0.42f, 0.11f));
        DrawCentered(batch, tileset, glow, sunCenter, 68f, new Color4(1.0f, 0.90f, 0.62f, 0.16f));

        DrawPillars(batch, tileset, map, WorldId.Real, spriteRow, new Color4(0.96f, 0.88f, 0.76f, 0.36f));

        // Warm hanging lanterns on pillars
        for (int col = PillarSpacing - 1; col < map.Columns - 1; col += PillarSpacing)
        {
            int lanternRow = Math.Clamp(2, 1, map.Rows - 2);
            if (map.GetTile(WorldId.Real, col, lanternRow) != TileType.Empty)
            {
                continue;
            }

            Box2 cell = map.GetLocalTileBounds(WorldId.Real, col, lanternRow);
            float flicker = 0.28f + 0.08f * MathF.Sin(elapsedTime * 5.2f + col);
            DrawCentered(batch, tileset, glow, cell.Center, 34f, new Color4(1.0f, 0.72f, 0.26f, flicker));
            DrawCentered(batch, tileset, white, cell.Center, 5f, new Color4(1.0f, 0.92f, 0.62f, 0.85f));
        }

        // Drifting golden dust motes / fireflies
        for (int col = 2; col < map.Columns - 2; col += 4)
        {
            float baseX = (col + 0.5f) * map.TileSize + MathF.Sin(elapsedTime * 0.9f + col) * 10f;
            float baseY = mapH * (0.28f + 0.16f * ((col * 3) % 4)) + MathF.Cos(elapsedTime * 1.4f + col) * 8f;
            float alpha = 0.24f + 0.16f * MathF.Sin(elapsedTime * 2.8f + col * 1.7f);
            DrawCentered(batch, tileset, star, new Vector2(baseX, baseY), 10f, new Color4(1.0f, 0.86f, 0.45f, alpha));
        }
    }

    private static void DrawUnderworldCreepyTheme(
        SpriteBatch batch, Texture2D tileset, TileMap map, int spriteRow, float elapsedTime)
    {
        float mapW = map.Columns * map.TileSize;
        float mapH = map.Rows * map.TileSize;
        SpriteRegion white = tileset.GetGridRegion(0, 3);
        SpriteRegion glow = tileset.GetGridRegion(1, 3);
        SpriteRegion puff = tileset.GetGridRegion(2, 3);

        // Creepy crimson-violet abyssal mist (in Mirror local coords, y=0 is near mirror line, y=mapH is deep abyss)
        batch.Draw(tileset, new Box2(0f, mapH * 0.42f, mapW, mapH), white, new Color4(0.32f, 0.04f, 0.14f, 0.14f));
        batch.Draw(tileset, new Box2(0f, mapH * 0.70f, mapW, mapH), white, new Color4(0.22f, 0.02f, 0.18f, 0.20f));

        // Eerie blood-crimson void moon in the deep abyss
        var voidMoon = new Vector2(mapW * 0.34f, mapH * 0.68f);
        DrawCentered(batch, tileset, glow, voidMoon, 136f, new Color4(0.78f, 0.10f, 0.24f, 0.15f));
        DrawCentered(batch, tileset, glow, voidMoon, 62f, new Color4(0.92f, 0.22f, 0.35f, 0.12f));

        // Hanging chains descending from near the mirror boundary
        for (int col = 2; col < map.Columns - 2; col += 5)
        {
            float chainX = (col + 0.5f) * map.TileSize;
            float chainLen = map.TileSize * (1.8f + (col % 3) * 0.75f);
            batch.Draw(tileset, new Box2(chainX - 1f, 0f, chainX + 1f, chainLen), white, new Color4(0.30f, 0.20f, 0.34f, 0.55f));
            float tipPulse = 0.22f + 0.12f * MathF.Sin(elapsedTime * 3.1f + col);
            DrawCentered(batch, tileset, glow, new Vector2(chainX, chainLen), 16f, new Color4(0.86f, 0.14f, 0.34f, tipPulse));
        }

        DrawPillars(batch, tileset, map, WorldId.Mirror, spriteRow, new Color4(0.56f, 0.36f, 0.62f, 0.34f));

        // Blinking creepy eyes peering from dark empty pockets
        for (int col = 4; col < map.Columns - 3; col += 7)
        {
            int eyeRow = Math.Clamp(3 + (col % 3), 2, map.Rows - 2);
            if (map.GetTile(WorldId.Mirror, col, eyeRow) != TileType.Empty)
            {
                continue;
            }

            float blinkCycle = MathF.Sin(elapsedTime * 1.4f + col * 2.1f);
            if (blinkCycle < -0.78f)
            {
                continue;
            }

            Vector2 center = map.GetLocalTileBounds(WorldId.Mirror, col, eyeRow).Center;
            float eyeAlpha = 0.45f + 0.25f * MathF.Sin(elapsedTime * 2.5f + col);
            var eyeColor = new Color4(0.96f, 0.16f, 0.28f, eyeAlpha);
            DrawCentered(batch, tileset, glow, center + new Vector2(-5f, 0f), 9f, eyeColor);
            DrawCentered(batch, tileset, glow, center + new Vector2(5f, 0f), 9f, eyeColor);
            DrawCentered(batch, tileset, white, center + new Vector2(-5f, 0f), 2.5f, new Color4(1.0f, 0.65f, 0.70f, eyeAlpha));
            DrawCentered(batch, tileset, white, center + new Vector2(5f, 0f), 2.5f, new Color4(1.0f, 0.65f, 0.70f, eyeAlpha));
        }

        // Drifting spectral wisps
        for (int col = 3; col < map.Columns - 2; col += 5)
        {
            float x = (col + 0.5f) * map.TileSize + MathF.Sin(elapsedTime * 1.1f + col * 1.3f) * 12f;
            float y = mapH * 0.55f + MathF.Cos(elapsedTime * 1.7f + col) * 16f;
            float alpha = 0.20f + 0.12f * MathF.Sin(elapsedTime * 2.4f + col);
            DrawCentered(batch, tileset, puff, new Vector2(x, y), 18f, new Color4(0.68f, 0.18f, 0.46f, alpha));
        }
    }

    private static void DrawPillars(
        SpriteBatch batch, Texture2D tileset, TileMap map, WorldId world, int spriteRow, Color4 color)
    {
        SpriteRegion pillar = tileset.GetGridRegion(6, spriteRow);
        for (int col = PillarSpacing - 1; col < map.Columns - 1; col += PillarSpacing)
        {
            for (int row = 1; row < map.Rows - 1; row++)
            {
                if (map.GetTile(world, col, row) == TileType.Empty)
                {
                    batch.Draw(tileset, map.GetLocalTileBounds(world, col, row), pillar, color);
                }
            }
        }
    }

    private static void DrawCentered(
        SpriteBatch batch, Texture2D tileset, SpriteRegion region, Vector2 center, float size, Color4 color)
    {
        float half = size * 0.5f;
        batch.Draw(tileset, new Box2(center.X - half, center.Y - half, center.X + half, center.Y + half), region, color);
    }
}
