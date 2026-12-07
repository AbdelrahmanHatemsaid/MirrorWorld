using MirrorWorld.Core;

namespace MirrorWorld.World;

public sealed class LevelData
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int TileSize { get; init; } = GameConstants.TileSize;
    public int Columns { get; init; } = GameConstants.LevelColumns;
    public int Rows { get; init; } = GameConstants.LevelRows;
    public float CameraZoom { get; init; } = 1f;
    public GridCoord RealSpawn { get; init; }
    public GridCoord MirrorSpawn { get; init; }
    public int[][] RealLayer { get; init; } = Array.Empty<int[]>();
    public int[][] MirrorLayer { get; init; } = Array.Empty<int[]>();
    public SpikeData[] Spikes { get; init; } = Array.Empty<SpikeData>();
    public EnemyData[] Enemies { get; init; } = Array.Empty<EnemyData>();
    public CheckpointData[] Checkpoints { get; init; } = Array.Empty<CheckpointData>();
    public InteractableData Key { get; init; } = new(string.Empty, WorldId.Real, 0, 0);
    public InteractableData Door { get; init; } = new(string.Empty, WorldId.Real, 0, 0);
}

public readonly record struct GridCoord(int Col, int Row);

public readonly record struct SpikeData(WorldId World, int Col, int Row, string Direction);

public readonly record struct CheckpointData(string Id, int Col, int RealRow, int MirrorRow);

public readonly record struct EnemyData(
    WorldId World,
    int Col,
    int Row,
    float PatrolRangeTiles = 0f,
    float FireInterval = 3.2f,
    float ProjectileSpeed = 210f);

public readonly record struct InteractableData(string Id, WorldId World, int Col, int Row);
