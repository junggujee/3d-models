using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 코드로 만든 효과음(소리 파일 없이 — AudioClip.Create 로 한 번 합성해 캐시). 2D 로 재생(카메라 AudioListener).
    ///   Thunder 벼락(찢어지는 딱 소리 + 낮은 우르릉) · Rumble 먹구름 우르르 · Slam 거대한 쾅(부리) · Shine 햇빛(올라가는 금빛 울림) · Pierce 삼지창 꿰뚫기(번쩍 + 쿵) · Charge 삼지창 끝에 전기가 모임(지지직 + 올라가는 윙).
    /// 쓰는 곳: World/EmperorJudgment(끼룩 천벌 — 사용자 명세: 낙뢰마다 강한 섬광과 타격 효과음).
    /// </summary>
    public static class SynthSfx
    {
        public enum Kind { Thunder, Rumble, Slam, Shine, Pierce, Charge }
        const int Rate = 22050;
        static readonly Dictionary<Kind, AudioClip> clips = new();
        static AudioSource source;
        public static float Volume = 0.8f;

        public static void Play(Kind k, float volume = 1f, float pitch = 1f)
        {
            if (source == null)
            {
                var go = new GameObject("SynthSfx"); Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>(); source.spatialBlend = 0f; source.playOnAwake = false; source.ignoreListenerPause = true;
            }
            if (!clips.TryGetValue(k, out var c) || c == null) clips[k] = c = Make(k);
            source.pitch = pitch; source.PlayOneShot(c, Mathf.Clamp01(volume * Volume));
        }

        static AudioClip Make(Kind k)
        {
            float len = k switch { Kind.Thunder => 1.8f, Kind.Rumble => 2.4f, Kind.Slam => 0.9f, Kind.Shine => 1.6f, Kind.Charge => 1.5f, _ => 2.2f };
            int n = (int)(len * Rate); var d = new float[n]; var rng = new System.Random(17 + (int)k);
            float low = 0f, low2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, w = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += (w - low) * 0.02f; low2 += (low - low2) * 0.05f;   // 걸러서 낮은 우르릉
                float v = 0f;
                switch (k)
                {
                    case Kind.Thunder:
                        v = w * Mathf.Exp(-t * 18f) * 0.9f + low2 * 9f * Mathf.Exp(-t * 1.6f) * (0.6f + 0.4f * Mathf.Sin(t * 23f)) + (t < 0.012f ? 0.8f : 0f);
                        break;
                    case Kind.Rumble:
                        v = low2 * 10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len)) * (0.7f + 0.3f * Mathf.Sin(t * 9f));
                        break;
                    case Kind.Slam:
                        v = Mathf.Sin(2f * Mathf.PI * (55f * t - 18f * t * t)) * Mathf.Exp(-t * 5f) * 0.9f + w * Mathf.Exp(-t * 30f) * 0.6f;
                        break;
                    case Kind.Shine:
                        float f = 440f + 440f * t / len, env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len));
                        v = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)) * 0.25f * env;
                        break;
                    case Kind.Charge:
                        float cf = 90f + 260f * t * t / (len * len), ce = Mathf.Clamp01(t / len) * Mathf.Clamp01((len - t) * 8f);
                        v = (Mathf.Sin(2f * Mathf.PI * cf * t) * 0.45f + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * cf * 0.5f * t)) * 0.12f + w * (rng.NextDouble() < 0.06 ? 0.9f : 0.15f)) * ce;
                        break;
                    case Kind.Pierce:
                        v = w * Mathf.Exp(-t * 10f) * 0.8f + Mathf.Sin(2f * Mathf.PI * (70f - 25f * t) * t) * Mathf.Exp(-t * 2.2f) * 0.8f + low2 * 8f * Mathf.Exp(-t * 1.2f);
                        break;
                }
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var c = AudioClip.Create("Synth_" + k, n, 1, Rate, false); c.SetData(d, 0); return c;
        }
    }
}
