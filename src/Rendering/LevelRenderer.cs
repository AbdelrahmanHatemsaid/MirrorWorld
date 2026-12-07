using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class LevelRenderer
{
    private const int PillarSpacing = 6;
    private const float PillarAlpha = 0.35f;
    private const float SpawnBeaconAlpha = 0.50f;
    private const float KeyBobAmplitude = 2.5f;
    private const float KeyBobSpeed = 4.0f;

    public void RenderWorld(
        SpriteBatch batch,
        Texture2D tileset,
        Texture2D items,
        TileMap map,
        LevelData level,
        WorldId world,
        bool keyCollected = false,
        bool doorUnlocked = false,
        float elapsedTime = 0f)
    {
        int spriteRow = world == WorldId.Real ? 0 : 1;
        DrawBackgroundDetails(batch, tileset, map, world, spriteRow, elapsedTime);
        DrawTiles(batch, tileset, map, world, spriteRow);
        DrawSpawnBeacon(batch, items, map, world);
        DrawSpikes(batch, tileset, map, level, world);
        DrawDoor(batch, tileset, items, map, level.Door, world, doorUnlocked, elapsedTime);

        if (!keyCollected)
        {
            DrawKey(batch, tileset, items, map, level.Key, world, elapsedTime);
        }
    }

    public static int ResolveGroundColumn(TileMap map, WorldId world, int col, int row)
    {
        bool leftGround = map.GetTile(world, col - 1, row) == TileType.Ground;
        bool rightGround = map.GetTile(world, col + 1, row) == TileType.Ground;
        if (!leftGround && rightGround)
        {
            return 2;
        }
        if (leftGround && !rightGround)
        {
            return 3;
        }
        return 1;
    }

    public static int ResolveKeyColumn(float elapsedTime) =>
        ((int)(MathF.Max(0f, elapsedTime) * 3f)) % 2;

    public static int ResolveDoorColumn(bool doorUnlocked) =>
        doorUnlocked ? 3 : 2;

    public static int ResolveSpikeColumn(string direction, WorldId world)
    {
        if (Enum.TryParse<SpikeDirection>(direction, ignoreCase: true, out var dir))
        {
            return dir switch
            {
                SpikeDirection.Up => world == WorldId.Real ? 0 : 1,
                SpikeDirection.Down => world == WorldId.Real ? 1 : 0,
                SpikeDirection.Left => 2,
                SpikeDirection.Right => 3,
                _ => 0
            };
        }
        return 0;
    }

    private static void DrawBackgroundDetails(
        SpriteBatch batch, Texture2D tileset, TileMap map, WorldId world, int spriteRow, float elapsedTime)
    {
        SpriteRegion pillar = tileset.GetGridRegion(6, spriteRow);
        var pillarColor = new Color4(0.85f, 0.88f, 1.0f, PillarAlpha);
        for (int col = PillarSpacing - 1; col < map.Columns - 1; col += PillarSpacing)
        {
            for (int row = 1; row < map.Rows - 1; row++)
            {
                if (map.GetTile(world, col, row) == TileType.Empty)
                {
                    batch.Draw(tileset, map.GetLocalTileBounds(world, col, row), pillar, pillarColor);
                }
            }
        }

        if (world == WorldId.Mirror)
        {
            float sparkleAlpha = 0.25f + 0.15f * MathF.Sin(elapsedTime * 2.5f);
            SpriteRegion sparkle = tileset.GetGridRegion(7, 1);
            var sparkleColor = new Color4(0.65f, 0.92f, 1.0f, sparkleAlpha);
            for (int col = 3; col < map.Columns - 2; col += 5)
            {
                batch.Draw(tileset, map.GetLocalTileBounds(world, col, 4), sparkle, sparkleColor);
            }
        }
    }

    private static void DrawTiles(SpriteBatch batch, Texture2D tileset, TileMap map, WorldId world, int spriteRow)
    {
        for (int row = 0; row < map.Rows; row++)
        {
            for (int col = 0; col < map.Columns; col++)
            {
                TileType tile = map.GetTile(world, col, row);
                if (tile == TileType.Empty)
                {
                    continue;
                }

                int colIndex = tile switch
                {
                    TileType.Solid => 0,
                    TileType.Ground => ResolveGroundColumn(map, world, col, row),
                    TileType.Platform => 4,
                    TileType.WorldOnlyPlatform => 5,
                    _ => 0
                };
                batch.Draw(tileset, map.GetLocalTileBounds(world, col, row), tileset.GetGridRegion(colIndex, spriteRow), Color4.White);
            }
        }
    }

    private static void DrawSpawnBeacon(SpriteBatch batch, Texture2D items, TileMap map, WorldId world)
    {
        GridCoord spawn = world == WorldId.Real ? map.RealSpawn : map.MirrorSpawn;
        int col = world == WorldId.Real ? 0 : 1;
        Box2 dest = map.GetLocalTileBounds(world, spawn.Col, spawn.Row);
        batch.Draw(items, dest, items.GetGridRegion(col, 1), new Color4(1f, 1f, 1f, SpawnBeaconAlpha));
    }

    private static void DrawSpikes(SpriteBatch batch, Texture2D tileset, TileMap map, LevelData level, WorldId world)
    {
        foreach (SpikeData spike in level.Spikes)
        {
            if (spike.World != world)
            {
                continue;
            }

            Box2 dest = map.GetLocalTileBounds(world, spike.Col, spike.Row);
            batch.Draw(tileset, dest, tileset.GetGridRegion(ResolveSpikeColumn(spike.Direction, world), 2), Color4.White);
        }
    }

    private static void DrawDoor(
        SpriteBatch batch, Texture2D tileset, Texture2D items, TileMap map, InteractableData door,
        WorldId world, bool doorUnlocked, float elapsedTime)
    {
        if (door.World != world || string.IsNullOrEmpty(door.Id))
        {
            return;
        }

        Box2 dest = map.GetLocalTileBounds(world, door.Col, door.Row);
        if (doorUnlocked)
        {
            float pulse = 0.35f + 0.15f * MathF.Sin(elapsedTime * 4f);
            var glowRect = new Box2(dest.Min - new Vector2(8f), dest.Max + new Vector2(8f));
            batch.Draw(tileset, glowRect, tileset.GetGridRegion(1, 3), new Color4(0.30f, 0.96f, 0.85f, pulse));
        }
        batch.Draw(items, dest, items.GetGridRegion(ResolveDoorColumn(doorUnlocked), 0), Color4.White);
    }

    private static void DrawKey(
        SpriteBatch batch, Texture2D tileset, Texture2D items, TileMap map, InteractableData key,
        WorldId world, float elapsedTime)
    {
        if (key.World != world || string.IsNullOrEmpty(key.Id))
        {
            return;
        }

        float bob = MathF.Sin(elapsedTime * KeyBobSpeed) * KeyBobAmplitude;
        Box2 baseBox = map.GetLocalTileBounds(world, key.Col, key.Row);
        var bobBox = new Box2(baseBox.Min.X, baseBox.Min.Y + bob, baseBox.Max.X, baseBox.Max.Y + bob);
        var glowBox = new Box2(bobBox.Min - new Vector2(6f), bobBox.Max + new Vector2(6f));

        batch.Draw(tileset, glowBox, tileset.GetGridRegion(1, 3), new Color4(1.0f, 0.85f, 0.30f, 0.32f));
        batch.Draw(items, bobBox, items.GetGridRegion(ResolveKeyColumn(elapsedTime), 0), Color4.White);
    }
}
