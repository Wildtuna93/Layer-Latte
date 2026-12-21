using System;
using UnityEngine;

namespace LayerLatte
{
    public static class Synth
    {
        const int Rate = 44100;

        public static AudioClip Click;
        public static AudioClip Pick;
        public static AudioClip Put;
        public static AudioClip Pour;
        public static AudioClip PourFoam;
        public static AudioClip PourThick;
        public static AudioClip Plop;
        public static AudioClip[] Ticks;
        public static AudioClip Serve;
        public static AudioClip Nope;
        public static AudioClip Win;
        public static AudioClip Lose;
        public static AudioClip[] Stars;
        public static AudioClip Drop;
        public static AudioClip Rewind;
        public static AudioClip Hint;
        public static AudioClip Pop;
        public static AudioClip Reveal;
        public static AudioClip Whoosh;
        public static AudioClip Bloop;
        public static AudioClip Coin;
        public static AudioClip LevelUp;
        public static AudioClip CardFlip;
        public static AudioClip Denied;

        public static void Build()
        {
            if (Click != null) return;
            Click = Make(0.04f, "click", (d, n, r) => Sine(d, n, r, 880f, 18f));
            Pick = Make(0.06f, "pick", (d, n, r) => Glass(d, n, r, 1f, 1f));
            Put = Make(0.06f, "put", (d, n, r) => Glass(d, n, r, 0.45f, 0.75f));
            Pour = Make(0.22f, "pour", (d, n, r) => PourNoise(d, n, r, 600f, 1800f, 1f));
            PourFoam = Make(0.22f, "pourFoam", (d, n, r) => PourNoise(d, n, r, 2000f, 5000f, 1f));
            PourThick = Make(0.28f, "pourThick", (d, n, r) => PourNoise(d, n, r, 300f, 900f, 0.65f));
            Plop = Make(0.07f, "plop", (d, n, r) => Sweep(d, n, r, 600f, 200f, 1f, false));
            Ticks = new AudioClip[5];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            for (int i = 0; i < notes.Length; i++)
            {
                float freq = notes[i];
                Ticks[i] = Make(0.09f, "tick" + i, (d, n, r) => Triangle(d, n, r, freq));
            }
            Serve = Make(0.6f, "serve", BellServe);
            Nope = Make(0.16f, "nope", NopeFill);
            Win = Make(1f, "win", WinFill);
            Lose = Make(0.6f, "lose", LoseFill);
            Stars = new AudioClip[3];
            float star = 1174.66f;
            for (int i = 0; i < 3; i++)
            {
                float freq = star * Mathf.Pow(4f / 3f, i);
                Stars[i] = Make(0.35f, "star" + i, (d, n, r) => Bell(d, n, r, freq, 0.7f));
            }
            Drop = Make(0.22f, "drop", (d, n, r) => Sweep(d, n, r, 800f, 300f, 0.8f, false));
            Rewind = Make(0.22f, "rewind", (d, n, r) => Sweep(d, n, r, 300f, 900f, 0.7f, false));
            Hint = Make(0.18f, "hint", HintFill);
            Pop = Make(0.08f, "pop", PopFill);
            Reveal = Make(0.28f, "reveal", RevealFill);
            Whoosh = Make(0.25f, "whoosh", WhooshFill);
            Bloop = Make(0.12f, "bloop", (d, n, r) => Sweep(d, n, r, 280f, 520f, 0.8f, false));
            Coin = Make(0.11f, "coin", (d, n, r) => Sweep(d, n, r, 1750f, 2300f, 0.4f, false));
            LevelUp = Make(0.36f, "friendship", (d, n, r) =>
            {
                float[] notes = { 523f, 659f, 784f };
                for (int i = 0; i < n; i++)
                {
                    float time = (float)i / r;
                    int note = Mathf.Min(2, (int)(time / 0.12f));
                    float local = time - note * 0.12f;
                    d[i] = Mathf.Sin(2f * Mathf.PI * notes[note] * local) * Mathf.Sin(Mathf.PI * local / 0.12f) * 0.35f;
                }
            });
            CardFlip = Make(0.17f, "card flip", (d, n, r) =>
            {
                var dust = new System.Random(351);
                for (int i = 0; i < n; i++)
                    d[i] = ((float)dust.NextDouble() * 2f - 1f) * Mathf.Sin(Mathf.PI * i / n) * 0.22f;
            });
            Denied = Make(0.16f, "energy denied", (d, n, r) => Sweep(d, n, r, 190f, 135f, 0.35f, true));
        }

        static AudioClip Make(float seconds, string name, Action<float[], int, int> fill)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(seconds * Rate));
            var data = new float[n];
            fill(data, n, Rate);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Sine(float[] d, int n, int r, float freq, float decay)
        {
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                d[i] = Mathf.Sin(2f * Mathf.PI * freq * i / r) * Mathf.Exp(-decay * t);
            }
        }

        static void Triangle(float[] d, int n, int r, float freq)
        {
            for (int i = 0; i < n; i++)
            {
                float p = (freq * i / r) % 1f;
                float tri = p < 0.5f ? 4f * p - 1f : 3f - 4f * p;
                d[i] = tri * Mathf.Exp(-6f * i / n) * 0.6f;
            }
        }

        static void Glass(float[] d, int n, int r, float gain, float pitch)
        {
            for (int i = 0; i < n; i++)
            {
                float env = Mathf.Exp(-7f * i / (float)n);
                float a = Mathf.Sin(2f * Mathf.PI * 2400f * pitch * i / r);
                float b = Mathf.Sin(2f * Mathf.PI * 3700f * pitch * i / r);
                d[i] = (a + b) * 0.35f * env * gain;
            }
        }

        static void Sweep(float[] d, int n, int r, float from, float to, float gain, bool square)
        {
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float freq = Mathf.Lerp(from, to, u);
                phase += freq / r;
                float wave = square ? (Mathf.Repeat(phase, 1f) < 0.5f ? 1f : -1f) : Mathf.Sin(2f * Mathf.PI * phase);
                d[i] = wave * Mathf.Exp(-4f * u) * gain * 0.5f;
            }
        }

        static void PourNoise(float[] d, int n, int r, float low, float high, float speed)
        {
            var rng = new System.Random(7);
            float lp = 0f;
            float hp = 0f;
            float gurglePhase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float cut = Mathf.Lerp(low, high, 0.5f) / r;
                lp += (noise - lp) * Mathf.Clamp01(cut * 8f);
                hp = noise - lp;
                float band = Mathf.Lerp(lp, hp, 0.45f);
                if (i % Mathf.Max(1, (int)(r * 0.04f * speed)) == 0) gurglePhase = UnityEngine.Random.value;
                float gurgle = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(300f, 500f, u) * i / r) * (u % 0.18f < 0.04f ? 0.35f : 0f);
                float env = Mathf.Sin(u * Mathf.PI) * speed;
                d[i] = (band * 0.35f + gurgle) * env;
            }
        }

        static void Bell(float[] d, int n, int r, float freq, float gain)
        {
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Exp(-5f * u);
                float s = Mathf.Sin(2f * Mathf.PI * freq * i / r);
                s += 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * i / r);
                s += 0.15f * Mathf.Sin(2f * Mathf.PI * freq * 5.4f * i / r);
                d[i] += s * env * gain * 0.35f;
            }
        }

        static void BellServe(float[] d, int n, int r)
        {
            int split = (int)(0.12f * r);
            Bell(d, n, r, 1567.98f, 0.8f);
            for (int i = split; i < n; i++)
            {
                float u = (i - split) / (float)(n - split);
                float env = Mathf.Exp(-4f * u);
                float freq = 2093f;
                d[i] += Mathf.Sin(2f * Mathf.PI * freq * i / r) * env * 0.25f;
            }
        }

        static void NopeFill(float[] d, int n, int r)
        {
            for (int pulse = 0; pulse < 2; pulse++)
            {
                int start = pulse * (int)(0.08f * r);
                int len = (int)(0.07f * r);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float wave = Mathf.Repeat(180f * (start + i) / r, 1f) < 0.5f ? 1f : -1f;
                    d[start + i] = wave * Mathf.Exp(-8f * i / len) * 0.12f;
                }
            }
        }

        static void WinFill(float[] d, int n, int r)
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            int step = n / 5;
            for (int k = 0; k < notes.Length; k++)
            {
                int start = k * step;
                for (int i = 0; i < step && start + i < n; i++)
                {
                    float env = Mathf.Exp(-4f * i / step);
                    d[start + i] += Mathf.Sin(2f * Mathf.PI * notes[k] * (start + i) / r) * env * 0.35f;
                }
            }
            Bell(d, n, r, 1567.98f, 0.4f);
        }

        static void LoseFill(float[] d, int n, int r)
        {
            int half = n / 2;
            ToneSpan(d, r, 0, half, 392f);
            ToneSpan(d, r, half, n - half, 329.63f);
        }

        static void ToneSpan(float[] d, int r, int start, int len, float freq)
        {
            for (int i = 0; i < len && start + i < d.Length; i++)
            {
                float p = (freq * (start + i) / r) % 1f;
                float tri = p < 0.5f ? 4f * p - 1f : 3f - 4f * p;
                d[start + i] = tri * Mathf.Exp(-3f * i / len) * 0.35f;
            }
        }

        static void HintFill(float[] d, int n, int r)
        {
            Blip(d, r, 0, 0.04f, 1800f, 0.15f);
            Blip(d, r, (int)(0.08f * r), 0.04f, 2200f, 0.15f);
        }

        static void Blip(float[] d, int r, int start, float seconds, float freq, float gain)
        {
            int len = (int)(seconds * r);
            for (int i = 0; i < len && start + i < d.Length; i++)
                d[start + i] += Mathf.Sin(2f * Mathf.PI * freq * i / r) * Mathf.Exp(-10f * i / len) * gain;
        }

        static void PopFill(float[] d, int n, int r)
        {
            var rng = new System.Random(3);
            int noise = (int)(0.03f * r);
            for (int i = 0; i < noise && i < n; i++)
                d[i] = ((float)rng.NextDouble() * 2f - 1f) * (1f - i / (float)noise) * 0.4f;
            for (int i = 0; i < n; i++)
                d[i] += Mathf.Sin(2f * Mathf.PI * 500f * i / r) * Mathf.Exp(-8f * i / (float)n) * 0.35f;
        }

        static void RevealFill(float[] d, int n, int r)
        {
            float[] notes = { 1568f, 1976f, 2349f };
            for (int k = 0; k < notes.Length; k++)
                Blip(d, r, k * (int)(0.06f * r), 0.12f, notes[k], 0.2f);
        }

        static void WhooshFill(float[] d, int n, int r)
        {
            var rng = new System.Random(11);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float follow = Mathf.Lerp(0.02f, 0.4f, u);
                lp += (noise - lp) * follow;
                d[i] = lp * Mathf.Sin(u * Mathf.PI) * 0.45f;
            }
        }
    }
}
