using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class Checkpoint
{
    private const float TriggerInset = 2f;

    public Checkpoint(
        string id,
        int col,
        int realRow,
        int mirrorRow,
        Box2 realCellBounds,
        Box2 mirrorCellBounds)
    {
        Id = string.IsNullOrWhiteSpace(id) ? "checkpoint" : id;
        Col = col;
        RealRow = realRow;
        MirrorRow = mirrorRow;
        RealBounds = Inset(realCellBounds);
        MirrorBounds = Inset(mirrorCellBounds);
    }

    public string Id { get; }
    public int Col { get; }
    public int RealRow { get; }
    public int MirrorRow { get; }
    public Box2 RealBounds { get; }
    public Box2 MirrorBounds { get; }
    public bool IsActivated { get; private set; }

    public static Checkpoint FromData(CheckpointData data, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new Checkpoint(
            data.Id,
            data.Col,
            data.RealRow,
            data.MirrorRow,
            map.GetTileBounds(WorldId.Real, data.Col, data.RealRow),
            map.GetTileBounds(WorldId.Mirror, data.Col, data.MirrorRow));
    }

    public bool IsTriggeredBy(Box2 realCharacterBounds, Box2 mirrorCharacterBounds) =>
        Overlaps(RealBounds, realCharacterBounds) || Overlaps(MirrorBounds, mirrorCharacterBounds);

    public void Activate() => IsActivated = true;

    public void Reset() => IsActivated = false;

    private static Box2 Inset(Box2 box) =>
        new(box.Min.X + TriggerInset, box.Min.Y, box.Max.X - TriggerInset, box.Max.Y);

    private static bool Overlaps(Box2 a, Box2 b) =>
        a.Min.X < b.Max.X && a.Max.X > b.Min.X &&
        a.Min.Y < b.Max.Y && a.Max.Y > b.Min.Y;
}
