using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading;

namespace GongkaoTimer.Services
{
    /// <summary>
    /// Synthesizes soft, pleasant macOS-inspired audio cues in memory (WAV PCM)
    /// so notifications sound crisp and gentle without external audio files.
    /// </summary>
    public static class SoundService
    {
        private static readonly Dictionary<string, byte[]> Cache = new Dictionary<string, byte[]>();
        private static readonly object SyncLock = new object();

        public static void Play(string name)
        {
            byte[] wav = GetOrCreateWav(name);
            if (wav == null) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (var ms = new MemoryStream(wav))
                    using (var player = new SoundPlayer(ms))
                    {
                        player.PlaySync();
                    }
                }
                catch { }
            });
        }

        private static byte[] GetOrCreateWav(string name)
        {
            lock (SyncLock)
            {
                byte[] existing;
                if (Cache.TryGetValue(name, out existing))
                    return existing;

                byte[] generated = BuildToneForName(name);
                Cache[name] = generated;
                return generated;
            }
        }

        private static byte[] BuildToneForName(string name)
        {
            switch (name)
            {
                case "Tink":
                    // Short crisp start tap
                    return SynthesizeChord(new[] { 1046.5, 2093.0 }, new[] { 0.16, 0.06 }, 0.09, 26.0);
                case "Pop":
                    // Soft split/lap click
                    return SynthesizeChord(new[] { 784.0, 1174.6 }, new[] { 0.14, 0.08 }, 0.08, 30.0);
                case "Ping":
                    // Gentle segment pacing ping
                    return SynthesizeChord(new[] { 880.0, 1318.5 }, new[] { 0.18, 0.08 }, 0.32, 8.5);
                case "Submarine":
                    // 15-minute soft double chime
                    return SynthesizeSequence(new[]
                    {
                        new ToneNote(587.33, 0.20, 0.18, 9.0),
                        new ToneNote(783.99, 0.24, 0.18, 7.5)
                    });
                case "Glass":
                    // 5-minute clear crystalline chime
                    return SynthesizeSequence(new[]
                    {
                        new ToneNote(987.77, 0.16, 0.18, 10.0),
                        new ToneNote(1318.51, 0.28, 0.20, 6.5)
                    });
                case "Hero":
                    // Time's up pleasant 3-note ascending chime
                    return SynthesizeSequence(new[]
                    {
                        new ToneNote(523.25, 0.14, 0.18, 10.0),
                        new ToneNote(659.25, 0.14, 0.18, 10.0),
                        new ToneNote(783.99, 0.36, 0.22, 5.5)
                    });
                default:
                    return SynthesizeChord(new[] { 880.0 }, new[] { 0.15 }, 0.14, 15.0);
            }
        }

        private struct ToneNote
        {
            public double Freq;
            public double Duration;
            public double Amplitude;
            public double Decay;

            public ToneNote(double freq, double duration, double amplitude, double decay)
            {
                Freq = freq;
                Duration = duration;
                Amplitude = amplitude;
                Decay = decay;
            }
        }

        private static byte[] SynthesizeChord(double[] freqs, double[] amps, double durationSec, double decay)
        {
            const int sampleRate = 44100;
            int sampleCount = (int)(sampleRate * durationSec);
            short[] pcm = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double attack = Math.Min(1.0, t / 0.006);
                double env = attack * Math.Exp(-decay * t);
                double sum = 0.0;
                for (int k = 0; k < freqs.Length; k++)
                {
                    sum += Math.Sin(2.0 * Math.PI * freqs[k] * t) * amps[k];
                }
                double val = Math.Max(-1.0, Math.Min(1.0, sum * env));
                pcm[i] = (short)(val * 32767.0);
            }

            return EncodeWav(pcm, sampleRate);
        }

        private static byte[] SynthesizeSequence(ToneNote[] notes)
        {
            const int sampleRate = 44100;
            double totalSec = 0.0;
            for (int n = 0; n < notes.Length; n++) totalSec += notes[n].Duration;
            int sampleCount = (int)(sampleRate * totalSec);
            short[] pcm = new short[sampleCount];

            int offset = 0;
            for (int n = 0; n < notes.Length; n++)
            {
                var note = notes[n];
                int len = (int)(sampleRate * note.Duration);
                for (int i = 0; i < len && (offset + i) < sampleCount; i++)
                {
                    double t = (double)i / sampleRate;
                    double attack = Math.Min(1.0, t / 0.008);
                    double env = attack * Math.Exp(-note.Decay * t);
                    double wave = Math.Sin(2.0 * Math.PI * note.Freq * t)
                                + 0.25 * Math.Sin(4.0 * Math.PI * note.Freq * t);
                    double val = Math.Max(-1.0, Math.Min(1.0, wave * note.Amplitude * env));
                    pcm[offset + i] = (short)(val * 32767.0);
                }
                offset += len;
            }

            return EncodeWav(pcm, sampleRate);
        }

        private static byte[] EncodeWav(short[] pcm, int sampleRate)
        {
            int dataBytes = pcm.Length * 2;
            using (var ms = new MemoryStream(44 + dataBytes))
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < pcm.Length; i++)
                    bw.Write(pcm[i]);
                return ms.ToArray();
            }
        }
    }
}
