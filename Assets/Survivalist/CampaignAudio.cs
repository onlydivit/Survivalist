using System;
using UnityEngine;

namespace Survivalist
{
    internal enum Cue { Fire, Reload, Hit, Alert, Pickup, Runner, Complete, Groan, Snarl, Armor, Pounce, Down }

    internal sealed class CampaignAudio : IDisposable
    {
        private readonly AudioSource source;
        private readonly AudioSource[] voices = new AudioSource[6];
        private readonly AudioClip[] clips = new AudioClip[12];
        private int voiceSlot;

        internal CampaignAudio(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            clips[(int)Cue.Fire] = Make("Weapon report", 0.13f, 135f, 0.86f, 24f);
            clips[(int)Cue.Reload] = Make("Reload click", 0.23f, 315f, 0.57f, 15f);
            clips[(int)Cue.Hit] = Make("Hit", 0.12f, 215f, 0.37f, 20f);
            clips[(int)Cue.Alert] = Make("Alarm", 0.66f, 600f, 0.05f, 3.1f);
            clips[(int)Cue.Pickup] = Make("Supply confirmation", 0.22f, 580f, 0.03f, 7f);
            clips[(int)Cue.Runner] = Make("Runner growl", 0.56f, 72f, 0.37f, 4.5f);
            clips[(int)Cue.Complete] = Make("Secure", 0.65f, 360f, 0.025f, 3.8f);
            clips[(int)Cue.Groan] = Vocal("Infected groan", 0.83f, 51f, 2.2f, 521);
            clips[(int)Cue.Snarl] = Vocal("Infected attack", 0.4f, 69f, 5.2f, 161);
            clips[(int)Cue.Pounce] = Vocal("Canopy screech", 0.58f, 139f, 3.2f, 835);
            clips[(int)Cue.Down] = Vocal("Infected falling", 0.46f, 37f, 6.2f, 923);
            clips[(int)Cue.Armor] = Make("Armor strike", 0.16f, 960f, 0.32f, 22f);
            for (int i = 0; i < voices.Length; i++)
            {
                var anchor = new GameObject("Positional voice").transform;
                anchor.SetParent(owner.transform, false);
                var voice = anchor.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.minDistance = 2.2f;
                voice.maxDistance = 24;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.dopplerLevel = 0;
                voices[i] = voice;
            }
        }

        internal void Play(Cue cue, float volume = 1f) => source.PlayOneShot(clips[(int)cue], volume * 0.72f);

        internal void PlayAt(Cue cue, Vector3 position, float volume, bool urgent = false)
        {
            for (int i = 0; i < voices.Length; i++)
            {
                int slot = (voiceSlot + i) % voices.Length;
                if (voices[slot].isPlaying) continue;
                StartVoice(slot);
                return;
            }
            if (urgent) StartVoice(voiceSlot);

            void StartVoice(int slot)
            {
                AudioSource voice = voices[slot];
                voice.Stop();
                voice.transform.position = position;
                voice.clip = clips[(int)cue];
                voice.volume = Mathf.Clamp01(volume * 0.7f);
                voice.pitch = UnityEngine.Random.Range(0.89f, 1.12f);
                voice.Play();
                voiceSlot = (slot + 1) % voices.Length;
            }
        }

        internal void Silence()
        {
            source.Stop();
            foreach (AudioSource voice in voices) voice.Stop();
        }

        private static AudioClip Vocal(string name, float duration, float pitch, float decay, int seed)
        {
            const int sampleRate = 22050;
            var rng = new System.Random(seed);
            var samples = new float[Mathf.CeilToInt(duration * sampleRate)];
            float phase = 0;
            float breath = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                phase += (pitch * (1.32f - 0.47f * t / duration) + 12f * Mathf.Sin(t * 29f)) * 2f * Mathf.PI / sampleRate;
                breath = Mathf.Lerp(breath, (float)rng.NextDouble() * 2f - 1f, 0.12f);
                float rasp = Mathf.Sin(phase) * 0.36f + Mathf.Sin(phase * 2.03f) * 0.22f +
                    Mathf.Sin(phase * 5.4f + breath * 1.3f) * 0.14f + breath * 0.31f;
                float envelope = Mathf.Clamp01(t * 28f) * Mathf.Exp(-decay * t) *
                    Mathf.Clamp01((duration - t) * 16f) * (0.77f + Mathf.Sin(t * 51f) * 0.23f);
                samples[i] = rasp * envelope * 1.22f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Make(string name, float duration, float pitch, float noise, float decay)
        {
            const int sampleRate = 22050;
            var random = new System.Random(829);
            var samples = new float[Mathf.CeilToInt(duration * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float tone = Mathf.Sin(2f * Mathf.PI * (pitch * t - pitch * 0.19f * t * t));
                float grit = (float)(random.NextDouble() * 2 - 1);
                float envelope = Mathf.Min(1f, t * 2500f) * Mathf.Exp(-decay * t) *
                    Mathf.Clamp01((duration - t) * 160f);
                samples[i] = (tone * (1f - noise) + grit * noise) * envelope * 0.52f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Dispose()
        {
            foreach (AudioClip clip in clips) UnityEngine.Object.Destroy(clip);
        }
    }
}
