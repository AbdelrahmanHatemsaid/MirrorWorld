using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class Door : IInteractable, IDisposable
{
    private const float TriggerInset = 4f;
    private GameEventBus? _subscribedBus;

    public Door(string id, WorldId world, Box2 cellBounds)
    {
        Id = string.IsNullOrWhiteSpace(id) ? "door" : id;
        World = world;
        Bounds = new Box2(
            cellBounds.Min.X + TriggerInset,
            cellBounds.Min.Y,
            cellBounds.Max.X - TriggerInset,
            cellBounds.Max.Y - TriggerInset);
    }

    public string Id { get; }
    public WorldId World { get; }
    public Box2 Bounds { get; }
    public bool IsUnlocked { get; private set; }

    public static Door FromData(InteractableData data, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Box2 cell = map.GetTileBounds(data.World, data.Col, data.Row);
        return new Door(data.Id, data.World, cell);
    }

    public void SubscribeToKeyEvents(GameEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        Dispose();
        _subscribedBus = eventBus;
        _subscribedBus.Subscribe<KeyCollectedEvent>(OnKeyCollected);
    }

    public bool IsTriggeredBy(Box2 characterBounds) =>
        IsUnlocked && Overlaps(Bounds, characterBounds);

    public void OnTrigger(GameContext context, GameEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(eventBus);

        if ((!IsUnlocked && !context.KeyCollected) || context.LevelFinished)
        {
            return;
        }

        context.LevelFinished = true;
        context.LevelWon = true;
        eventBus.Publish(new LevelOutcomeEvent(
            Won: true,
            Reason: "Portal reached!"));
    }

    public void SetUnlocked(bool unlocked) => IsUnlocked = unlocked;

    public void Reset() => IsUnlocked = false;

    public void Dispose()
    {
        _subscribedBus?.Unsubscribe<KeyCollectedEvent>(OnKeyCollected);
        _subscribedBus = null;
    }

    private void OnKeyCollected(KeyCollectedEvent _) => IsUnlocked = true;

    private static bool Overlaps(Box2 a, Box2 b) =>
        a.Min.X < b.Max.X && a.Max.X > b.Min.X &&
        a.Min.Y < b.Max.Y && a.Max.Y > b.Min.Y;
}
