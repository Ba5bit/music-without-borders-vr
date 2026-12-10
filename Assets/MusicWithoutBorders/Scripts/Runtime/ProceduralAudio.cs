using System.Collections.Generic;
using UnityEngine;

namespace MusicWithoutBorders
{
    public enum Voice { Pluck, Bowed, Flute, Drum, Bell, Gong, Wind }

    /// <summary>
    /// Placeholder sounds synthesised at runtime, so every exhibit and the Build a Band stage make sound before
    /// the real recordings and Daniel's stems exist. Drop real AudioClips into the components and these are skipped.
    /// Everything is in D major pentatonic (D E F# A B), the key from the plan.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int Rate = 48000;
        public const float Bpm = 90f;
        public const int Bars = 8;
        public static readonly int[] Pentatonic = { 0, 2, 4, 7, 9 }; // semitones above D

        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        public static float Hz(int semitonesFromD3) => 146.83f * Mathf.Pow(2f, semitonesFromD3 / 12f);

        /// <summary>Degree 0..n of the D pentatonic scale, starting at the given octave offset from D3.</summary>
        public static float ScaleHz(int degree, int octave = 0)
        {
            int o = octave + Mathf.FloorToInt(degree / 5f);
            int d = ((degree % 5) + 5) % 5;
            return Hz(Pentatonic[d] + 12 * o);
        }

        public static AudioClip Note(Voice v, float hz)
        {
            string key = v + "_" + Mathf.RoundToInt(hz * 10);
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            float dur = v switch { Voice.Bell => 7f, Voice.Gong => 4f, Voice.Wind => 6f, Voice.Bowed => 1.6f, Voice.Flute => 1.4f, Voice.Drum => 0.9f, _ => 2.2f };
            var data = new float[(int)(dur * Rate)];
            Render(v, hz, data, 0, data.Length, 1f, (uint)key.GetHashCode());
            c = AudioClip.Create(key, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            Cache[key] = c;
            return c;
        }

        /// <summary>A short pentatonic phrase in the instrument's own voice (stand-in for a 30-60 s performance).</summary>
        public static AudioClip Phrase(Voice v, float baseHz, int seed)
        {
            string key = "phrase_" + v + "_" + Mathf.RoundToInt(baseHz) + "_" + seed;
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(seed);
            float beat = 60f / Bpm;
            int beats = 24;
            var data = new float[(int)((beats * beat + 3f) * Rate)];
            int deg = 2;
            for (int b = 0; b < beats; b++)
            {
                if (v != Voice.Drum && rnd.NextDouble() < 0.2) continue;
                deg = Mathf.Clamp(deg + rnd.Next(-2, 3), 0, 7);
                float hz = v == Voice.Drum ? baseHz * (b % 4 == 0 ? 1f : 1.5f) : baseHz * Mathf.Pow(2f, Pentatonic[deg % 5] / 12f + deg / 5);
                int start = (int)(b * beat * Rate);
                int len = Mathf.Min(data.Length - start, (int)((v == Voice.Bowed || v == Voice.Flute ? beat * 1.1f : 2f) * Rate));
                Render(v, hz, data, start, len, v == Voice.Drum && b % 4 != 0 ? 0.5f : 0.8f, (uint)(seed * 31 + b));
            }
            Normalize(data, 0.8f);
            c = AudioClip.Create(key, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            Cache[key] = c;
            return c;
        }

        /// <summary>The three Build a Band stems: 8 bars, 4/4, 90 BPM, identical length so they loop in sync.</summary>
        public static AudioClip Stem(string part)
        {
            string key = "stem_" + part;
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            float beat = 60f / Bpm;
            int total = Mathf.RoundToInt(Bars * 4 * beat * Rate);
            var data = new float[total];
            var mix = new float[total + Rate * 3];
            switch (part)
            {
                case "rhythm": // eunggo / janggu-style pattern (Korea)
                    for (int bar = 0; bar < Bars; bar++)
                    {
                        float[] hits = { 0f, 1.5f, 2f, 3f, 3.5f };
                        foreach (var h in hits)
                        {
                            int s = (int)((bar * 4 + h) * beat * Rate);
                            bool strong = h == 0f || h == 2f;
                            Render(Voice.Drum, strong ? 98f : 147f, mix, s, (int)(0.8f * Rate), strong ? 1f : 0.55f, (uint)(bar * 10 + h * 7));
                        }
                    }
                    break;
                case "harmony": // dombra: strummed D-A drone, chord change every 2 bars (Kazakhstan)
                    int[][] chords = { new[] { 0, 7, 12 }, new[] { 0, 7, 12 }, new[] { -3, 4, 9 }, new[] { 0, 7, 12 } };
                    for (int bar = 0; bar < Bars; bar++)
                    {
                        var ch = chords[(bar / 2) % 4];
                        float[] strums = { 0f, 1f, 1.5f, 2f, 3f, 3.5f };
                        foreach (var t in strums)
                        {
                            int s = (int)((bar * 4 + t) * beat * Rate);
                            for (int n = 0; n < ch.Length; n++)
                                Render(Voice.Pluck, Hz(ch[n] - 12), mix, s + n * 240, (int)(1.2f * Rate), t % 1f == 0f ? 0.45f : 0.3f, (uint)(bar * 50 + n + t * 3));
                        }
                    }
                    break;
                default: // melody: dan bau-like sliding pentatonic tune (Vietnam)
                    int[] tune = { 2, 3, 4, 3, 2, 1, 0, -1, 2, 4, 5, 4, 3, 2, 1, 2 };
                    for (int i = 0; i < tune.Length; i++)
                    {
                        int s = (int)(i * 2 * beat * Rate);
                        Render(Voice.Bowed, ScaleHz(tune[i] + 5, 0), mix, s, (int)(2 * beat * Rate), 0.6f, (uint)i);
                    }
                    break;
            }
            // fold the tail back into the start so the loop point is seamless
            for (int i = 0; i < mix.Length; i++) data[i % total] += mix[i];
            Normalize(data, 0.7f);
            c = AudioClip.Create(key, total, 1, Rate, false);
            c.SetData(data, 0);
            Cache[key] = c;
            return c;
        }

        static void Normalize(float[] d, float peak)
        {
            float m = 0.0001f;
            for (int i = 0; i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
            float g = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }

        static float Rand(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / (float)0x7FFFFF - 1f;
        }

        /// <summary>Adds one note of the given voice into buf[start..start+len].</summary>
        public static void Render(Voice v, float hz, float[] buf, int start, int len, float amp, uint seed)
        {
            uint s = seed | 1u;
            len = Mathf.Min(len, buf.Length - start);
            if (len <= 0) return;
            switch (v)
            {
                case Voice.Pluck:
                {
                    // Karplus-Strong string
                    int p = Mathf.Max(2, Mathf.RoundToInt(Rate / hz));
                    var ring = new float[p];
                    for (int i = 0; i < p; i++) ring[i] = Rand(ref s);
                    int idx = 0;
                    for (int i = 0; i < len; i++)
                    {
                        int nx = (idx + 1) % p;
                        float y = 0.5f * (ring[idx] + ring[nx]) * 0.996f;
                        float o = ring[idx];
                        ring[idx] = y;
                        idx = nx;
                        float fade = i > len - 2000 ? (len - i) / 2000f : 1f;
                        buf[start + i] += o * amp * 0.6f * fade;
                    }
                    break;
                }
                case Voice.Bowed:
                {
                    float ph = 0, lp = 0;
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)Rate;
                        float vib = 1f + 0.006f * Mathf.Sin(2 * Mathf.PI * 5.5f * t) * Mathf.Clamp01(t * 2);
                        ph += hz * vib / Rate; ph -= Mathf.Floor(ph);
                        float saw = 2f * ph - 1f;
                        lp += 0.12f * (saw - lp);
                        float env = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((len - i) / (0.15f * Rate));
                        buf[start + i] += (lp + 0.01f * Rand(ref s)) * env * amp * 0.5f;
                    }
                    break;
                }
                case Voice.Flute:
                {
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)Rate;
                        float env = Mathf.Clamp01(t * 8f) * Mathf.Clamp01((len - i) / (0.2f * Rate));
                        float w = Mathf.Sin(2 * Mathf.PI * hz * t) + 0.15f * Mathf.Sin(4 * Mathf.PI * hz * t) + 0.05f * Rand(ref s);
                        // sybyzgy-style throat drone two octaves below
                        w += 0.25f * Mathf.Sin(2 * Mathf.PI * hz * 0.25f * t);
                        buf[start + i] += w * env * amp * 0.35f;
                    }
                    break;
                }
                case Voice.Drum:
                {
                    float ph = 0;
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)Rate;
                        float f = hz * (1f + 1.5f * Mathf.Exp(-t * 30f));
                        ph += f / Rate;
                        float body = Mathf.Sin(2 * Mathf.PI * ph) * Mathf.Exp(-t * 7f);
                        float slap = Rand(ref s) * Mathf.Exp(-t * 60f) * 0.5f;
                        buf[start + i] += (body + slap) * amp * 0.9f;
                    }
                    break;
                }
                case Voice.Bell:
                case Voice.Gong:
                {
                    float[] partials = v == Voice.Bell ? new[] { 0.5f, 1f, 1.19f, 1.56f, 2f, 2.51f, 3.01f } : new[] { 1f, 1.47f, 2.09f, 2.56f, 3.2f };
                    float decay = v == Voice.Bell ? 0.55f : 1.4f;
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)Rate;
                        float w = 0;
                        for (int k = 0; k < partials.Length; k++)
                            w += Mathf.Sin(2 * Mathf.PI * hz * partials[k] * t + k) * Mathf.Exp(-t * decay * (1 + k * 0.6f)) / (1 + k * 0.5f);
                        // the Divine Bell's famous slow "beating"
                        if (v == Voice.Bell) w *= 1f - 0.25f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 0.4f * t));
                        float att = Mathf.Clamp01(t * 200f);
                        buf[start + i] += w * att * amp * 0.4f;
                    }
                    break;
                }
                case Voice.Wind:
                {
                    float lp = 0, lp2 = 0;
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)Rate;
                        float env = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((len - i) / (1.5f * Rate));
                        float n = Rand(ref s);
                        lp += 0.02f * (n - lp);
                        lp2 += 0.02f * (lp - lp2);
                        // Korkyt Ata pipes: low kobyz-like drone excited by "wind"
                        float drone = Mathf.Sin(2 * Mathf.PI * hz * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * hz * 2.01f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * hz * 3.02f * t) * 0.15f;
                        float gust = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 0.3f * t);
                        buf[start + i] += (drone * gust + lp2 * 4f) * env * amp * 0.35f;
                    }
                    break;
                }
            }
        }
    }
}
