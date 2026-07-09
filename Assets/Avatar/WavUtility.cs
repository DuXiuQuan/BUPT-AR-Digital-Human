using System;
using System.IO;
using UnityEngine;

public static class WavUtility
{
    private const int HeaderSize = 44;

    public static byte[] FromAudioClip(AudioClip clip, int sampleLength = -1)
    {
        if (clip == null)
        {
            throw new ArgumentNullException(nameof(clip));
        }

        int channels = clip.channels;
        int frequency = clip.frequency;
        int samples = sampleLength > 0 ? Mathf.Min(sampleLength, clip.samples) : clip.samples;
        float[] audioData = new float[samples * channels];
        clip.GetData(audioData, 0);

        using (MemoryStream stream = new MemoryStream(HeaderSize + audioData.Length * 2))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            WriteHeader(writer, audioData.Length, channels, frequency);
            WritePcm16Data(writer, audioData);
            return stream.ToArray();
        }
    }

    private static void WriteHeader(BinaryWriter writer, int sampleCount, int channels, int frequency)
    {
        int byteRate = frequency * channels * 2;
        int dataSize = sampleCount * 2;

        writer.Write(new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
        writer.Write(36 + dataSize);
        writer.Write(new byte[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
        writer.Write(new byte[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(frequency);
        writer.Write(byteRate);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write(new byte[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
        writer.Write(dataSize);
    }

    private static void WritePcm16Data(BinaryWriter writer, float[] samples)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            float clamped = Mathf.Clamp(samples[i], -1f, 1f);
            writer.Write((short)(clamped * short.MaxValue));
        }
    }
}
