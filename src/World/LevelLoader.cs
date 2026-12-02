using System.Text.Json;
using System.Text.Json.Serialization;
using MirrorWorld.Core;

namespace MirrorWorld.World;

public static class LevelLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static LevelData LoadFromFile(string relativePath)
    {
        string resolved = AssetLocator.Resolve(relativePath);
        return LoadFromJson(File.ReadAllText(resolved));
    }

    public static LevelData LoadFromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        LevelData? data = JsonSerializer.Deserialize<LevelData>(json, JsonOptions);
        if (data == null)
        {
            throw new InvalidDataException("Level JSON deserialized to null.");
        }

        Validate(data);
        return data;
    }

    private static void Validate(LevelData data)
    {
        if (data.Columns <= 0 || data.Rows <= 0 || data.TileSize <= 0)
        {
            throw new InvalidDataException("Level dimensions and tileSize must be positive.");
        }

        ValidateLayer(data.RealLayer, data.Rows, data.Columns, nameof(data.RealLayer));
        ValidateLayer(data.MirrorLayer, data.Rows, data.Columns, nameof(data.MirrorLayer));
        ValidateCoord(data.RealSpawn, data.Columns, data.Rows, nameof(data.RealSpawn));
        ValidateCoord(data.MirrorSpawn, data.Columns, data.Rows, nameof(data.MirrorSpawn));
    }

    private static void ValidateLayer(int[][] layer, int rows, int cols, string name)
    {
        if (layer.Length != rows)
        {
            throw new InvalidDataException($"{name} expected {rows} rows, found {layer.Length}.");
        }

        for (int r = 0; r < rows; r++)
        {
            if (layer[r] == null || layer[r].Length != cols)
            {
                int found = layer[r]?.Length ?? 0;
                throw new InvalidDataException($"{name}[{r}] expected {cols} columns, found {found}.");
            }
        }
    }

    private static void ValidateCoord(GridCoord coord, int cols, int rows, string name)
    {
        if (coord.Col < 0 || coord.Col >= cols || coord.Row < 0 || coord.Row >= rows)
        {
            throw new InvalidDataException($"{name} ({coord.Col},{coord.Row}) is outside level bounds.");
        }
    }
}
