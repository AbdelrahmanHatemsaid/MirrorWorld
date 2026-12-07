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

            return PublishLoss(context, DescribeHazardLoss(hazard));
        }

        return false;
    }

    public bool Evaluate(
        IEnumerable<IHazard> hazards,
        TileMap map,
        Box2 realBounds,
        Box2 mirrorBounds,
        GameContext context)
    {
        if (Evaluate(hazards, realBounds, mirrorBounds, context))
        {
            return true;
        }

        if (context.LevelFinished)
        {
            return false;
        }

        float mirrorBottom = -map.Rows * map.TileSize;
        if (realBounds.Max.Y < 0f)
        {
            return PublishLoss(context, "Fell into a pit in the Real World");
        }
        if (mirrorBounds.Min.Y > 0f || mirrorBounds.Max.Y < mirrorBottom)
        {
            return PublishLoss(context, "Fell into a pit in the Mirror World");
        }
        return false;
    }

    private static bool PublishLoss(GameContext context, string reason)
    {
        context.LevelFinished = true;
        context.LevelWon = false;
        context.EventBus.Publish(new LevelOutcomeEvent(Won: false, Reason: reason));
        return true;
    }

    private static string DescribeHazardLoss(IHazard hazard) => hazard switch
    {
        Spike => $"Touched spikes in the {hazard.World} World",
        Projectile => $"Hit by plasma bolt in the {hazard.World} World",
        ShooterEnemy => $"Collided with sentinel in the {hazard.World} World",
        _ => $"Hit hazard in the {hazard.World} World"
    };
}
