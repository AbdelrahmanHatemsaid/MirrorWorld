using MirrorWorld.Core;
using OpenTK.Mathematics;

namespace MirrorWorld.World;

public sealed class ShooterEnemy
{
    public const float BodySize = 26f;
    public const float DetectionRange = 380f;
    public const float PatrolSpeed = 26f;
    public const float FireFlashDuration = 0.22f;
    private const float BarrelOffset = 14f;

    private readonly Vector2 _spawnPosition;
    private readonly float _minX;
    private readonly float _maxX;
    private readonly float _fireInterval;
    private readonly float _projectileSpeed;

    public ShooterEnemy(
        WorldId world,
        Vector2 position,
        float patrolRangePixels,
        float fireInterval,
        float projectileSpeed)
    {
        World = world;
        _spawnPosition = position;
        Position = position;
        _minX = position.X - MathF.Max(0f, patrolRangePixels);
        _maxX = position.X + MathF.Max(0f, patrolRangePixels);
        _fireInterval = MathF.Max(0.4f, fireInterval);
        _projectileSpeed = MathF.Max(60f, projectileSpeed);
        FireCooldown = _fireInterval * 0.6f;
    }

    public WorldId World { get; }
    public Vector2 Position { get; private set; }
    public bool FacingRight { get; private set; } = true;
    public float PatrolDirection { get; private set; } = 1f;
    public float FireCooldown { get; private set; }
    public float FireFlashTimer { get; private set; }
    public bool IsAlive { get; private set; } = true;
    public bool IsFiring => IsAlive && FireFlashTimer > 0f;

    public Box2 Bounds => new(Position.X, Position.Y, Position.X + BodySize, Position.Y + BodySize);

    public static ShooterEnemy FromData(EnemyData data, TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Box2 cell = map.GetTileBounds(data.World, data.Col, data.Row);
        float x = cell.Min.X + (map.TileSize - BodySize) * 0.5f;
        float y = cell.Min.Y + (map.TileSize - BodySize) * 0.5f;
        return new ShooterEnemy(
            data.World,
            new Vector2(x, y),
            data.PatrolRangeTiles * map.TileSize,
            data.FireInterval,
            data.ProjectileSpeed);
    }

    public Projectile? Update(float dt, TileMap map, Box2 playerBounds)
    {
        if (!IsAlive)
        {
            return null;
        }

        UpdatePatrol(dt, map);
        FireFlashTimer = MathF.Max(0f, FireFlashTimer - dt);

        Vector2 toPlayer = playerBounds.Center - Bounds.Center;
        float distance = toPlayer.Length;
        if (distance <= DetectionRange && distance > 0.001f)
        {
            FacingRight = toPlayer.X >= 0f;
        }

        FireCooldown -= dt;
        if (FireCooldown > 0f || distance > DetectionRange || distance <= 0.001f)
        {
            return null;
        }

        FireCooldown = _fireInterval;
        FireFlashTimer = FireFlashDuration;
        Vector2 direction = toPlayer / distance;
        return new Projectile(World, Bounds.Center + direction * BarrelOffset, direction * _projectileSpeed);
    }

    public void Kill()
    {
        IsAlive = false;
        FireFlashTimer = 0f;
    }

    public void Reset()
    {
        IsAlive = true;
        Position = _spawnPosition;
        PatrolDirection = 1f;
        FacingRight = true;
        FireCooldown = _fireInterval * 0.6f;
        FireFlashTimer = 0f;
    }

    public bool Overlaps(Box2 characterBounds)
    {
        if (!IsAlive)
        {
            return false;
        }

        Box2 box = Bounds;
        return box.Min.X < characterBounds.Max.X && box.Max.X > characterBounds.Min.X
            && box.Min.Y < characterBounds.Max.Y && box.Max.Y > characterBounds.Min.Y;
    }

    private void UpdatePatrol(float dt, TileMap map)
    {
        if (_maxX <= _minX)
        {
            return;
        }

        float nextX = Position.X + PatrolDirection * PatrolSpeed * dt;
        if (nextX <= _minX)
        {
            nextX = _minX;
            PatrolDirection = 1f;
        }
        else if (nextX >= _maxX)
        {
            nextX = _maxX;
            PatrolDirection = -1f;
        }

        var probe = new Box2(nextX, Position.Y + 1f, nextX + BodySize, Position.Y + BodySize - 1f);
        bool hitWall = map.GetOverlappingTiles(World, probe).Any(t => !TileMap.IsOneWayPlatform(t.Type));
        if (hitWall)
        {
            PatrolDirection = -PatrolDirection;
            return;
        }

        Position = new Vector2(nextX, Position.Y);
        FacingRight = PatrolDirection >= 0f;
    }
}
