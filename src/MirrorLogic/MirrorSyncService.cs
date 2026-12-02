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

        _physics.Step(pair.Real, command, pair.Map, dt);
        _physics.Step(pair.Mirror, command, pair.Map, dt);
    }
}
