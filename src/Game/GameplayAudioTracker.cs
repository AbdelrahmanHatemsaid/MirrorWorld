using MirrorWorld.Audio;
using MirrorWorld.Core;
using MirrorWorld.MirrorLogic;

namespace MirrorWorld.Game;

public sealed class GameplayAudioTracker : IDisposable
{
    private const float StepInterval = 0.24f;
    private readonly SoundBank _audio;
    private readonly GameEventBus _eventBus;
    private float _stepTimer = StepInterval * 0.6f;
    private bool _disposed;

    public GameplayAudioTracker(SoundBank audio, GameEventBus eventBus)
    {
        _audio = audio ?? throw new ArgumentNullException(nameof(audio));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _eventBus.Subscribe<KeyCollectedEvent>(OnKeyCollected);
        _eventBus.Subscribe<LevelOutcomeEvent>(OnLevelOutcome);
    }

    public (bool wasRealGrounded, bool wasMirrorGrounded) CapturePreStep(WorldPair pair, InputCommand input)
    {
        bool realG = pair.Real.IsGrounded;
        bool mirrorG = pair.Mirror.IsGrounded;
        if (input.Jump && (realG || mirrorG))
        {
            _audio.PlayJump();
        }
        return (realG, mirrorG);
    }

    public void UpdatePostStep(float dt, WorldPair pair, InputCommand input, bool wasRealGrounded, bool wasMirrorGrounded)
    {
        if ((!wasRealGrounded && pair.Real.IsGrounded) || (!wasMirrorGrounded && pair.Mirror.IsGrounded))
        {
            _audio.PlayLand();
        }

        bool walking = MathF.Abs(input.MoveX) > 0.1f && (pair.Real.IsGrounded || pair.Mirror.IsGrounded);
        if (!walking)
        {
            _stepTimer = StepInterval * 0.6f;
            return;
        }

        _stepTimer += dt;
        if (_stepTimer >= StepInterval)
        {
            _stepTimer = 0f;
            _audio.PlayFootstep();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _eventBus.Unsubscribe<KeyCollectedEvent>(OnKeyCollected);
        _eventBus.Unsubscribe<LevelOutcomeEvent>(OnLevelOutcome);
        _disposed = true;
    }

    private void OnKeyCollected(KeyCollectedEvent _) => _audio.PlayKeyCollect();

    private void OnLevelOutcome(LevelOutcomeEvent evt)
    {
        if (evt.Won)
        {
            _audio.PlayDoorWin();
        }
        else
        {
            _audio.PlayDeath();
        }
    }
}
