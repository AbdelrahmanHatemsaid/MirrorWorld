using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class EnemySystem
{
    private readonly List<ShooterEnemy> _enemies;
    private readonly List<Projectile> _projectiles = new();

    public EnemySystem(IEnumerable<ShooterEnemy> enemies)
    {
        _enemies = new List<ShooterEnemy>(enemies ?? throw new ArgumentNullException(nameof(enemies)));
    }

    public IReadOnlyList<ShooterEnemy> Enemies => _enemies;
    public IReadOnlyList<Projectile> Projectiles => _projectiles;
    public int ShotsFiredThisStep { get; private set; }
    public int EnemiesDefeatedThisStep { get; private set; }

    public static EnemySystem FromLevel(LevelData level, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(map);

        var list = new List<ShooterEnemy>(level.Enemies.Length);
        foreach (EnemyData data in level.Enemies)
        {
            list.Add(ShooterEnemy.FromData(data, map));
        }
        return new EnemySystem(list);
    }

    public void Update(float dt, TileMap map, Box2 realPlayerBounds, Box2 mirrorPlayerBounds)
    {
        ShotsFiredThisStep = 0;
        EnemiesDefeatedThisStep = 0;
        float clampedDt = Math.Clamp(dt, 0f, GameConstants.MaxDeltaTime);
        foreach (ShooterEnemy enemy in _enemies)
        {
            if (!enemy.IsAlive)
            {
                continue;
            }

            Box2 target = enemy.World == WorldId.Real ? realPlayerBounds : mirrorPlayerBounds;
            if (enemy.Overlaps(target))
            {
                enemy.Kill();
                EnemiesDefeatedThisStep++;
                continue;
            }

            Projectile? spawned = enemy.Update(clampedDt, map, target);
            if (spawned != null)
            {
                _projectiles.Add(spawned);
                ShotsFiredThisStep++;
            }
        }

        for (int i = _projectiles.Count - 1; i >= 0; i--)
        {
            _projectiles[i].Update(clampedDt, map);
            if (!_projectiles[i].IsActive)
            {
                _projectiles.RemoveAt(i);
            }
        }
    }

    public IEnumerable<IHazard> GetActiveHazards()
    {
        foreach (Projectile projectile in _projectiles)
        {
            if (projectile.IsActive)
            {
                yield return projectile;
            }
        }
    }

    public void Reset()
    {
        ShotsFiredThisStep = 0;
        EnemiesDefeatedThisStep = 0;
        foreach (ShooterEnemy enemy in _enemies)
        {
            enemy.Reset();
        }
        _projectiles.Clear();
    }
}
