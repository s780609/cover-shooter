using System;
using System.Collections.Generic;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>
    /// 音效。樣本由 Synth 預先合成。瀏覽器要使用者互動後才能出聲，所以按下「開始」時才呼叫 Initialize。
    /// </summary>
    public sealed class Sfx
    {
        private const int VoiceCount = 12;
        /// <summary>同一種音效的最短間隔，避免穿透彈一次命中多個時爆音。</summary>
        private const float MinInterval = 0.04f;

        private readonly GameObject owner;
        private readonly Dictionary<GameEventType, Sound> sounds = new Dictionary<GameEventType, Sound>();
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private AudioSource chargeVoice;
        private Sound click;
        private int nextVoice;
        private bool initialized;

        public Sfx(GameObject owner)
        {
            this.owner = owner;
        }

        public bool IsOn { get; private set; } = true;

        public void Initialize()
        {
            if (initialized)
                return;
            initialized = true;

            for (int i = 0; i < VoiceCount; i++)
                voices.Add(NewVoice());
            chargeVoice = NewVoice();
            chargeVoice.clip = ToClip("BossCharging", Synth.Charge());

            click = new Sound(ToClip("Click", Synth.Click()), 0f);
            Add(GameEventType.ShotFired, Synth.Shoot, 0.06f, 0.55f);
            Add(GameEventType.EnemyHit, Synth.Hit, 0.08f, 0.7f);
            Add(GameEventType.EnemyBlocked, Synth.Block, 0.05f);
            Add(GameEventType.EnemyDied, Synth.EnemyDown, 0.08f);
            Add(GameEventType.PlayerHit, Synth.PlayerHurt, 0.05f);
            Add(GameEventType.CoverHit, Synth.CoverHit, 0.1f);
            Add(GameEventType.CoverBroken, Synth.CoverBreak, 0f);
            Add(GameEventType.ReloadStarted, Synth.ReloadStart, 0f);
            Add(GameEventType.ReloadFinished, Synth.ReloadDone, 0f);
            Add(GameEventType.WaveStarted, Synth.WaveStart, 0f);
            Add(GameEventType.BossInterrupted, Synth.Interrupt, 0f);
            Add(GameEventType.Won, Synth.Won, 0f);
            Add(GameEventType.Lost, Synth.Lost, 0f);
        }

        public void Toggle()
        {
            IsOn = !IsOn;
            AudioListener.volume = IsOn ? 1f : 0f;
        }

        public void PlayClick()
        {
            if (initialized)
                Play(click);
        }

        public void Handle(List<GameEvent> events)
        {
            if (!initialized)
                return;
            foreach (GameEvent e in events)
            {
                if (e.Type == GameEventType.BossCharging)
                    chargeVoice.Play();
                else if (e.Type == GameEventType.BossInterrupted || e.Type == GameEventType.Won || e.Type == GameEventType.Lost)
                    chargeVoice.Stop();
                if (sounds.TryGetValue(e.Type, out Sound sound))
                    Play(sound);
            }
        }

        private void Add(GameEventType type, Func<float[]> synth, float pitchRange, float volume = 1f) =>
            sounds[type] = new Sound(ToClip(type.ToString(), synth()), pitchRange, volume);

        private void Play(Sound sound)
        {
            if (Time.unscaledTime - sound.LastPlayed < MinInterval)
                return;
            sound.LastPlayed = Time.unscaledTime;
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Count;
            voice.clip = sound.Clip;
            voice.volume = sound.Volume;
            voice.pitch = 1f + UnityEngine.Random.Range(-sound.PitchRange, sound.PitchRange);
            voice.Play();
        }

        private AudioSource NewVoice()
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private static AudioClip ToClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Synth.SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private sealed class Sound
        {
            public readonly AudioClip Clip;
            public readonly float PitchRange;
            public readonly float Volume;
            public float LastPlayed = -1f;

            public Sound(AudioClip clip, float pitchRange, float volume = 1f)
            {
                Clip = clip;
                PitchRange = pitchRange;
                Volume = volume;
            }
        }
    }
}
