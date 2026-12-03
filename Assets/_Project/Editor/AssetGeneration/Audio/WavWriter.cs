using System;
using System.IO;
using System.Text;

namespace PatiPatlatma.Editor.AssetGeneration.Synthesis
{
    /// <summary>Örnek dizisini 16-bit PCM mono RIFF/WAVE dosyasına yazar (Unity bunu doğrudan içe aktarır).</summary>
    public static class WavWriter
    {
        public static byte[] Encode(float[] samples, int sampleRate)
        {
            const short channels = 1;
            const short bitsPerSample = 16;
            int dataSize = samples.Length * 2;

            using var stream = new MemoryStream(44 + dataSize);
            using var w = new BinaryWriter(stream);
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1); // PCM
            w.Write(channels);
            w.Write(sampleRate);
            w.Write(sampleRate * channels * bitsPerSample / 8);
            w.Write((short)(channels * bitsPerSample / 8));
            w.Write(bitsPerSample);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);
            foreach (float s in samples)
                w.Write((short)Math.Round(Math.Clamp(s, -1f, 1f) * short.MaxValue));
            w.Flush();
            return stream.ToArray();
        }

        public static void Write(string path, float[] samples, int sampleRate) => File.WriteAllBytes(path, Encode(samples, sampleRate));
    }
}
