using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class Key : IInteractable
{
    private const float TriggerInset = 4f;

    public Key(string id, WorldId world, Box2 cellBounds)
    {
        Id = string.IsNullOrWhiteSpace(id) ? "key" : id;
        World = world;
        Bounds = new Box2(
            cellBounds.Min.X + TriggerInset,
            cellBounds.Min.Y + TriggerInset,
            cellBounds.Max.X - TriggerInset,
            cellBounds.Max.Y - TriggerInset);
    }

    public string Id { get; }
    public WorldId World { get; }
    public Box2 Bounds { get; }
    public bool IsCollected { get; private set; }

    public static Key FromData(InteractableData data, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Box2 cell = map.GetTileBounds(data.World, data.Col, data.Row);
        return new Key(data.Id, data.World, cell);
    }

    public bool IsTriggeredBy(Box2 characterBounds) =>
        !IsCollected && Overlaps(Bounds, characterBounds);

    public void OnTrigger(GameContext context, GameEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(eventBus);

        if (IsCollected)
        {
            return;
        }

        IsCollected = true;
        context.KeyCollected = true;
        eventBus.Publish(new KeyCollectedEvent(Id, World));
    }

    public void RestoreState(bool collected) => IsCollected = collected;

    public void Reset() => IsCollected = false;

    private static bool Overlaps(Box2 a, Box2 b) =>
        a.Min.X < b.Max.X && a.Max.X > b.Min.X &&
        a.Min.Y < b.Max.Y && a.Max.Y > b.Min.Y;
}
