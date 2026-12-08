using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 먹구름(황제오리 — "오"번"리"개"오"공"리"격 · 끼룩 천벌): 납작한 구 여러 개가 부풀어 오르며 뭉치고(불투명 짙은 보라 먹빛), 안에서 번개가 번쩍임(점광원 + 덩이 밝아짐).
    /// 금빛 고리(goldHalo — 천벌: 구름 밑에 도는 금 고리 + 고리에서 대상으로 모이는 빛살 Rays) · Part = 사방으로 흩어지며 사라짐(햇빛이 쏟아질 때).
    /// 재질은 정적 캐시(Sprites/Default = 조명 없이 그 색 그대로), 덩이 색은 MaterialPropertyBlock.
    /// </summary>
    public class StormCloudFx : MonoBehaviour
    {
        static Material puffMat, lineMat;
        static readonly Color Ink = new Color(0.17f, 0.15f, 0.24f, 0.93f), InkLit = new Color(0.62f, 0.58f, 0.85f, 0.95f), HaloGold = new Color(1f, 0.84f, 0.38f, 0.95f);
        readonly List<(Transform t, Renderer r, Vector3 home, Vector3 size, float phase)> puffs = new();
        readonly List<LineRenderer> rays = new();
        MaterialPropertyBlock mpb; Light glow; LineRenderer halo, haloSoft; Transform rayTarget;
        float t, grow = 0.7f, radius, flashK, partT = -1f, partDur = 1f; bool raysOn;

        public static StormCloudFx Spawn(Vector3 center, float radius, bool goldHalo = false)
        {
            if (puffMat == null) { puffMat = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3050 }; lineMat = new Material(Shader.Find("Sprites/Default")); }
            var go = new GameObject("StormCloud"); go.transform.position = center; var fx = go.AddComponent<StormCloudFx>(); fx.radius = radius; fx.mpb = new MaterialPropertyBlock();
            int n = Mathf.Clamp(Mathf.RoundToInt(radius * 4f), 8, 26);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.399f, r = radius * Mathf.Sqrt((i + 0.5f) / n) * 0.9f;   // 해바라기 배치로 고르게
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(p.GetComponent<Collider>()); p.name = "Puff";
                p.transform.SetParent(go.transform, false); var home = new Vector3(Mathf.Cos(a) * r, Random.Range(-0.25f, 0.45f) * radius * 0.3f, Mathf.Sin(a) * r);
                var size = new Vector3(Random.Range(0.55f, 0.85f), Random.Range(0.32f, 0.45f), Random.Range(0.55f, 0.85f)) * radius * (1.05f - 0.35f * r / radius);
                var mr = p.GetComponent<Renderer>(); mr.sharedMaterial = puffMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                fx.puffs.Add((p.transform, mr, home, size, Random.Range(0f, 6.28f)));
            }
            fx.glow = new GameObject("CloudGlow").AddComponent<Light>(); fx.glow.transform.SetParent(go.transform, false); fx.glow.transform.localPosition = Vector3.down * radius * 0.25f;
            fx.glow.type = LightType.Point; fx.glow.color = new Color(0.75f, 0.7f, 1f); fx.glow.range = radius * 5f; fx.glow.intensity = 0f;
            if (goldHalo)
            {
                fx.halo = Ring(go.transform, radius * 0.72f, 0.22f, HaloGold); fx.haloSoft = Ring(go.transform, radius * 0.78f, 0.6f, new Color(1f, 0.8f, 0.4f, 0.3f));
            }
            ThirdPersonCamera.Shake(0.05f, 0.8f);
            return fx;
        }
        static LineRenderer Ring(Transform parent, float r, float w, Color c)
        {
            var g = new GameObject("Halo"); g.transform.SetParent(parent, false); g.transform.localPosition = Vector3.down * r * 0.32f;
            var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.loop = true; l.positionCount = 64; l.sharedMaterial = lineMat; l.widthMultiplier = w; l.startColor = l.endColor = c;
            for (int i = 0; i < 64; i++) { float a = i / 64f * Mathf.PI * 2f; float wob = 1f + 0.03f * Mathf.Sin(a * 7f); l.SetPosition(i, new Vector3(Mathf.Cos(a) * r * wob, 0f, Mathf.Sin(a) * r * wob)); }
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l;
        }

        /// <summary>구름 안 번개(덩이가 번쩍 밝아지고 점광원).</summary>
        public void Flash(float k = 1f) { flashK = Mathf.Max(flashK, k); }
        /// <summary>금 고리 위 한 점(각도 rad) — 고리에서 대상으로 번개를 내리꽂을 때.</summary>
        public Vector3 HaloPoint(float angle)
        {
            float r = radius * 0.72f; return transform.TransformPoint(new Vector3(Mathf.Cos(angle) * r, -r * 0.32f, Mathf.Sin(angle) * r));
        }
        /// <summary>고리에서 target 으로 모이는 가는 금빛 살(on = 켜기/끄기).</summary>
        public void Rays(Transform target, bool on)
        {
            rayTarget = target; raysOn = on;
            if (on && rays.Count == 0)
                for (int i = 0; i < 12; i++)
                {
                    var g = new GameObject("Ray"); g.transform.SetParent(transform, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.positionCount = 2; l.sharedMaterial = lineMat;
                    l.startColor = new Color(1f, 0.9f, 0.5f, 0.85f); l.endColor = new Color(1f, 0.96f, 0.75f, 0.2f); l.widthMultiplier = 0.08f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rays.Add(l);
                }
        }
        /// <summary>흩어지며 사라짐(seconds 뒤 파괴).</summary>
        public void Part(float seconds) { if (partT >= 0f) return; partT = 0f; partDur = Mathf.Max(0.1f, seconds); Rays(null, false); }

        void Update()
        {
            float dt = Time.deltaTime; t += dt; flashK = Mathf.MoveTowards(flashK, 0f, dt * 3.5f);
            if (Random.value < dt * 1.6f) flashK = Mathf.Max(flashK, Random.Range(0.25f, 0.6f));   // 가끔 저절로 우르릉
            float g = Mathf.SmoothStep(0f, 1f, t / grow), part = partT >= 0f ? Mathf.Clamp01((partT += dt) / partDur) : 0f;
            foreach (var p in puffs)
            {
                if (!p.t) continue;
                Vector3 wob = new Vector3(Mathf.Sin(t * 0.9f + p.phase), Mathf.Sin(t * 1.3f + p.phase * 1.7f) * 0.5f, Mathf.Cos(t * 0.8f + p.phase)) * radius * 0.03f;
                Vector3 outward = new Vector3(p.home.x, 0f, p.home.z).normalized * radius * 1.6f * part;
                p.t.localPosition = p.home * (0.4f + 0.6f * g) + wob + outward;
                p.t.localScale = p.size * g * (1f - 0.6f * part) * (1f + 0.04f * Mathf.Sin(t * 2f + p.phase));
                var c = Color.Lerp(Ink, InkLit, flashK * (0.6f + 0.4f * Mathf.Sin(p.phase * 3f))); c.a *= 1f - part;
                mpb.SetColor("_Color", c); p.r.SetPropertyBlock(mpb);
            }
            if (glow) glow.intensity = flashK * 7f * (1f - part);
            if (halo) { halo.transform.Rotate(0f, 40f * dt, 0f, Space.Self); haloSoft.transform.Rotate(0f, -25f * dt, 0f, Space.Self); halo.widthMultiplier = 0.22f * g * (1f - part) * (1f + 0.3f * flashK); haloSoft.widthMultiplier = 0.6f * g * (1f - part); }
            for (int i = 0; i < rays.Count; i++)
            {
                var l = rays[i]; bool on = raysOn && rayTarget != null; l.enabled = on; if (!on) continue;
                float a = i / (float)rays.Count * Mathf.PI * 2f + t * 0.7f; l.SetPosition(0, HaloPoint(a)); l.SetPosition(1, rayTarget.position + Vector3.up * 1.0f);
                l.widthMultiplier = (0.05f + 0.07f * Mathf.PerlinNoise(t * 9f, i)) * (1f + flashK);
            }
            if (part >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>햇빛 기둥(천벌 마지막: 먹구름이 걷히고 밝은 햇빛이 쏟아짐) — 투명 금빛 원기둥 두 겹 + 위에서 비추는 스포트라이트 + 떠다니는 금빛 가루. Fade 로 사라짐.</summary>
    public class SunbeamFx : MonoBehaviour
    {
        static Material beamMat; Transform inner, outer; Light spot; float t, fadeT = -1f, rad;
        public static SunbeamFx Spawn(Vector3 ground, float radius)
        {
            if (beamMat == null) beamMat = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3060 };
            var go = new GameObject("Sunbeam"); go.transform.position = ground; var fx = go.AddComponent<SunbeamFx>(); fx.rad = radius;
            fx.outer = Cyl(go.transform, new Color(1f, 0.9f, 0.55f, 0.16f)); fx.inner = Cyl(go.transform, new Color(1f, 0.97f, 0.8f, 0.3f));
            fx.spot = new GameObject("SunSpot").AddComponent<Light>(); fx.spot.transform.SetParent(go.transform, false); fx.spot.transform.localPosition = Vector3.up * 14f; fx.spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fx.spot.type = LightType.Spot; fx.spot.spotAngle = 40f; fx.spot.range = 30f; fx.spot.color = new Color(1f, 0.93f, 0.7f); fx.spot.intensity = 0f;
            return fx;
        }
        static Transform Cyl(Transform parent, Color c)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false);
            var r = g.GetComponent<Renderer>(); r.material = new Material(beamMat) { color = c }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }
        public void Fade() { if (fadeT < 0f) fadeT = 0f; }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; t += dt; float k = Mathf.SmoothStep(0f, 1f, t / 0.6f) * (fadeT >= 0f ? 1f - Mathf.Clamp01((fadeT += dt) / 0.8f) : 1f);
            float h = 18f; outer.localScale = new Vector3(rad * 2.4f * k, h * 0.5f, rad * 2.4f * k); outer.localPosition = Vector3.up * h * 0.5f;
            inner.localScale = new Vector3(rad * 1.2f * k, h * 0.5f, rad * 1.2f * k); inner.localPosition = Vector3.up * h * 0.5f; inner.Rotate(0f, 30f * dt, 0f);
            spot.intensity = 9f * k;
            if (Random.value < dt * 14f * k) SparkBurst.Spawn(transform.position + new Vector3(Random.Range(-rad, rad), Random.Range(0.3f, 4f), Random.Range(-rad, rad)), Vector3.down, 2, 0.6f, SparkBurst.Gold);
            if (fadeT >= 0.8f) Destroy(gameObject);
        }
        void OnDestroy() { foreach (var r in GetComponentsInChildren<Renderer>()) if (r) Destroy(r.material); }
    }
}
