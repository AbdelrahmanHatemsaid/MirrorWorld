using System.Text;
using MirrorWorld.Core;

namespace MirrorWorld.Audio;

public sealed class WavData
{
    public WavData(float[] samples, int sampleRate)
    {
        Samples = samples ?? throw new ArgumentNullException(nameof(samples));
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "Sample rate must be positive.");
        }
        SampleRate = sampleRate;
    }

    public float[] Samples { get; }
    public int SampleRate { get; }

    public static WavData LoadFromFile(string relativePath)
    {
        string resolved = AssetLocator.Resolve(relativePath);
        using FileStream fs = File.OpenRead(resolved);
        using var reader = new BinaryReader(fs, Encoding.ASCII);

        if (new string(reader.ReadChars(4)) != "RIFF")
        {
            throw new InvalidDataException($"'{relativePath}' is not a valid RIFF file.");
        }

        reader.ReadInt32(); // file size
        if (new string(reader.ReadChars(4)) != "WAVE")
        {
            throw new InvalidDataException($"'{relativePath}' is not a WAVE file.");
        }

        short audioFormat = 0;
        short channels = 0;
        int sampleRate = 0;
        short bitsPerSample = 0;
        byte[]? rawPcm = null;

        while (fs.Position + 8 <= fs.Length)
        {
            string chunkId = new(reader.ReadChars(4));
            int chunkSize = reader.ReadInt32();
            if (chunkId == "fmt ")
            {
                audioFormat = reader.ReadInt16();
                channels = reader.ReadInt16();
                sampleRate = reader.ReadInt32();
                reader.ReadInt32(); // byte rate
                reader.ReadInt16(); // block align
                bitsPerSample = reader.ReadInt16();
                int remaining = chunkSize - 16;
                if (remaining > 0)
                {
                    fs.Seek(remaining, SeekOrigin.Current);
                }
            }
            else if (chunkId == "data")
            {
                rawPcm = reader.ReadBytes(chunkSize);
            }
            else
            {
                fs.Seek(chunkSize + (chunkSize & 1), SeekOrigin.Current);
            }
        }

        if (audioFormat != 1 || rawPcm == null || channels <= 0 || bitsPerSample != 16)
        {
            throw new InvalidDataException($"'{relativePath}' must be 16-bit uncompressed PCM WAV.");
        }

        int frameCount = rawPcm.Length / (channels * 2);
        var samples = new float[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            float sum = 0f;
            for (int c = 0; c < channels; c++)
            {
                short pcm = BitConverter.ToInt16(rawPcm, (i * channels + c) * 2);
                sum += pcm / 32768f;
            }
            samples[i] = sum / channels;
        }

        return new WavData(samples, sampleRate);
    }
}
