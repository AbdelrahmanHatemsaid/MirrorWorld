namespace MirrorWorld.Audio;

public sealed class SoundBank : IDisposable
{
    private readonly WavData _bgm;
    private readonly WavData _jump;
    private readonly WavData _land;
    private readonly WavData _step;
    private readonly WavData _shoot;
    private readonly WavData _enemyKill;
    private readonly WavData _key;
    private readonly WavData _checkpoint;
    private readonly WavData _doorWin;
    private readonly WavData _death;
    private readonly WavData _respawn;
    private readonly WavData _menuStart;
    private readonly WavData _restart;
    private readonly AudioMixer _mixer = new();
    private readonly WaveOutDevice? _device;
    private bool _disposed;

    public SoundBank(bool openDevice = true)
    {
        _bgm = WavData.LoadFromFile("assets/audio/bgm_mirror.wav");
        _jump = WavData.LoadFromFile("assets/audio/sfx_jump.wav");
        _land = WavData.LoadFromFile("assets/audio/sfx_land.wav");
        _step = WavData.LoadFromFile("assets/audio/sfx_step.wav");
        _shoot = WavData.LoadFromFile("assets/audio/sfx_shoot.wav");
        _enemyKill = WavData.LoadFromFile("assets/audio/sfx_enemy_kill.wav");
        _key = WavData.LoadFromFile("assets/audio/sfx_key.wav");
        _checkpoint = WavData.LoadFromFile("assets/audio/sfx_checkpoint.wav");
        _doorWin = WavData.LoadFromFile("assets/audio/sfx_door_win.wav");
        _death = WavData.LoadFromFile("assets/audio/sfx_death.wav");
        _respawn = WavData.LoadFromFile("assets/audio/sfx_respawn.wav");
        _menuStart = WavData.LoadFromFile("assets/audio/sfx_menu_start.wav");
        _restart = WavData.LoadFromFile("assets/audio/sfx_restart.wav");

        if (openDevice)
        {
            _device = new WaveOutDevice(_mixer);
        }
    }

    public AudioMixer Mixer => _mixer;
    public bool IsMuted => _mixer.Muted;

    public void StartMusic() => _mixer.SetMusic(_bgm, volume: 0.34f);

    public bool ToggleMute()
    {
        _mixer.Muted = !_mixer.Muted;
        return _mixer.Muted;
    }

    public void PlayJump() => _mixer.PlayOneShot(_jump, 0.45f);
    public void PlayLand() => _mixer.PlayOneShot(_land, 0.38f);
    public void PlayFootstep() => _mixer.PlayOneShot(_step, 0.22f);
    public void PlayEnemyShoot() => _mixer.PlayOneShot(_shoot, 0.42f);
    public void PlayEnemyKill() => _mixer.PlayOneShot(_enemyKill, 0.65f);
    public void PlayKeyCollect() => _mixer.PlayOneShot(_key, 0.65f);
    public void PlayCheckpoint() => _mixer.PlayOneShot(_checkpoint, 0.62f);
    public void PlayDoorWin() => _mixer.PlayOneShot(_doorWin, 0.72f);
    public void PlayDeath() => _mixer.PlayOneShot(_death, 0.68f);
    public void PlayRespawn() => _mixer.PlayOneShot(_respawn, 0.58f);
    public void PlayMenuStart() => _mixer.PlayOneShot(_menuStart, 0.55f);
    public void PlayRestart() => _mixer.PlayOneShot(_restart, 0.45f);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _device?.Dispose();
        _disposed = true;
    }
}
