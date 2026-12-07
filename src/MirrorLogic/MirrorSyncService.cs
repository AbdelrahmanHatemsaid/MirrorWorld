using MirrorWorld.Core;
using MirrorWorld.Player;

namespace MirrorWorld.MirrorLogic;

public sealed class MirrorSyncService
{
    private readonly PhysicsSystem _physics;

    public MirrorSyncService(PhysicsSystem? physics = null)
    {
        _physics = physics ?? new PhysicsSystem();
    }

    public void Step(WorldPair pair, InputCommand command, float dt)
    {
        ArgumentNullException.ThrowIfNull(pair);

        if (command.Restart)
        {
            pair.ResetToSpawns();
            return;
        }

        float prevRealX = pair.Real.Position.X;
        float prevMirrorX = pair.Mirror.Position.X;

        _physics.Step(pair.Real, command, pair.Map, dt);
        _physics.Step(pair.Mirror, command, pair.Map, dt);

        SyncHorizontalStep(pair, prevRealX, prevMirrorX);
    }

    private static void SyncHorizontalStep(WorldPair pair, float prevRealX, float prevMirrorX)
    {
        float dxReal = pair.Real.Position.X - prevRealX;
        float dxMirror = pair.Mirror.Position.X - prevMirrorX;
        if (MathF.Abs(dxReal - dxMirror) < 0.001f)
        {
            return;
        }

        float sharedDx = MathF.Abs(dxReal) <= MathF.Abs(dxMirror) ? dxReal : dxMirror;
        pair.Real.Position = new OpenTK.Mathematics.Vector2(prevRealX + sharedDx, pair.Real.Position.Y);
        pair.Mirror.Position = new OpenTK.Mathematics.Vector2(prevMirrorX + sharedDx, pair.Mirror.Position.Y);
    }
}
