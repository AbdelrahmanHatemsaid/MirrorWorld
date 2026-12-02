using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class TileMap
{
    private readonly TileType[,] _realTiles;
    private readonly TileType[,] _mirrorTiles;

    public TileMap(LevelData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        Columns = data.Columns;
        Rows = data.Rows;
        TileSize = data.TileSize;
        RealSpawn = data.RealSpawn;
        MirrorSpawn = data.MirrorSpawn;

        _realTiles = ParseLayer(data.RealLayer, Rows, Columns);
        _mirrorTiles = ParseLayer(data.MirrorLayer, Rows, Columns);
    }

    public int Columns { get; }
    public int Rows { get; }
    public int TileSize { get; }
    public GridCoord RealSpawn { get; }
    public GridCoord MirrorSpawn { get; }

    public TileType GetTile(WorldId world, int col, int row)
    {
        if (col < 0 || col >= Columns || row < 0 || row >= Rows)
        {
            return TileType.Solid;
        }

        TileType[,] layer = world == WorldId.Real ? _realTiles : _mirrorTiles;
        return layer[row, col];
    }

    public bool IsSolid(WorldId world, int col, int row) =>
        GetTile(world, col, row) != TileType.Empty;

    public Box2 GetTileBounds(WorldId world, int col, int row)
    {
        float minX = col * TileSize;
        float minY = world == WorldId.Real
            ? (Rows - 1 - row) * TileSize
            : -(row + 1) * TileSize;
        return new Box2(minX, minY, minX + TileSize, minY + TileSize);
    }

    public Box2 GetLocalTileBounds(WorldId world, int col, int row)
    {
        float minX = col * TileSize;
        float minY = world == WorldId.Real
            ? (Rows - 1 - row) * TileSize
            : row * TileSize;
        return new Box2(minX, minY, minX + TileSize, minY + TileSize);
    }

    public Vector2 GetSpawnPosition(WorldId world)
    {
        GridCoord spawn = world == WorldId.Real ? RealSpawn : MirrorSpawn;
        Box2 cell = GetTileBounds(world, spawn.Col, spawn.Row);
        return cell.Min;
    }

    public List<Box2> GetOverlappingSolidTiles(WorldId world, Box2 bounds)
    {
        var result = new List<Box2>();
        int minCol = Math.Clamp((int)MathF.Floor(bounds.Min.X / TileSize), 0, Columns - 1);
        int maxCol = Math.Clamp((int)MathF.Floor((bounds.Max.X - 0.001f) / TileSize), 0, Columns - 1);

        for (int row = 0; row < Rows; row++)
        {
            for (int col = minCol; col <= maxCol; col++)
            {
                if (!IsSolid(world, col, row))
                {
                    continue;
                }

                Box2 tileBox = GetTileBounds(world, col, row);
                if (Overlaps(bounds, tileBox))
                {
                    result.Add(tileBox);
                }
            }
        }
        return result;
    }

    private static TileType[,] ParseLayer(int[][] source, int rows, int cols)
    {
        var grid = new TileType[rows, cols];
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                grid[r, c] = (TileType)source[r][c];
            }
        }
        return grid;
    }

    private static bool Overlaps(Box2 a, Box2 b) =>
        a.Min.X < b.Max.X && a.Max.X > b.Min.X &&
        a.Min.Y < b.Max.Y && a.Max.Y > b.Min.Y;
}
