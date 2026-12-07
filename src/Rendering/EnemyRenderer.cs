using MirrorWorld.Core;
using MirrorWorld.World;
using OpenTK.Mathematics;

namespace MirrorWorld.Rendering;

public sealed class EnemyRenderer
{
    public void DrawWorld(SpriteBatch batch, Texture2D enemiesTexture, EnemySystem enemySystem, WorldId world)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(enemiesTexture);
        ArgumentNullException.ThrowIfNull(enemySystem);

        float spriteSize = GameConstants.TileSize;
        foreach (ShooterEnemy enemy in enemySystem.Enemies)
        {
            if (!enemy.IsAlive || enemy.World != world)
            {
                continue;
            }

            int baseCol = world == WorldId.Real ? 0 : 2;
            int col = enemy.IsFiring ? baseCol + 1 : baseCol;
            SpriteRegion region = enemiesTexture.GetGridRegion(col, 0);
            if (!enemy.FacingRight)
            {
                region = new SpriteRegion(region.U1, region.VBottom, region.U0, region.VTop);
            }

            Box2 bounds = enemy.Bounds;
            float drawX = bounds.Center.X - spriteSize * 0.5f;
            float drawY = world == WorldId.Real ? bounds.Min.Y : -bounds.Max.Y;
            batch.Draw(enemiesTexture, new Vector2(drawX, drawY), new Vector2(spriteSize, spriteSize), region, Color4.White);
        }

        int boltCol = world == WorldId.Real ? 0 : 1;
        SpriteRegion boltRegion = enemiesTexture.GetGridRegion(boltCol, 1);
        foreach (Projectile bolt in enemySystem.Projectiles)
        {
            if (!bolt.IsActive || bolt.World != world)
            {
                continue;
            }

            float drawX = bolt.Position.X - spriteSize * 0.5f;
            float drawY = (world == WorldId.Real ? bolt.Position.Y : -bolt.Position.Y) - spriteSize * 0.5f;
            batch.Draw(enemiesTexture, new Vector2(drawX, drawY), new Vector2(spriteSize, spriteSize), boltRegion, Color4.White);
        }
    }
}
