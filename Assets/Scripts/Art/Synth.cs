using System;

namespace CoverShooter.Art
{
    /// <summary>用程式合成的音效，回傳單聲道樣本，範圍 -1..1。</summary>
    public static class Synth
    {
        public const int SampleRate = 44100;

        public static float[] Shoot() => Make(0.13f, 0.5f, (t, s) => s.Noise * Fall(t, 45f) * 0.7f + s.Tone(Slide(t, 420f, 90f, 0.06f)) * Fall(t, 30f) * 0.6f);

        public static float[] Hit() => Make(0.09f, 0.4f, (t, s) => s.Square(Slide(t, 900f, 380f, 0.05f)) * Fall(t, 50f) * 0.5f + s.Noise * Fall(t, 90f) * 0.4f);

        /// <summary>打在盾牌上：金屬聲，和一般命中明顯不同。</summary>
        public static float[] Block() => Make(0.22f, 0.35f, (t, s) => (s.Tone(2150f) + s.Tone2(3370f) * 0.6f) * Fall(t, 22f));

        public static float[] EnemyDown() => Make(0.4f, 0.55f, (t, s) => s.LowNoise(0.25f) * Fall(t, 9f) + s.Tone(Slide(t, 260f, 45f, 0.3f)) * Fall(t, 10f) * 0.7f);

        public static float[] PlayerHurt() => Make(0.28f, 0.7f, (t, s) => s.Tone(Slide(t, 210f, 70f, 0.2f)) * Fall(t, 12f) + s.LowNoise(0.3f) * Fall(t, 20f) * 0.6f);

        public static float[] CoverHit() => Make(0.2f, 0.5f, (t, s) => s.LowNoise(0.12f) * Fall(t, 18f) * 1.6f);

        public static float[] CoverBreak() => Make(0.9f, 0.85f, (t, s) => s.LowNoise(0.1f) * Fall(t, 4.5f) * 1.8f + s.Tone(Slide(t, 95f, 35f, 0.6f)) * Fall(t, 5f) * 0.7f);

        public static float[] ReloadStart() => Clicks(0.16f, 0.35f, 0f, 700f, 0.07f, 520f);

        public static float[] ReloadDone() => Clicks(0.18f, 0.4f, 0f, 620f, 0.06f, 1150f);

        public static float[] Click() => Make(0.07f, 0.35f, (t, s) => s.Tone(Slide(t, 660f, 990f, 0.05f)) * Fall(t, 45f));

        public static float[] WaveStart() => Notes(0.13f, 0.4f, 392f, 523f, 659f);

        public static float[] Won() => Notes(0.17f, 0.45f, 523f, 659f, 784f, 1047f, 784f, 1047f);

        public static float[] Lost() => Notes(0.26f, 0.45f, 392f, 330f, 262f, 196f);

        /// <summary>Boss 蓄力：四秒左右逐漸升高的警告。</summary>
        public static float[] Charge() => Make(3.6f, 0.4f, (t, s) =>
            s.Square(Slide(t, 70f, 330f, 3.6f)) * 0.5f * Math.Min(1f, t * 2f) * Math.Min(1f, (3.6f - t) * 8f) * (0.65f + 0.35f * (float)Math.Sin(t * t * 14f)));

        public static float[] Interrupt() => Make(0.8f, 0.8f, (t, s) => s.LowNoise(0.35f) * Fall(t, 6f) + s.Tone(Slide(t, 1300f, 110f, 0.45f)) * Fall(t, 6f) * 0.8f);

        private static float[] Clicks(float seconds, float volume, float first, float firstPitch, float second, float secondPitch) =>
            Make(seconds, volume, (t, s) =>
                (t >= first ? s.Square(firstPitch) * Fall(t - first, 90f) : 0f) + (t >= second ? s.Tone(secondPitch) * Fall(t - second, 60f) : 0f));

        private static float[] Notes(float noteSeconds, float volume, params float[] pitches) =>
            Make(noteSeconds * pitches.Length + 0.25f, volume, (t, s) =>
            {
                int index = Math.Min(pitches.Length - 1, (int)(t / noteSeconds));
                float local = t - index * noteSeconds;
                return (s.Tone(pitches[index]) * 0.7f + s.Square(pitches[index]) * 0.15f) * Fall(local, index == pitches.Length - 1 ? 6f : 9f);
            });

        /// <summary>產生樣本、把最大音量調到 volume，並在頭尾淡入淡出避免爆音。</summary>
        private static float[] Make(float seconds, float volume, Func<float, Voice, float> wave)
        {
            var samples = new float[(int)(seconds * SampleRate)];
            var voice = new Voice();
            float peak = 1e-6f;
            for (int i = 0; i < samples.Length; i++)
            {
                voice.Next();
                samples[i] = wave(i / (float)SampleRate, voice);
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }

            const int Fade = 64;
            for (int i = 0; i < samples.Length; i++)
            {
                float edge = Math.Min(1f, Math.Min(i, samples.Length - 1 - i) / (float)Fade);
                samples[i] *= volume / peak * edge;
            }
            return samples;
        }

        private static float Fall(float t, float speed) => (float)Math.Exp(-t * speed);

        private static float Slide(float t, float from, float to, float seconds) =>
            from * (float)Math.Pow(to / from, Math.Min(1f, t / seconds));

        /// <summary>振盪器與噪音。相位逐樣本累加，音高滑動時才不會有雜音。</summary>
        private sealed class Voice
        {
            private readonly Random random = new Random(7);
            private double tonePhase, tone2Phase, squarePhase;
            private float low;

            public float Noise { get; private set; }

            public void Next() => Noise = (float)random.NextDouble() * 2f - 1f;

            public float Tone(float pitch) => (float)Math.Sin(Advance(ref tonePhase, pitch) * Math.PI * 2.0);

            public float Tone2(float pitch) => (float)Math.Sin(Advance(ref tone2Phase, pitch) * Math.PI * 2.0);

            public float Square(float pitch) => Advance(ref squarePhase, pitch) < 0.5 ? 1f : -1f;

            /// <summary>濾過的噪音，amount 越小越低沉。</summary>
            public float LowNoise(float amount) => low += (Noise - low) * amount;

            private static double Advance(ref double phase, float pitch)
            {
                phase += pitch / SampleRate;
                phase -= Math.Floor(phase);
                return phase;
            }
        }
    }
}
