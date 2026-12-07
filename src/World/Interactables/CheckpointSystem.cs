using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class CheckpointSystem
{
    private readonly List<Checkpoint> _checkpoints;

    public CheckpointSystem(IEnumerable<Checkpoint> checkpoints)
    {
        _checkpoints = new List<Checkpoint>(checkpoints ?? throw new ArgumentNullException(nameof(checkpoints)));
    }

    public IReadOnlyList<Checkpoint> Checkpoints => _checkpoints;
    public Checkpoint? ActiveCheckpoint { get; private set; }
    public bool KeyCollectedAtCheckpoint { get; private set; }
    public bool HasActiveCheckpoint => ActiveCheckpoint != null;

    public static CheckpointSystem FromLevel(LevelData level, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(map);

        var items = new List<Checkpoint>(level.Checkpoints.Length);
        foreach (CheckpointData data in level.Checkpoints)
        {
            items.Add(Checkpoint.FromData(data, map));
        }
        return new CheckpointSystem(items);
    }

    public bool Evaluate(Box2 realBounds, Box2 mirrorBounds, GameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.LevelFinished)
        {
            return false;
        }

        foreach (Checkpoint cp in _checkpoints)
        {
            if (cp.IsActivated || !cp.IsTriggeredBy(realBounds, mirrorBounds))
            {
                continue;
            }

            cp.Activate();
            ActiveCheckpoint = cp;
            KeyCollectedAtCheckpoint = context.KeyCollected;
            return true;
        }

        return false;
    }

    public void Reset()
    {
        foreach (Checkpoint cp in _checkpoints)
        {
            cp.Reset();
        }
        ActiveCheckpoint = null;
        KeyCollectedAtCheckpoint = false;
    }
}
