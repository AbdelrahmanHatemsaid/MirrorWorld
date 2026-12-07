using MirrorWorld.Audio;

namespace MirrorWorld.Tests;

public class AudioTests
{
    [Theory]
    [InlineData("assets/audio/bgm_mirror.wav")]
    [InlineData("assets/audio/sfx_jump.wav")]
    [InlineData("assets/audio/sfx_land.wav")]
    [InlineData("assets/audio/sfx_step.wav")]
    [InlineData("assets/audio/sfx_shoot.wav")]
    [InlineData("assets/audio/sfx_enemy_kill.wav")]
    [InlineData("assets/audio/sfx_key.wav")]
    [InlineData("assets/audio/sfx_checkpoint.wav")]
    [InlineData("assets/audio/sfx_door_win.wav")]
    [InlineData("assets/audio/sfx_death.wav")]
    [InlineData("assets/audio/sfx_respawn.wav")]
    [InlineData("assets/audio/sfx_menu_start.wav")]
    [InlineData("assets/audio/sfx_restart.wav")]
    public void WavData_LoadFromFile_LoadsGeneratedPcmAudio(string path)
    {
        WavData wav = WavData.LoadFromFile(path);

        Assert.Equal(44100, wav.SampleRate);
        Assert.NotEmpty(wav.Samples);
    }

    [Fact]
    public void AudioMixer_MixInto_LoopsMusicMixesOneShotsAndRespectsMute()
    {
        var mixer = new AudioMixer();
        var music = new WavData(new[] { 0.4f, -0.4f }, 44100);
        var sfx = new WavData(new[] { 0.2f, 0.2f, 0.2f }, 44100);

        mixer.SetMusic(music, volume: 0.5f);
        mixer.PlayOneShot(sfx, volume: 0.5f);
        Assert.Equal(1, mixer.ActiveVoiceCount);

        var buffer = new short[4];
        mixer.MixInto(buffer);
        Assert.Contains(buffer, s => s != 0);
        Assert.Equal(0, mixer.ActiveVoiceCount);

        mixer.Muted = true;
        mixer.PlayOneShot(sfx, volume: 1f);
        mixer.MixInto(buffer);
        Assert.All(buffer, s => Assert.Equal(0, s));
    }

    [Fact]
    public void SoundBank_Headless_LoadsAndTriggersAllSoundsWithoutCrash()
    {
        using var bank = new SoundBank(openDevice: false);

        bank.StartMusic();
        bank.PlayMenuStart();
        bank.PlayJump();
        bank.PlayLand();
        bank.PlayFootstep();
        bank.PlayEnemyShoot();
        bank.PlayEnemyKill();
        bank.PlayKeyCollect();
        bank.PlayCheckpoint();
        bank.PlayDoorWin();
        bank.PlayDeath();
        bank.PlayRespawn();
        bank.PlayRestart();

        Assert.Equal(12, bank.Mixer.ActiveVoiceCount);
        Assert.True(bank.ToggleMute());
        Assert.False(bank.ToggleMute());
    }
}
