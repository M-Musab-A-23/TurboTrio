using System;
using UnityEngine;

namespace DriveGame
{
    /// <summary>
    /// All sounds are synthesised once at start-up (no audio files): engine loop, tyre skid, crash, coin, UI clicks
    /// and short jingles. Clips are 22 kHz mono, so the whole sound set uses well under 1 MB of memory.
    /// </summary>
    public static class DGAudio
    {
        public static AudioClip Engine, Skid, Crash, Bump, Coin, Click, Win, Lose, Horn, Checkpoint, Fuel, Beep, Go, Whoosh, Star, Buy, Error, Shift, Ambient;
        static AudioClip music;
        public static AudioClip Music { get { if (music == null) music = MakeMusic(); return music; } }

        const int Rate = 22050;
        static bool built;
        static AudioSource[] pool;
        static int next;
        static GameObject host;

        public static void Init(GameObject owner)
        {
            if (!built)
            {
                Build();
                built = true;
            }
            if (pool == null || host == null)
            {
                host = owner;
                pool = new AudioSource[8];
                for (int i = 0; i < pool.Length; i++)
                {
                    var s = owner.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    s.ignoreListenerPause = false;
                    pool[i] = s;
                }
            }
        }

        public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || pool == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            s.Play();
        }

        /// <summary>UI sounds keep playing while the game is paused.</summary>
        public static void PlayUI(AudioClip clip, float volume = 0.8f, float pitch = 1f)
        {
            if (clip == null || pool == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.ignoreListenerPause = true;
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            s.Play();
        }

        public static void ApplyMute() { AudioListener.volume = Save.D.sound ? Save.D.volume : 0f; }

        // ------------------------------------------------------------------ synthesis
        static AudioClip Make(string name, float seconds, Func<int, float, float> f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i, i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static uint seed = 0x9E3779B9u;
        static float Noise()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed & 0xFFFFFF) / 8388607.5f - 1f;
        }

        static float Sin(float hz, float t) { return Mathf.Sin(2f * Mathf.PI * hz * t); }
        static float Tri(float hz, float t) { float p = hz * t; p -= Mathf.Floor(p); return 4f * Mathf.Abs(p - 0.5f) - 1f; }
        static float Sq(float hz, float t, float duty = 0.5f) { float p = hz * t; p -= Mathf.Floor(p); return p < duty ? 0.7f : -0.7f; }
        static float Env(float t, float attack, float decay) { return (attack > 0f ? Mathf.Clamp01(t / attack) : 1f) * Mathf.Exp(-t / decay); }

        static AudioClip Notes(string name, float[] freqs, float noteLen, float wave, float vol)
        {
            float total = freqs.Length * noteLen + 0.25f;
            return Make(name, total, (i, t) =>
            {
                int k = Mathf.Min(freqs.Length - 1, (int)(t / noteLen));
                float lt = t - k * noteLen;
                float f = freqs[k];
                float s = wave < 0.5f ? Tri(f, t) : Sq(f, t, 0.35f) * 0.6f + Tri(f, t) * 0.4f;
                float env = Env(lt, 0.005f, k == freqs.Length - 1 ? 0.22f : 0.09f);
                return s * env * vol;
            });
        }

        static void Build()
        {
            // engine: a 0.4 s loop of firing pulses; every component has a whole number of cycles so it loops seamlessly
            float[] loopNoise = new float[(int)(0.4f * Rate) + 1];
            for (int i = 0; i < loopNoise.Length; i++) loopNoise[i] = Noise();
            float lp = 0f;
            Engine = Make("engine", 0.4f, (i, t) =>
            {
                float s = 0.5f * Sin(50f, t) + 0.75f * Sin(100f, t + 0.0013f) + 0.34f * Sin(150f, t + 0.002f)
                        + 0.3f * Sin(200f, t + 0.004f) + 0.16f * Sin(250f, t + 0.0007f) + 0.14f * Sin(300f, t + 0.001f)
                        + 0.09f * Sin(400f, t) + 0.05f * Sin(600f, t);
                float pulse = Mathf.Pow(0.5f + 0.5f * Sin(100f, t), 3f);
                float burble = 1f + 0.16f * Sin(25f, t) + 0.1f * Sin(37.5f, t);   // uneven cylinders
                s *= (0.55f + 0.7f * pulse) * burble;
                lp += (loopNoise[i % loopNoise.Length] - lp) * 0.22f;
                s += lp * (0.18f + 0.3f * pulse);
                return (float)System.Math.Tanh(s * 1.15f) * 0.36f;
            });

            float g1 = 0f;
            Shift = Make("shift", 0.22f, (i, t) =>
            {
                g1 += (Noise() - g1) * 0.55f;
                float clunk = Sin(150f, t) * Env(t, 0.001f, 0.035f) + g1 * Env(t, 0.001f, 0.012f);
                float latch = t > 0.07f ? (Sin(620f, t) * 0.4f + g1 * 0.5f) * Env(t - 0.07f, 0.001f, 0.015f) : 0f;
                return (clunk + latch) * 0.7f;
            });

            float a1 = 0f, a2 = 0f;
            Ambient = Make("ambient", 4f, (i, t) =>
            {
                a1 += (Noise() - a1) * 0.04f;
                a2 += (a1 - a2) * 0.04f;
                float swell = 0.7f + 0.3f * Sin(0.25f, t);
                float edge = Mathf.Clamp01(Mathf.Min(t, 4f - t) / 0.25f);
                return a2 * 3.2f * swell * (0.6f + 0.4f * edge);
            });

            float b1 = 0f, b2 = 0f;
            Skid = Make("skid", 0.6f, (i, t) =>
            {
                float n = Noise();
                b1 += (n - b1) * 0.35f;          // low-pass
                b2 += (b1 - b2) * 0.08f;         // second pole for the high-pass
                float band = b1 - b2;
                float wob = 0.75f + 0.25f * Sin(23.333f, t);
                float fade = Mathf.Min(1f, Mathf.Min(t, 0.6f - t) / 0.03f);
                return band * 1.6f * wob * fade;
            });

            float c1 = 0f;
            Crash = Make("crash", 0.9f, (i, t) =>
            {
                c1 += (Noise() - c1) * 0.5f;
                float noise = c1 * Env(t, 0.002f, 0.18f);
                float thump = Sin(55f + 40f * Mathf.Exp(-t * 20f), t) * Env(t, 0.001f, 0.12f) * 0.9f;
                float clang = (Sin(830f, t) * 0.5f + Sin(1270f, t) * 0.35f + Sin(1930f, t) * 0.2f) * Env(t, 0.001f, 0.25f) * 0.35f;
                return (noise * 0.9f + thump + clang) * 0.8f;
            });

            float d1 = 0f;
            Bump = Make("bump", 0.3f, (i, t) =>
            {
                d1 += (Noise() - d1) * 0.3f;
                return (d1 * Env(t, 0.001f, 0.05f) * 0.8f + Sin(90f, t) * Env(t, 0.001f, 0.08f)) * 0.8f;
            });

            Coin = Make("coin", 0.32f, (i, t) =>
            {
                float f = t < 0.07f ? 988f : 1319f;
                float lt = t < 0.07f ? t : t - 0.07f;
                return (Sq(f, t, 0.5f) * 0.5f + Sin(f, t) * 0.5f) * Env(lt, 0.002f, t < 0.07f ? 0.2f : 0.11f) * 0.45f;
            });

            Click = Make("click", 0.06f, (i, t) => Sin(1400f, t) * Env(t, 0.001f, 0.012f) * 0.6f);
            Beep = Make("beep", 0.18f, (i, t) => Sq(660f, t) * Env(t, 0.003f, 0.09f) * 0.45f);
            Go = Make("go", 0.45f, (i, t) => (Sq(990f, t) * 0.5f + Sin(1980f, t) * 0.2f) * Env(t, 0.003f, 0.22f) * 0.5f);
            Win = Notes("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.11f, 0f, 0.55f);
            Lose = Notes("lose", new[] { 392f, 329.6f, 261.6f, 196f }, 0.17f, 1f, 0.4f);
            Star = Make("star", 0.35f, (i, t) => (Sin(1568f, t) + Sin(2093f, t) * 0.6f + Sin(3136f, t) * 0.25f) * Env(t, 0.002f, 0.12f) * 0.3f);
            Buy = Notes("buy", new[] { 659.25f, 987.8f, 1318.5f }, 0.07f, 0f, 0.5f);
            Error = Make("error", 0.25f, (i, t) => Sq(140f, t) * Env(t, 0.002f, 0.12f) * 0.45f);
            Checkpoint = Make("checkpoint", 0.8f, (i, t) =>
            {
                float a = (Sin(880f, t) + Sin(1320f, t) * 0.7f) * Env(t, 0.002f, 0.35f);
                float b = t > 0.12f ? (Sin(1174.7f, t) + Sin(1760f, t) * 0.6f) * Env(t - 0.12f, 0.002f, 0.4f) : 0f;
                return (a + b) * 0.28f;
            });
            Fuel = Make("fuel", 0.4f, (i, t) =>
            {
                float f = 300f + 1500f * t;
                return (Sin(f, t) * 0.6f + Sq(f * 0.5f, t) * 0.25f) * Env(t, 0.005f, 0.2f) * (0.6f + 0.4f * Sin(28f, t)) * 0.5f;
            });
            Horn = Make("horn", 0.55f, (i, t) =>
            {
                float s = Sq(392f, t, 0.5f) * 0.5f + Sq(494f, t, 0.5f) * 0.5f;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.55f - t) / 0.06f);
                return s * env * 0.32f;
            });
            float w1 = 0f, w2 = 0f;
            Whoosh = Make("whoosh", 0.5f, (i, t) =>
            {
                float k = 0.04f + 0.3f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f));
                w1 += (Noise() - w1) * k;
                w2 += (w1 - w2) * 0.05f;
                return (w1 - w2) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)) * 1.4f;
            });
        }

        /// <summary>An eight-bar driving loop (pads, bass, arpeggio and drums) synthesised on first use.</summary>
        static AudioClip MakeMusic()
        {
            const float bpm = 104f;
            float beat = 60f / bpm, bar = beat * 4f;
            // Am  F  C  G  |  Am  F  G  Em
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f }, new[] { 196f, 261.63f, 329.63f }, new[] { 196f, 246.94f, 293.66f },
                new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f }, new[] { 196f, 246.94f, 293.66f }, new[] { 164.81f, 196f, 246.94f }
            };
            float[] roots = { 55f, 43.65f, 65.41f, 49f, 55f, 43.65f, 49f, 41.2f };
            int[] arp = { 0, 1, 2, 1, 0, 2, 1, 2 };
            float hatLast = 0f;
            return Make("music", bar * 8f, (i, t) =>
            {
                int b = Mathf.Min(7, (int)(t / bar));
                float bt = t - b * bar;
                var c = chords[b];
                float padEnv = Mathf.Clamp01(bt / 0.25f) * Mathf.Clamp01((bar - bt) / 0.2f);
                float pad = (Tri(c[0], t) + Tri(c[1], t) + Tri(c[2], t)) * 0.07f * padEnv;
                float eighth = beat * 0.5f;
                int e = (int)(bt / eighth);
                float et = bt - e * eighth;
                float bass = (Sin(roots[b] * 2f, t) + Sq(roots[b], t) * 0.25f) * Env(et, 0.004f, 0.16f) * 0.3f;
                float note = c[arp[e % 8]] * (b >= 4 ? 4f : 2f);
                float lead = (Sin(note, t) + Sin(note * 2f, t) * 0.2f) * Env(et, 0.003f, 0.11f) * 0.12f;
                float qt = bt - (int)(bt / beat) * beat;
                int q = (int)(bt / beat);
                float kick = q % 2 == 0 ? Sin(48f + 70f * Mathf.Exp(-qt * 30f), qt) * Env(qt, 0.001f, 0.09f) * 0.5f : 0f;
                float snare = q % 2 == 1 ? Noise() * Env(qt, 0.001f, 0.06f) * 0.16f : 0f;
                float n = Noise();
                float hat = (n - hatLast) * Env(et, 0.001f, 0.018f) * 0.05f;
                hatLast = n;
                return (pad + bass + lead + kick + snare + hat) * 0.9f;
            });
        }
    }
}
