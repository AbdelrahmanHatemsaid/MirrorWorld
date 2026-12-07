using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class CheckpointRenderer
{
    public void DrawWorld(
        SpriteBatch batch,
        Texture2D checkpointsTexture,
        Texture2D tileset,
        TileMap map,
        CheckpointSystem system,
        WorldId world,
        float elapsedTime)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(checkpointsTexture);
        ArgumentNullException.ThrowIfNull(tileset);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(system);

        foreach (Checkpoint cp in system.Checkpoints)
        {
            int row = world == WorldId.Real ? cp.RealRow : cp.MirrorRow;
            Box2 dest = map.GetLocalTileBounds(world, cp.Col, row);

            if (cp.IsActivated)
            {
                float pulse = 0.28f + 0.14f * MathF.Sin(elapsedTime * 4f);
                var glowRect = new Box2(dest.Min - new Vector2(6f), dest.Max + new Vector2(6f));
                batch.Draw(tileset, glowRect, tileset.GetGridRegion(1, 3), new Color4(0.24f, 0.94f, 0.80f, pulse));
            }

            int spriteCol = cp.IsActivated ? 1 : 0;
            batch.Draw(checkpointsTexture, dest, checkpointsTexture.GetGridRegion(spriteCol, 0), Color4.White);
        }
    }
}
