using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class HazardEvaluator
{
    public static IReadOnlyList<IHazard> BuildFromLevel(LevelData level, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(map);

        var hazards = new List<IHazard>(level.Spikes.Length);
        foreach (SpikeData spike in level.Spikes)
        {
            hazards.Add(Spike.FromData(spike, map));
        }
        return hazards;
    }

    public bool Evaluate(
        IEnumerable<IHazard> hazards,
        Box2 realBounds,
        Box2 mirrorBounds,
        GameContext context)
    {
        ArgumentNullException.ThrowIfNull(hazards);
        ArgumentNullException.ThrowIfNull(context);

        if (context.LevelFinished)
        {
            return false;
        }

        foreach (IHazard hazard in hazards)
        {
            Box2 targetBounds = hazard.World == WorldId.Real ? realBounds : mirrorBounds;
            if (!hazard.Kills(targetBounds))
            {
                continue;
            }

            context.LevelFinished = true;
            context.LevelWon = false;
            context.EventBus.Publish(new LevelOutcomeEvent(
                Won: false,
                Reason: $"Touched {hazard.GetType().Name} in {hazard.World} world."));
            return true;
        }

        return false;
    }
}
