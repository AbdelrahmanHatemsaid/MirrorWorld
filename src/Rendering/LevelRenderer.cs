using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class LevelRenderer
{
    public void RenderWorld(
        SpriteBatch batch,
        Texture2D tileset,
        Texture2D items,
        TileMap map,
        LevelData level,
        WorldId world,
        bool keyCollected = false,
        bool doorUnlocked = false)
    {
        int spriteRow = world == WorldId.Real ? 0 : 1;
        for (int row = 0; row < map.Rows; row++)
        {
            for (int col = 0; col < map.Columns; col++)
            {
                TileType tile = map.GetTile(world, col, row);
                if (tile == TileType.Empty)
                {
                    continue;
                }

                Box2 dest = map.GetLocalTileBounds(world, col, row);
                SpriteRegion region = tileset.GetGridRegion(ResolveTileColumn(tile), spriteRow);
                batch.Draw(tileset, dest, region, Color4.White);
            }
        }

        DrawSpikes(batch, tileset, map, level, world);
        if (!keyCollected)
        {
            DrawInteractable(batch, items, map, level.Key, 0, world);
        }

        int doorCol = doorUnlocked ? 3 : 2;
        DrawInteractable(batch, items, map, level.Door, doorCol, world);
    }

    private static void DrawSpikes(
        SpriteBatch batch, Texture2D tileset, TileMap map, LevelData level, WorldId world)
    {
        foreach (SpikeData spike in level.Spikes)
        {
            if (spike.World != world)
            {
                continue;
            }

            Box2 dest = map.GetLocalTileBounds(world, spike.Col, spike.Row);
            int spriteCol = ResolveSpikeColumn(spike.Direction, world);
            batch.Draw(tileset, dest, tileset.GetGridRegion(spriteCol, 2), Color4.White);
        }
    }

    private static int ResolveSpikeColumn(string direction, WorldId world)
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

    private static void DrawInteractable(
        SpriteBatch batch, Texture2D items, TileMap map, InteractableData item, int spriteCol, WorldId world)
    {
        if (item.World != world || string.IsNullOrEmpty(item.Id))
        {
            return;
        }

        Box2 dest = map.GetLocalTileBounds(world, item.Col, item.Row);
        batch.Draw(items, dest, items.GetGridRegion(spriteCol, 0), Color4.White);
    }

    private static int ResolveTileColumn(TileType tile) => tile switch
    {
        TileType.Solid => 0,
        TileType.Ground => 1,
        TileType.Platform => 4,
        TileType.WorldOnlyPlatform => 5,
        _ => 0
    };
}
