using System.Collections.Generic;
using UnityEngine;

namespace KullerinYolu.Audio
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private const int SampleRate = 44100;
        private AudioSource sfxSource;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static void ResetStaticState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = 0.72f;

            SynthesizeAllClips();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlaySlash(bool heavy = false)
        {
            Play(heavy ? "slash_heavy" : "slash_light", heavy ? 0.65f : 0.55f, UnityEngine.Random.Range(0.94f, 1.06f));
        }

        public void PlayHit(bool heavy = false)
        {
            Play(heavy ? "hit_heavy" : "hit_light", heavy ? 0.80f : 0.68f, UnityEngine.Random.Range(0.92f, 1.08f));
        }

        public void PlayParry()
        {
            Play("parry", 0.85f, UnityEngine.Random.Range(0.98f, 1.05f));
        }

        public void PlayBlock()
        {
            Play("block", 0.65f, UnityEngine.Random.Range(0.92f, 1.04f));
        }

        public void PlayDash()
        {
            Play("dash", 0.50f, UnityEngine.Random.Range(0.96f, 1.06f));
        }

        public void PlayJump()
        {
            Play("jump", 0.40f, UnityEngine.Random.Range(0.95f, 1.05f));
        }

        public void PlayWound()
        {
            Play("wound", 0.78f, 1.0f);
        }

        public void PlayChoice()
        {
            Play("choice", 0.62f, 1.0f);
        }

        public void PlayKingLaugh()
        {
            Play("king_laugh", 0.82f, 1.0f);
        }

        private void Play(string key, float volume, float pitch)
        {
            if (sfxSource == null) return;
            if (clips.TryGetValue(key, out AudioClip clip) && clip != null)
            {
                sfxSource.pitch = pitch;
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private void SynthesizeAllClips()
        {
            clips["slash_light"] = CreateWhoosh("slash_light", 0.16f, 950f, 320f, 0.35f);
            clips["slash_heavy"] = CreateWhoosh("slash_heavy", 0.24f, 680f, 170f, 0.45f);
            clips["dash"] = CreateWhoosh("dash", 0.18f, 520f, 220f, 0.28f);
            clips["jump"] = CreateWhoosh("jump", 0.11f, 220f, 480f, 0.20f);
            clips["hit_light"] = CreateImpact("hit_light", 0.14f, 165f, 0.6f);
            clips["hit_heavy"] = CreateImpact("hit_heavy", 0.22f, 110f, 0.75f);
            clips["block"] = CreateImpact("block", 0.15f, 240f, 0.45f);
            clips["parry"] = CreateMetallicRing("parry", 0.52f, 1120f, 1680f);
            clips["wound"] = CreateHeartbeat("wound", 0.36f);
            clips["choice"] = CreateChime("choice", 0.65f, 293.66f, 440f);
            clips["king_laugh"] = CreateSinisterRumble("king_laugh", 0.95f);
        }

        private static AudioClip CreateWhoosh(string name, float dur, float fStart, float fEnd, float noiseMix)
        {
            int len = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[len];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(t * Mathf.PI);
                float freq = Mathf.Lerp(fStart, fEnd, t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Clamp01(freq / (SampleRate * 0.25f));
                lp = Mathf.Lerp(lp, noise, alpha);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate)) * 0.35f;
                data[i] = Mathf.Clamp((lp * noiseMix + tone * (1f - noiseMix)) * env, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateImpact(string name, float dur, float baseFreq, float crunch)
        {
            int len = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[len];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Exp(-t * 14f);
                float freq = Mathf.Lerp(baseFreq * 1.8f, baseFreq * 0.5f, t);
                float body = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 24f) * crunch;
                data[i] = Mathf.Clamp((body * 0.75f + noise) * env, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateMetallicRing(string name, float dur, float f1, float f2)
        {
            int len = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 6.5f);
                float s = Mathf.Sin(2f * Mathf.PI * f1 * sec) * 0.5f
                        + Mathf.Sin(2f * Mathf.PI * f2 * sec) * 0.35f
                        + Mathf.Sin(2f * Mathf.PI * (f2 * 1.49f) * sec) * 0.2f;
                data[i] = Mathf.Clamp(s * env, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateHeartbeat(string name, float dur)
        {
            int len = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float p1 = Mathf.Exp(-Mathf.Pow((t - 0.12f) * 14f, 2f));
                float p2 = Mathf.Exp(-Mathf.Pow((t - 0.42f) * 12f, 2f)) * 0.8f;
                float sub = Mathf.Sin(2f * Mathf.PI * 58f * sec);
                data[i] = Mathf.Clamp(sub * (p1 + p2), -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateChime(string name, float dur, float f1, float f2)
        {
            int len = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 4.2f);
                float s = Mathf.Sin(2f * Mathf.PI * f1 * sec) * 0.55f + Mathf.Sin(2f * Mathf.PI * f2 * sec) * 0.4f;
                data[i] = Mathf.Clamp(s * env, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateSinisterRumble(string name, float dur)
        {
            int len = Mathf.RoundToInt(SampleRate * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 5.2f * sec);
                float env = Mathf.Sin(t * Mathf.PI) * pulse;
                float chord = Mathf.Sin(2f * Mathf.PI * 98f * sec) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * 103.8f * sec) * 0.35f
                            + Mathf.Sin(2f * Mathf.PI * 146.8f * sec) * 0.25f;
                data[i] = Mathf.Clamp(chord * env, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
