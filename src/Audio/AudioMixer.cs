namespace MirrorWorld.Audio;

public sealed class AudioMixer
{
    private const int MaxVoices = 24;
    private readonly object _sync = new();
    private readonly List<Voice> _voices = new();
    private WavData? _music;
    private float _musicVolume = 0.35f;
    private int _musicCursor;

    public bool Muted { get; set; }
    public float MasterVolume { get; set; } = 0.85f;
    public int ActiveVoiceCount
    {
        get { lock (_sync) { return _voices.Count; } }
    }

    public void SetMusic(WavData? music, float volume = 0.35f)
    {
        lock (_sync)
        {
            _music = music;
            _musicVolume = Math.Clamp(volume, 0f, 1f);
            _musicCursor = 0;
        }
    }

    public void PlayOneShot(WavData sound, float volume = 0.7f)
    {
        ArgumentNullException.ThrowIfNull(sound);
        if (sound.Samples.Length == 0 || volume <= 0f)
        {
            return;
        }

        lock (_sync)
        {
            if (_voices.Count >= MaxVoices)
            {
                _voices.RemoveAt(0);
            }
            _voices.Add(new Voice(sound.Samples, Math.Clamp(volume, 0f, 1.5f)));
        }
    }

    public void StopOneShots()
    {
        lock (_sync)
        {
            _voices.Clear();
        }
    }

    public void MixInto(short[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (Muted)
        {
            Array.Clear(buffer);
            return;
        }

        lock (_sync)
        {
            float master = Math.Clamp(MasterVolume, 0f, 1.5f);
            float[]? musicSamples = _music?.Samples;
            int musicLen = musicSamples?.Length ?? 0;

            for (int i = 0; i < buffer.Length; i++)
            {
                float sample = 0f;
                if (musicSamples != null && musicLen > 0)
                {
                    sample += musicSamples[_musicCursor] * _musicVolume;
                    _musicCursor++;
                    if (_musicCursor >= musicLen)
                    {
                        _musicCursor = 0;
                    }
                }

                for (int v = _voices.Count - 1; v >= 0; v--)
                {
                    Voice voice = _voices[v];
                    sample += voice.Samples[voice.Position] * voice.Volume;
                    voice.Position++;
                    if (voice.Position >= voice.Samples.Length)
                    {
                        _voices.RemoveAt(v);
                    }
                }

                float scaled = MathF.Tanh(sample * master);
                buffer[i] = (short)Math.Clamp(scaled * 32767f, short.MinValue, short.MaxValue);
            }
        }
    }

    private sealed class Voice
    {
        public Voice(float[] samples, float volume)
        {
            Samples = samples;
            Volume = volume;
        }

        public float[] Samples { get; }
        public float Volume { get; }
        public int Position { get; set; }
    }
}
