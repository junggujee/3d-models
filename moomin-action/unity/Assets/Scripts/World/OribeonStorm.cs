using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MoominAction
{
    /// <summary>
    /// 「"오"번"리"개"오"공"리"격」 — 황제오리의 천둥 심판 연출 + 판정 한 판(EmperorDuck 이 시전 때 Begin, 코인마다 Strike, 스킬이 끝나면 End).
    ///   ① 천둥의 전조: 먹구름(StormCloudFx) + 구름 속 금빛 번개 + 주변이 어두워짐 · 삼지창 끝에 금빛 전기가 모임(빛 구슬 · 점광원 · 불티 · Charge 소리)
    ///   ② 내려찍기 → 십자 줄기 동시 · ③ 옆으로 휘두르기 → 대각선 줄기가 휘두른 방향대로 차례로(EmperorDuckMath.OriSegmentDelays) · ④ 높이 들어 크게 → 별(변 5 + 갈래 5) 동시 + 큰 섬광·충격파
    ///   ⑤ End: 구름이 천천히 흩어지고, 땅에 남은 번개 자국이 희미하게 빛나다 사라짐 → 모든 임시 물체 정리(이 GameObject 밑에 모아 둠).
    /// 판정: 합 없음(ClashManager 를 부르지 않음) · 줄기가 땅에 닿는 그 순간 그 줄기 위 대상만 resolver.ApplyHit(방어·회피·감전은 거기서) · 같은 단계에선 한 대상 한 번(OriStageHits).
    /// </summary>
    public class OribeonStorm : MonoBehaviour
    {
        public static readonly Color BoltGold = new Color(1f, 0.82f, 0.22f), BoltWhite = new Color(1f, 0.97f, 0.82f);
        static Material mat;
        public static OribeonStorm Current { get; private set; }
        readonly OriStageHits hits = new();
        readonly List<(LineRenderer l, float born, float life)> traces = new();
        readonly List<(Light l, float orig)> dimmed = new();
        readonly Collider[] buf = new Collider[24];
        Transform owner; Vector3 center; Quaternion rot; Func<Vector3> tip;
        StormCloudFx cloud; Light cloudGold, tipLight, groundLight; Transform orb; Renderer orbR; MaterialPropertyBlock mpb;
        Image flash; GameObject flashCanvas; LineRenderer wave; float waveT = -1f;
        float t, chargeTo, chargeK, chargeSize = 1f, dimK, dimTo, nextCloudBolt, nextSpark, ambientOrig, endT = -1f; Color ambientLightOrig; bool ambientSaved;
        const float EndDur = 2.6f;

        /// <summary>시전(예고) 순간: 자리·방향 고정, 먹구름을 부르고 삼지창 끝에 전기를 모으기 시작.</summary>
        public static OribeonStorm Begin(Transform owner, Vector3 center, Quaternion rot, Func<Vector3> tip)
        {
            if (mat == null) mat = new Material(Shader.Find("Sprites/Default"));
            if (Current != null) Current.Kill();   // 한 번에 하나(어둡게 한 빛을 겹쳐 저장하지 않게)
            var fx = new GameObject("OribeonStorm").AddComponent<OribeonStorm>(); fx.owner = owner; fx.center = center; fx.rot = rot; fx.tip = tip; fx.mpb = new MaterialPropertyBlock();
            fx.transform.position = center; Current = fx;
            fx.cloud = StormCloudFx.Spawn(center + Vector3.up * 12f, 9f); fx.cloud.transform.SetParent(fx.transform, true);
            fx.cloudGold = fx.MakeLight("CloudGold", center + Vector3.up * 9f, BoltGold, 30f);
            fx.groundLight = fx.MakeLight("StrikeLight", center + Vector3.up * 3f, BoltWhite, 26f);
            fx.tipLight = fx.MakeLight("TipLight", center, BoltGold, 9f);
            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(o.GetComponent<Collider>()); o.name = "ChargeOrb"; o.transform.SetParent(fx.transform, false);
            fx.orb = o.transform; fx.orbR = o.GetComponent<Renderer>(); fx.orbR.sharedMaterial = mat; fx.orbR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fx.orb.localScale = Vector3.zero;
            fx.Charge(1f, 0.7f); fx.dimTo = 1f; fx.nextCloudBolt = 0.35f;
            SynthSfx.Play(SynthSfx.Kind.Rumble, 0.9f); SynthSfx.Play(SynthSfx.Kind.Charge, 0.7f);
            return fx;
        }
        Light MakeLight(string n, Vector3 p, Color c, float range)
        {
            var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = p;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 0f; l.shadows = LightShadows.None; return l;
        }
        /// <summary>삼지창 끝 전기 모으기(k 0~1 목표, size = 구슬 크기 배율 — 별 단계는 크게).</summary>
        public void Charge(float k, float size) { chargeTo = Mathf.Clamp01(k); chargeSize = size; }
        Vector3 World(float x, float z) => center + rot * new Vector3(x, 0f, z);

        /// <summary>코인 판정 = 이 단계의 첫 줄기가 땅에 닿는 순간. 줄기마다 OriSegmentDelays 만큼 늦게 떨어지며, 떨어진 그 순간에 판정.</summary>
        public void Strike(AttackContext ctx, CombatResolver resolver, CharacterStats self)
        {
            if (endT >= 0f || ctx == null) return;
            int stage = EmperorDuckMath.OriStage(ctx.coinIndex); var segs = EmperorDuckMath.Pattern(stage); var delays = EmperorDuckMath.OriSegmentDelays(stage);
            // 삼지창을 내리치는 순간 — 짧고 강한 흔들림 + 전기 방출
            ThirdPersonCamera.Shake(stage == 2 ? 0.55f : 0.32f, stage == 2 ? 0.6f : 0.35f); HitStop.Do(stage == 2 ? 0.1f : 0.05f, 0.1f);
            Charge(0f, chargeSize); if (cloud) cloud.Flash(1f); cloudGold.intensity = 10f;
            SynthSfx.Play(SynthSfx.Kind.Slam, stage == 2 ? 1f : 0.75f, stage == 1 ? 1.15f : 1f);
            for (int i = 0; i < segs.Count; i++) StartCoroutine(Land(ctx, resolver, self, stage, i, segs[i], delays[i]));
            if (stage == 2) { flashK = 1f; waveT = 0f; SynthSfx.Play(SynthSfx.Kind.Pierce, 1f, 0.9f); }
            if (stage < 2) Charge(stage == 0 ? 0.35f : 1f, stage == 0 ? 0.7f : 1.7f);   // 다음 단계 준비(별 앞에서는 크게 모음)
        }
        float flashK;
        IEnumerator Land(AttackContext ctx, CombatResolver resolver, CharacterStats self, int stage, int seg, (float ax, float az, float bx, float bz) g, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (endT >= 0f) yield break;
            Vector3 a = World(g.ax, g.az), b = World(g.bx, g.bz); int steps = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / EmperorDuckMath.PatternBoltSpacing));
            Vector3 top = cloud ? cloud.transform.position : center + Vector3.up * 12f;
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)steps), from = new Vector3(p.x, top.y - 1f, p.z) + (top - p).normalized * 0.6f;
                LightningFx.Bolt(from, p, stage == 2 ? 0.55f : 0.42f, i == steps, i % 2 == 0 ? 10 : 4, i % 3 == 0 ? BoltWhite : BoltGold, 0f);
                if (i % 2 == 0) SparkBurst.Spawn(p + Vector3.up * 0.15f, Vector3.up, stage == 2 ? 18 : 12, 6.5f, SparkBurst.Yellow);
            }
            Trace(a, b, stage == 2 ? 3.2f : 2.2f);
            Vector3 mid = (a + b) * 0.5f; groundLight.transform.position = mid + Vector3.up * 2.5f; groundLight.intensity = stage == 2 ? 14f : 9f;
            ClashFlash.Spawn(mid + Vector3.up * 0.6f, BoltGold, stage == 2 ? 9f : 6f, 18f, 0.25f);
            if (seg == 0 || stage == 1) SynthSfx.Play(SynthSfx.Kind.Thunder, stage == 2 ? 1f : 0.8f, UnityEngine.Random.Range(0.9f, 1.1f));
            if (stage == 1) ThirdPersonCamera.Shake(0.14f, 0.15f);
            // 판정 — 땅에 닿은 이 줄기 위만, 같은 단계는 한 번(합 없음)
            if (resolver == null || self == null || ctx.cancelled) yield break;
            int n = Physics.OverlapSphereNonAlloc(mid, Vector3.Distance(a, b) * 0.5f + EmperorDuckMath.PatternWidth, buf, resolver.targetMask.value, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = buf[i].GetComponentInParent<CharacterStats>(); if (c == null || c == self || c.team == self.team || !c.IsAlive) continue;
                Vector3 local = Quaternion.Inverse(rot) * (c.transform.position - center);
                // 같은 대상 구분용 키 — GetInstanceID 는 Unity 6.5+ 에서 오류라 해시로 대체
                if (!EmperorDuckMath.InSegment(stage, seg, local.x, local.z) || !hits.TryHit(stage, c.GetHashCode())) continue;
                resolver.ApplyHit(ctx, c);
                SparkBurst.Spawn(c.transform.position + Vector3.up, Vector3.up, 30, 7f, BoltWhite);
            }
        }
        /// <summary>땅에 남는 번개 자국(금빛 띠 — 잠깐 강하게 남았다가 희미해짐).</summary>
        void Trace(Vector3 a, Vector3 b, float life)
        {
            var g = new GameObject("BoltTrace"); g.transform.SetParent(transform, false);
            var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.sharedMaterial = mat; l.numCapVertices = 3; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            int n = Mathf.Max(4, Mathf.RoundToInt(Vector3.Distance(a, b) / 0.7f)); l.positionCount = n + 1; Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized);
            for (int i = 0; i <= n; i++) { float u = i / (float)n; l.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.up * 0.05f + side * (i == 0 || i == n ? 0f : UnityEngine.Random.Range(-0.25f, 0.25f))); }
            l.widthMultiplier = 0.5f; traces.Add((l, t, life));
        }

        /// <summary>⑤ 마무리: 구름이 천천히 흩어지고 번개 자국은 희미하게 남았다가 사라짐 → 전부 정리. 남은 줄기(늦게 떨어질 대각선)는 취소.</summary>
        public void End()
        {
            if (endT >= 0f) return; endT = 0f; StopAllCoroutines(); Charge(0f, chargeSize); dimTo = 0f;
            if (cloud) { cloud.transform.SetParent(null, true); cloud.Part(EndDur); cloud = null; }
            for (int i = 0; i < traces.Count; i++) { var tr = traces[i]; tr.life = Mathf.Max(tr.life, t - tr.born + EndDur * 0.9f); traces[i] = tr; }   // 남은 자국은 구름이 걷히는 동안 희미하게
            SynthSfx.Play(SynthSfx.Kind.Rumble, 0.45f, 0.8f);
        }
        /// <summary>즉시 정리(황제가 사라질 때).</summary>
        public void Kill() { if (ambientSaved) { Dim(0f); ambientSaved = false; dimmed.Clear(); } if (cloud) { cloud.Part(0.4f); cloud = null; } if (Current == this) Current = null; Destroy(gameObject); }

        void Update()
        {
            if (UIState.Paused) return;
            float dt = Time.deltaTime; t += dt;
            // 구름 속 금빛 번개(전조)
            if (endT < 0f && t >= nextCloudBolt && cloud)
            {
                nextCloudBolt = t + UnityEngine.Random.Range(0.25f, 0.6f); cloud.Flash(UnityEngine.Random.Range(0.5f, 1f)); cloudGold.intensity = Mathf.Max(cloudGold.intensity, UnityEngine.Random.Range(4f, 8f));
                Vector3 c = cloud.transform.position + Vector3.down * 1.2f, d = UnityEngine.Random.insideUnitSphere; d.y *= 0.2f;
                LightningFx.Bolt(c + d * 5f, c - d * 4f + Vector3.down * UnityEngine.Random.Range(0.5f, 2f), 0.22f, false, 0, BoltGold, 0f);
                if (UnityEngine.Random.value < 0.35f) SynthSfx.Play(SynthSfx.Kind.Thunder, 0.3f, 0.7f);
            }
            cloudGold.intensity = Mathf.MoveTowards(cloudGold.intensity, 0f, dt * 22f); groundLight.intensity = Mathf.MoveTowards(groundLight.intensity, 0f, dt * 40f);
            // 삼지창 끝 전기
            chargeK = Mathf.MoveTowards(chargeK, chargeTo, dt * (chargeTo > chargeK ? 1.2f : 6f));
            Vector3 tp = tip != null ? tip() : center + Vector3.up * 3f; orb.position = tp; tipLight.transform.position = tp;
            float fl = 0.8f + 0.2f * Mathf.PerlinNoise(t * 25f, 1f), sz = chargeK * chargeSize * 0.75f * fl;
            orb.localScale = Vector3.one * sz; tipLight.intensity = chargeK * chargeSize * 7f * fl;
            mpb.SetColor("_Color", Color.Lerp(BoltGold, BoltWhite, 0.5f + 0.5f * Mathf.Sin(t * 30f)) * new Color(1f, 1f, 1f, 0.85f)); orbR.SetPropertyBlock(mpb);
            if (chargeK > 0.15f && t >= nextSpark)
            {
                nextSpark = t + 0.07f; Vector3 r = UnityEngine.Random.onUnitSphere * (0.8f + chargeSize * 0.6f);
                SparkBurst.Spawn(tp + r, -r, Mathf.RoundToInt(4 + 6 * chargeK * chargeSize), 4f, UnityEngine.Random.value < 0.5f ? SparkBurst.Gold : BoltWhite);
                if (UnityEngine.Random.value < 0.18f * chargeK) LightningFx.Bolt(tp + r * 1.6f, tp, 0.12f, false, 0, BoltGold, 0f);   // 주변에서 끝으로 모이는 잔번개
            }
            // 주변 어둡게
            dimK = Mathf.MoveTowards(dimK, dimTo, dt * (dimTo > dimK ? 1.4f : 0.6f)); Dim(dimK);
            // 별: 화면 섬광 + 충격파 고리
            if (flashK > 0f) { if (flash == null) MakeFlash(); flashK = Mathf.MoveTowards(flashK, 0f, dt * 1.6f); flash.color = new Color(1f, 0.95f, 0.7f, flashK * 0.85f); }
            if (waveT >= 0f) TickWave(dt);
            // 번개 자국
            for (int i = traces.Count - 1; i >= 0; i--)
            {
                var (l, born, life) = traces[i]; float age = t - born, k = 1f - age / life;
                if (k <= 0f) { if (l) Destroy(l.gameObject); traces.RemoveAt(i); continue; }
                float glow = age < 0.25f ? 1f : 0.35f + 0.25f * k * (0.7f + 0.3f * Mathf.PerlinNoise(age * 12f, i));
                Color c = Color.Lerp(BoltGold, BoltWhite, age < 0.15f ? 1f : 0f); c.a = glow * Mathf.Clamp01(k * 2f); l.startColor = l.endColor = c; l.widthMultiplier = Mathf.Lerp(0.18f, 0.6f, glow);
            }
            if (endT >= 0f && (endT += dt) >= EndDur && traces.Count == 0 && dimK <= 0f && flashK <= 0f) Destroy(gameObject);
        }
        void MakeFlash()
        {
            var cv = UI.UIFactory.MakeCanvas(transform, "OribeonFlash", 930); flashCanvas = cv.gameObject;
            flash = UI.UIFactory.Box(cv.transform, "Flash", new Color(1, 1, 1, 0)); UI.UIFactory.Stretch(flash.rectTransform); flash.raycastTarget = false;
        }
        void TickWave(float dt)
        {
            if (wave == null)
            {
                var g = new GameObject("Shockwave"); g.transform.SetParent(transform, false); g.transform.position = center + Vector3.up * 0.15f;
                wave = g.AddComponent<LineRenderer>(); wave.useWorldSpace = false; wave.loop = true; wave.positionCount = 72; wave.sharedMaterial = mat; wave.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            waveT += dt; float u = waveT / 0.9f; if (u >= 1f) { waveT = -1f; Destroy(wave.gameObject); wave = null; return; }
            float r = Mathf.Lerp(0.5f, EmperorDuckMath.PatternReach + 6f, 1f - (1f - u) * (1f - u));
            for (int i = 0; i < 72; i++) { float a = i / 72f * Mathf.PI * 2f; wave.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); }
            var c = Color.Lerp(BoltWhite, BoltGold, u); c.a = 1f - u; wave.startColor = wave.endColor = c; wave.widthMultiplier = Mathf.Lerp(1.4f, 0.2f, u);
        }
        /// <summary>주변 어둡게(환경광 · 해 · 다른 방향광을 k 만큼 줄임 — 끝나면 원래대로).</summary>
        void Dim(float k)
        {
            if (!ambientSaved)
            {
                if (k <= 0f) return; ambientSaved = true; ambientOrig = RenderSettings.ambientIntensity; ambientLightOrig = RenderSettings.ambientLight;
#if UNITY_2023_1_OR_NEWER
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) dimmed.Add((l, l.intensity));
#else
                foreach (var l in FindObjectsOfType<Light>()) if (l.type == LightType.Directional) dimmed.Add((l, l.intensity));
#endif
            }
            float m = 1f - 0.6f * k; RenderSettings.ambientIntensity = ambientOrig * m; RenderSettings.ambientLight = ambientLightOrig * m;
            foreach (var (l, o) in dimmed) if (l) l.intensity = o * m;
        }
        void OnDestroy() { if (ambientSaved) Dim(0f); if (cloud) cloud.Part(0.4f); if (Current == this) Current = null; }
    }
}
