using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class WinCondition : IDisposable
{
    private readonly List<IInteractable> _interactables;

    public WinCondition(Key key, Door door)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Door = door ?? throw new ArgumentNullException(nameof(door));
        _interactables = new List<IInteractable> { Key, Door };
    }

    public Key Key { get; }
    public Door Door { get; }
    public IReadOnlyList<IInteractable> Interactables => _interactables;

    public static WinCondition FromLevel(LevelData level, TileMap map, GameEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(eventBus);

        var key = Key.FromData(level.Key, map);
        var door = Door.FromData(level.Door, map);
        door.SubscribeToKeyEvents(eventBus);
        return new WinCondition(key, door);
    }

    public void Evaluate(Box2 realBounds, Box2 mirrorBounds, GameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.LevelFinished)
        {
            return;
        }

        foreach (IInteractable item in _interactables)
        {
            Box2 targetBounds = item.World == WorldId.Real ? realBounds : mirrorBounds;
            if (item.IsTriggeredBy(targetBounds))
            {
                item.OnTrigger(context, context.EventBus);
                if (context.LevelFinished)
                {
                    return;
                }
            }
        }
    }

    public void RestoreState(bool keyCollected, GameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.ResetLevelFlags();
        Key.RestoreState(keyCollected);
        Door.SetUnlocked(keyCollected);
        context.KeyCollected = keyCollected;
    }

    public void Reset(GameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Key.Reset();
        Door.Reset();
        context.ResetLevelFlags();
    }

    public void Dispose() => Door.Dispose();
}
