using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MoominAction
{
    /// <summary>
    /// 황제오리 필살기 「끼룩으로 얼룩진 주둥이, 응당 마땅한 천벌을 내리노니라!」(EMP_KIRUK — 반드시 합 · 파란 코인 1) 컷신. 사용자 명세(타임라인 = EmperorDuckMath.KJ*):
    ///   0.0~0.8  천벌의 전조 — 민미 머리 위 먹구름이 급격히 생김, 화면이 어두워지고 구름 속 번개가 불규칙하게 점멸
    ///   0.8~1.5  거대한 오리 부리 — 구름에서 천천히 나오다 쾅! 민미를 못처럼 박음(움직일 수 없음 · 맞는 동작)
    ///   1.5~5.5  연속 낙뢰 — 7줄기(≥5), 줄기마다 박자·낙하 지점이 다름(KirukBoltTimes/Offset) · 노란 큰 불티 · 섬광 · 효과음. 줄기마다 따로 한 번씩만 피해(boltDone)
    ///   5.5~6.5  먹구름이 걷히고 햇빛 — 하늘에 금빛 후광 고리(사용자 참고 영상) + 햇살 기둥
    ///   6.5~8.0  황제오리 강림 — 빛의 한가운데, 거대하게 빛나는 모습으로 번개 삼지창을 치켜듦(사용자 참고 그림 2)
    ///   8.0~9.0  천벌의 종결 — 내리꽂으며 꿰뚫음(8.35초) → 금빛 기둥 · 화면 하얗게 · 흔들림 · 진동 폭발 + 감전(최종 1번)
    ///   9.0~     카메라·조작 복구 + 민미 경직(KJStagger)
    /// 민미 체력은 반드시 1 남음(KirukBoltDamage/KirukFinalDamage · LoseHealth). 감전은 낙뢰마다가 아니라 마지막에 한 번(3/2).
    /// 시작 조건: 합 판정이 끝난 뒤 황제가 이겼을 때만(EmperorDuck.OnClashEnded · 강제 합 기권) — 민미가 이기면 이 컷신은 아예 시작하지 않음.
    /// 컷신 동안: 입력 잠금 · 두 캐릭터 InClash · 황제 스킬 Held · 연출 카메라(황제는 늘 민미의 같은 쪽 — 위치 관계 유지) · 화면 띠(사선 레터박스)·색.
    /// 중간에 황제가 사라져도 OnDisable 이 반드시 복구(Restore).
    /// </summary>
    public class EmperorJudgment : MonoBehaviour
    {
        public static bool Running { get; private set; }
        static Material billMat, billDark, billDot, tridentMat, auraMat, lineMat;

        public static void Play(EmperorDuck emp, CharacterStats target, AttackContext ctx)
        {
            if (Running || emp == null || target == null || !target.IsAlive) return;
            var j = emp.GetComponent<EmperorJudgment>(); if (j == null) j = emp.gameObject.AddComponent<EmperorJudgment>();
            j.StartCoroutine(j.Run(emp, target, ctx));
        }

        // ── 복구할 상태(어떤 경우에도 Restore 가 되돌림)
        EmperorDuck emp; CharacterStats target, me; SkillExecutor exec; UnityEngine.AI.NavMeshAgent agent; bool agentOn, active;
        Transform pVis, bill, trident, aura; Vector3 visScale, empScale, empHome; StormCloudFx cloud; SunbeamFx sun; Halo halo; Overlay overlay;

        void OnDisable() { if (active) Restore(); }
        void OnDestroy() { if (overlay != null) overlay.Kill(); }
        /// <summary>컷신이 끝난 뒤에도 화면 띠·후광이 걷히는 동안 굴림.</summary>
        void Update()
        {
            if (active) return;
            if (overlay != null && !overlay.Tick(Time.unscaledDeltaTime)) overlay = null;
            if (halo != null && !halo.Tick(Time.deltaTime, target ? target.transform.position : Vector3.zero)) halo = null;
        }

        IEnumerator Run(EmperorDuck e, CharacterStats tgt, AttackContext ctx)
        {
            Running = active = true; emp = e; target = tgt;
            me = emp.GetComponent<CharacterStats>(); exec = emp.GetComponent<SkillExecutor>(); agent = emp.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var pc = target.GetComponent<PlayerController>(); Animator pAnim = pc != null && pc.animator ? pc.animator : target.GetComponentInChildren<Animator>();
            pVis = pAnim != null ? pAnim.transform : null; visScale = pVis ? pVis.localScale : Vector3.one; empScale = emp.transform.localScale; empHome = emp.transform.position;
            InputAdapter.Locked = true; target.InClash = true; if (me) me.InClash = true; if (exec) exec.Held = true;
            agentOn = agent != null && agent.enabled;

            Vector3 P = target.transform.position, toE = emp.transform.position - P; toE.y = 0; toE = toE.sqrMagnitude > 0.01f ? toE.normalized : -target.transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, toE);
            Vector3 land = P + toE * 3.0f; land.y = emp.transform.position.y;
            Vector3 hover = P + toE * 5.2f + Vector3.up * 4.6f, highSky = hover + Vector3.up * 9f, strikeAt = P + toE * 2.3f; strikeAt.y = land.y;
            Vector3 nail = P + Vector3.up * 2.9f, billFrom = P + Vector3.up * 8.2f;
            const float Giant = 2.4f;
            int seed = Random.Range(0, 100000), n = EmperorDuckMath.KirukBolts;
            float[] boltT = EmperorDuckMath.KirukBoltTimes(n, seed); var boltDone = new bool[n];
            float hp0 = target.currentHealth, chunk = EmperorDuckMath.KirukBoltDamage(hp0, n, EmperorDuckMath.KirukBoltShare);
            bool beakIn = false, beakHit = false, shotB = false, sunOn = false, descend = false, strike = false, impact = false;

            // 0.0 천벌의 전조
            overlay = Overlay.Make(); overlay.Bars(true); overlay.Tint(new Color(0.03f, 0.02f, 0.08f, 0.42f), 0.8f);
            ThirdPersonCamera.Cinematic(P - toE * 4.2f + side * 1.8f + Vector3.up * 1.1f, P + Vector3.up * 6f, 4f);   // 민미 뒤 낮은 곳에서 구름을 올려다봄
            Quests.AnnounceNow("끼룩으로 얼룩진 주둥이,", "응당 마땅한 천벌을 내리노니라!"); Toast.Show("황제오리: 끼룩으로 얼룩진 주둥이… 천벌을 받으라오리!!");
            cloud = StormCloudFx.Spawn(P + Vector3.up * 9f, 3.6f, goldHalo: true); SynthSfx.Play(SynthSfx.Kind.Rumble, 0.9f);
            PlayAnim(pAnim, "Hit");

            float T = 0f, nextFlicker = 0.1f;
            while (T < EmperorDuckMath.KJEnd)
            {
                yield return null;
                if (UIState.Paused) continue;
                float dt = Time.deltaTime; T += dt; overlay.Tick(Time.unscaledDeltaTime);
                if (halo != null) halo.Tick(dt, target.transform.position);
                if (T < EmperorDuckMath.KJSun && T >= nextFlicker) { nextFlicker = T + Random.Range(0.12f, 0.45f); cloud.Flash(Random.Range(0.35f, 0.9f)); }   // 구름 속 불규칙 점멸

                // 0.8~1.5 거대한 오리 부리
                if (!beakIn && T >= EmperorDuckMath.KJBeak) { beakIn = true; bill = MakeBill(); bill.position = billFrom; cloud.Flash(1f); SynthSfx.Play(SynthSfx.Kind.Rumble, 0.6f, 0.8f); }
                if (beakIn && !beakHit)
                {
                    float u = Mathf.Clamp01((T - EmperorDuckMath.KJBeak) / (EmperorDuckMath.KJBeakImpact - EmperorDuckMath.KJBeak));
                    float w = (u - 0.7f) / 0.3f, e2 = u < 0.7f ? u / 0.7f * 0.25f : 0.25f + 0.75f * w * w;   // 천천히 나오다가(25%) 쾅
                    bill.position = Vector3.Lerp(billFrom, nail, e2);
                }
                if (beakIn && !beakHit && T >= EmperorDuckMath.KJBeakImpact)
                {
                    beakHit = true; bill.position = nail;
                    ThirdPersonCamera.Shake(0.4f, 0.5f); HitStop.Do(0.12f, 0.05f); SynthSfx.Play(SynthSfx.Kind.Slam, 1f); overlay.Flash(new Color(1f, 0.75f, 0.4f), 0.45f);
                    SparkBurst.Spawn(P + Vector3.up * 1.6f, Vector3.up, 70, 9f, new Color(1f, 0.6f, 0.15f)); SparkBurst.Spawn(P + Vector3.up * 0.1f, Vector3.up, 50, 7f, SparkBurst.Gold);
                    ClashFlash.Spawn(P + Vector3.up * 1.5f, new Color(1f, 0.7f, 0.3f), 9f, 7f, 0.2f);
                    if (pVis) pVis.localScale = new Vector3(visScale.x * 1.12f, visScale.y * 0.8f, visScale.z * 1.12f);   // 꾹 눌려 움직일 수 없음
                    PlayAnim(pAnim, "Hit"); Toast.Show("민미: 꾸엑?!");
                }

                // 1.5~5.5 연속 낙뢰 — 줄기마다 따로(한 번씩만)
                if (!shotB && T >= EmperorDuckMath.KJBolts) { shotB = true; cloud.Rays(target.transform, true); ThirdPersonCamera.Cinematic(P + side * 6.2f - toE * 0.8f + Vector3.up * 2.6f, P + Vector3.up * 2.2f, 4f); }
                for (int k = 0; k < n; k++)
                {
                    if (boltDone[k] || T < boltT[k]) continue;
                    boltDone[k] = true;
                    var off = EmperorDuckMath.KirukBoltOffset(k, n, seed);
                    Vector3 hitAt = target.transform.position + side * off.x + toE * off.z + Vector3.up * 1.0f;
                    bool direct = off.x == 0f && off.z == 0f;
                    LightningFx.Bolt(cloud.HaloPoint(k * 2.3f + Random.value), hitAt, direct ? 0.85f : 0.6f, k % 2 == 0, 0, SparkBurst.Yellow, direct ? 0.26f : 0.16f);
                    LightningFx.Bolt(cloud.HaloPoint(k * 2.3f + 3.1f), hitAt + Vector3.up * 0.4f, 0.35f, false, 0, null, 0f);
                    SparkBurst.Spawn(hitAt, Vector3.up, direct ? 130 : 90, direct ? 12f : 9f, SparkBurst.Yellow); SparkBurst.Spawn(hitAt, Vector3.up, 40, 6f, Color.white);
                    ClashFlash.Spawn(hitAt, new Color(1f, 0.92f, 0.45f), 10f, 9f, 0.12f); cloud.Flash(1f);
                    overlay.Flash(new Color(1f, 0.95f, 0.7f), direct ? 0.55f : 0.35f); SynthSfx.Play(SynthSfx.Kind.Thunder, direct ? 1f : 0.75f, Random.Range(0.9f, 1.15f));
                    float amt = Mathf.Min(chunk, target.currentHealth - 1f); if (amt > 0f) target.LoseHealth(amt, "천벌 벼락");
                    PlayAnim(pAnim, "Hit"); if (bill) bill.position = nail + Random.insideUnitSphere * 0.06f;
                }

                // 5.5~6.5 먹구름이 걷히고 햇빛 · 후광 고리
                if (!sunOn && T >= EmperorDuckMath.KJSun)
                {
                    sunOn = true; cloud.Rays(null, false); cloud.Part(1.0f); sun = SunbeamFx.Spawn(P, 2.4f);
                    halo = Halo.Make(hover + Vector3.up * 7.5f, 5.5f); overlay.Tint(new Color(1f, 0.82f, 0.4f, 0.16f), 1.0f); SynthSfx.Play(SynthSfx.Kind.Shine, 0.9f);
                    ThirdPersonCamera.Cinematic(P - toE * 6.5f + side * 2.4f + Vector3.up * 0.9f, (P + hover) * 0.5f + Vector3.up * 3.2f, 2.2f);   // 민미 뒤 아래에서 하늘의 빛을 올려다봄(황제 자리 = 민미 앞쪽 그대로)
                }
                if (sunOn && bill)
                {
                    float u = Mathf.Clamp01((T - EmperorDuckMath.KJSun) / 0.45f); bill.position = Vector3.Lerp(nail, billFrom + Vector3.up * 3f, u);
                    if (u >= 1f) { Destroy(bill.gameObject); bill = null; if (pVis) pVis.localScale = visScale; }
                }

                // 6.5~8.0 황제오리 강림(거대하게 빛나는 모습 + 번개 삼지창)
                if (!descend && T >= EmperorDuckMath.KJDescend)
                {
                    descend = true; if (agentOn) agent.enabled = false;
                    emp.transform.SetPositionAndRotation(highSky, Quaternion.LookRotation(-toE)); emp.Play("Windup");
                    trident = MakeTrident(emp.transform); trident.localScale = Vector3.zero; aura = MakeAura(emp.transform);
                    halo.Beams(true); SynthSfx.Play(SynthSfx.Kind.Shine, 1f, 1.25f);
                    Toast.Show("황제오리: 뇌황의 이름으로 —");
                }
                if (descend && !strike)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((T - EmperorDuckMath.KJDescend) / 1.1f));
                    emp.transform.position = Vector3.Lerp(highSky, hover, u) + Vector3.up * Mathf.Sin(T * 2.2f) * 0.12f;
                    emp.transform.localScale = empScale * Mathf.Lerp(Giant * 0.6f, Giant, u); trident.localScale = Vector3.one * u;
                    aura.localScale = Vector3.one * (3.2f + 0.15f * Mathf.Sin(T * 5f));
                    if (Random.value < dt * 20f) SparkBurst.Spawn(emp.transform.position + Random.insideUnitSphere * 3f + Vector3.up * 3f, Vector3.down, 2, 1f, SparkBurst.Gold);
                }

                // 8.0~9.0 천벌의 종결 — 내리꽂아 꿰뚫음
                if (!strike && T >= EmperorDuckMath.KJStrike)
                {
                    strike = true; emp.Play("Attack1"); Toast.Show("황제오리: 꿰뚫어라오리!!!");
                    ThirdPersonCamera.Cinematic(P + side * 5.5f - toE * 1.2f + Vector3.up * 2.4f, P + toE * 1.4f + Vector3.up * 1.8f, 5f);
                }
                if (strike && !impact)
                {
                    float u = Mathf.Clamp01((T - EmperorDuckMath.KJStrike) / (EmperorDuckMath.KJStrikeImpact - EmperorDuckMath.KJStrike)); u *= u;
                    emp.transform.position = Vector3.Lerp(hover, strikeAt, u); emp.transform.localScale = empScale * Mathf.Lerp(Giant, 1.35f, u);
                    trident.localPosition = Vector3.Lerp(TridentHold, TridentHold + Vector3.forward * 1.6f, u);
                }
                if (strike && !impact && T >= EmperorDuckMath.KJStrikeImpact) { impact = true; Final(ctx, P, toE); }
                if (impact) aura.localScale = Vector3.one * Mathf.MoveTowards(aura.localScale.x, 0f, dt * 6f);
            }

            // 9.0~ 복구 + 경직
            Restore();
            if (target != null && target.IsAlive && target.TryGetComponent<CombatManager>(out var cm)) cm.Stagger(EmperorDuckMath.KJStagger);
            if (pAnim) PlayAnim(pAnim, "Hit");
        }

        /// <summary>최종 타격(한 번): 진동 + 진동 폭발 + 감전(최종 1번), 체력 1 남김.</summary>
        void Final(AttackContext ctx, Vector3 P, Vector3 toE)
        {
            Vector3 at = target.transform.position + Vector3.up * 1.0f;
            var se = target.GetComponent<StatusEffectManager>(); if (se == null) se = target.gameObject.AddComponent<StatusEffectManager>();
            se.Apply(StatusType.Tremor, new StatusAmount(5, 2)); if (ctx != null) se.TryTremorBurst(ctx, out _);
            se.Apply(StatusType.Shock, new StatusAmount(3, 2));
            float fin = EmperorDuckMath.KirukFinalDamage(target.currentHealth); if (fin > 0f) target.LoseHealth(fin, "천벌 — 뇌황의 삼지창");
            SparkBurst.Spawn(at, Vector3.up, 160, 14f, SparkBurst.Gold); SparkBurst.Spawn(at, -toE + Vector3.up * 0.3f, 100, 15f, SparkBurst.Yellow); SparkBurst.Spawn(at, Vector3.up, 60, 8f, Color.white);
            ClashFlash.Spawn(at, new Color(1f, 0.92f, 0.55f), 20f, 14f, 0.5f); HitStop.Do(0.4f, 0.12f); ThirdPersonCamera.Shake(0.55f, 0.8f);
            LightningFx.Bolt(halo != null ? halo.Center : at + Vector3.up * 18f, target.transform.position, 1.4f, true, 80, SparkBurst.Gold, 0.3f);   // 후광에서 내리꽂는 금빛 기둥
            overlay.Flash(Color.white, 0.95f); SynthSfx.Play(SynthSfx.Kind.Pierce, 1f); SynthSfx.Play(SynthSfx.Kind.Thunder, 0.9f, 0.8f);
            if (halo != null) halo.Burst();
            Quests.AnnounceNow("천벌", "민미의 체력이 1 남았다… (진동 폭발 · 감전)");
        }

        /// <summary>모든 것을 원래대로(컷신이 끝났을 때 · 중간에 끊겼을 때 공용).</summary>
        void Restore()
        {
            if (!active) return; active = false;
            if (bill) Destroy(bill.gameObject); if (trident) Destroy(trident.gameObject); if (aura) Destroy(aura.gameObject);
            if (cloud) cloud.Part(0.4f); if (sun) sun.Fade(); if (halo != null) halo.Fade(); if (overlay != null) overlay.End();
            if (pVis) pVis.localScale = visScale;
            if (emp)
            {
                emp.transform.localScale = empScale;
                Vector3 back = empHome; if (target) { Vector3 toE = empHome - target.transform.position; toE.y = 0; if (toE.sqrMagnitude > 0.01f) back = target.transform.position + toE.normalized * 3.0f; back.y = empHome.y; }
                emp.transform.position = back; if (target) { Vector3 f = target.transform.position - back; f.y = 0; if (f.sqrMagnitude > 0.01f) emp.transform.rotation = Quaternion.LookRotation(f); }
                if (agentOn && agent) { agent.enabled = true; agent.Warp(back); }
            }
            if (target) target.InClash = false; if (me) me.InClash = false; if (exec) exec.Held = false;
            InputAdapter.Locked = false; ThirdPersonCamera.EndCinematic(); Running = false;
        }

        static void PlayAnim(Animator a, string st) { if (a != null && a.runtimeAnimatorController != null && a.HasState(0, Animator.StringToHash(st))) a.CrossFadeInFixedTime(st, 0.05f); }

        static Material Mat(ref Material m, Color c, bool unlit)
        {
            if (m == null) { m = new Material(Shader.Find(unlit ? "Sprites/Default" : "Standard")) { color = c }; if (!unlit) m.SetFloat("_Glossiness", 0.55f); }
            return m;
        }
        static Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material m)
        {
            var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler); g.GetComponent<Renderer>().sharedMaterial = m;
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
        }

        /// <summary>거대 오리 부리(아래를 향함): 주황 윗부리 + 조금 짙은 아랫부리 + 콧구멍. 원점 = 부리 가운데, 끝은 원점 아래 2.4m.</summary>
        static Transform MakeBill()
        {
            var root = new GameObject("GiantBill").transform;
            var up = Mat(ref billMat, new Color(1f, 0.58f, 0.12f), false); var dn = Mat(ref billDark, new Color(0.88f, 0.42f, 0.08f), false);
            Part(root, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.18f), new Vector3(2.2f, 5f, 1.0f), Vector3.zero, up);
            Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.25f, -0.32f), new Vector3(1.9f, 4.4f, 0.7f), Vector3.zero, dn);
            var dot = Mat(ref billDot, new Color(0.25f, 0.12f, 0.05f), false);
            Part(root, PrimitiveType.Sphere, new Vector3(-0.35f, 1.4f, 0.62f), new Vector3(0.22f, 0.4f, 0.12f), Vector3.zero, dot);
            Part(root, PrimitiveType.Sphere, new Vector3(0.35f, 1.4f, 0.62f), new Vector3(0.22f, 0.4f, 0.12f), Vector3.zero, dot);
            return root;
        }

        static readonly Vector3 TridentHold = new Vector3(0.6f, 1.9f, 0.5f);
        /// <summary>빛나는 거대 번개 삼지창(황제 손 앞, 앞 = 황제 정면, 살짝 아래로 겨눔): 자루 + 가로대 + 날 셋(번개 꺾임) + 점광원.</summary>
        static Transform MakeTrident(Transform owner)
        {
            var root = new GameObject("ThunderTrident").transform; root.SetParent(owner, false); root.localPosition = TridentHold; root.localRotation = Quaternion.Euler(18f, 0f, 0f);
            var m = Mat(ref tridentMat, new Color(1f, 0.93f, 0.5f), true);
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.4f), new Vector3(0.16f, 2.2f, 0.16f), new Vector3(90f, 0f, 0f), m);
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0f, 2.6f), new Vector3(1.5f, 0.16f, 0.2f), Vector3.zero, m);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.68f, len = i == 0 ? 1.7f : 1.25f;
                Part(root, PrimitiveType.Cube, new Vector3(x, 0f, 2.6f + len * 0.5f), new Vector3(0.14f, 0.14f, len), new Vector3(0f, i * -4f, 0f), m);
                Part(root, PrimitiveType.Cube, new Vector3(x + 0.08f, 0f, 2.6f + len + 0.2f), new Vector3(0.12f, 0.12f, 0.5f), new Vector3(0f, 28f, 0f), m);   // 번개 꺾임 끝
            }
            var l = new GameObject("TridentLight").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0f, 0f, 2.6f);
            l.type = LightType.Point; l.color = new Color(1f, 0.9f, 0.5f); l.range = 12f; l.intensity = 7f;
            return root;
        }

        /// <summary>강림한 황제를 감싸는 빛(사용자 참고 그림 2: 빛나는 거대한 모습) — 반투명 금빛 구 + 점광원.</summary>
        static Transform MakeAura(Transform owner)
        {
            var root = new GameObject("RadiantAura").transform; root.SetParent(owner, false); root.localPosition = Vector3.up * 1.4f;
            var m = Mat(ref auraMat, new Color(1f, 0.9f, 0.55f, 0.2f), true);
            Part(root, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.9f, Vector3.zero, m);
            var l = new GameObject("AuraLight").AddComponent<Light>(); l.transform.SetParent(root, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.88f, 0.55f); l.range = 16f; l.intensity = 6f;
            return root;
        }

        /// <summary>하늘의 금빛 후광 고리(사용자 참고 영상: 고리 + 거기서 대상으로 모이는 빛줄기 + 사방으로 뻗는 햇살).</summary>
        class Halo
        {
            GameObject go; LineRenderer ring, ringSoft; readonly List<LineRenderer> beams = new(), sunRays = new(); float t, k, fade = -1f, burst; bool beamsOn;
            public Vector3 Center => go ? go.transform.position : Vector3.zero; float radius;

            public static Halo Make(Vector3 center, float radius)
            {
                if (lineMat == null) lineMat = new Material(Shader.Find("Sprites/Default"));
                var h = new Halo { go = new GameObject("JudgmentHalo"), radius = radius }; h.go.transform.position = center;
                h.ring = Ring(h.go.transform, radius, 0.35f, new Color(1f, 0.88f, 0.45f, 1f)); h.ringSoft = Ring(h.go.transform, radius * 1.06f, 1.2f, new Color(1f, 0.8f, 0.4f, 0.28f));
                for (int i = 0; i < 18; i++) h.beams.Add(Line(h.go.transform, new Color(1f, 0.92f, 0.55f, 0.9f), new Color(1f, 0.97f, 0.8f, 0.25f)));
                for (int i = 0; i < 24; i++) h.sunRays.Add(Line(h.go.transform, new Color(1f, 0.85f, 0.45f, 0.5f), new Color(1f, 0.85f, 0.45f, 0f)));
                return h;
            }
            static LineRenderer Ring(Transform p, float r, float w, Color c)
            {
                var l = Line(p, c, c); l.useWorldSpace = false; l.loop = true; l.positionCount = 72; l.widthMultiplier = w;
                for (int i = 0; i < 72; i++) { float a = i / 72f * Mathf.PI * 2f; l.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); }
                return l;
            }
            static LineRenderer Line(Transform p, Color a, Color b)
            {
                var g = new GameObject("Line"); g.transform.SetParent(p, false); var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = lineMat; l.positionCount = 2;
                l.startColor = a; l.endColor = b; l.widthMultiplier = 0f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l;
            }
            public void Beams(bool on) { beamsOn = on; }
            public void Burst() { burst = 1f; }
            public void Fade() { if (fade < 0f) fade = 0f; }

            public bool Tick(float dt, Vector3 target)
            {
                if (!go) return false; t += dt; k = Mathf.MoveTowards(k, 1f, dt * 1.6f); burst = Mathf.MoveTowards(burst, 0f, dt * 1.5f);
                float f = fade >= 0f ? 1f - Mathf.Clamp01((fade += dt) / 0.6f) : 1f, s = k * f;
                go.transform.Rotate(0f, 30f * dt, 0f);
                ring.widthMultiplier = 0.35f * s * (1f + burst); ringSoft.widthMultiplier = 1.2f * s * (1f + 2f * burst);
                for (int i = 0; i < beams.Count; i++)
                {
                    var l = beams[i]; float a = i / (float)beams.Count * Mathf.PI * 2f + t * 0.5f;
                    l.SetPosition(0, Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius); l.SetPosition(1, target + Vector3.up * 1.0f);
                    l.widthMultiplier = beamsOn ? (0.06f + 0.1f * Mathf.PerlinNoise(t * 8f, i)) * s * (1f + 3f * burst) : 0f;
                }
                for (int i = 0; i < sunRays.Count; i++)
                {
                    var l = sunRays[i]; float a = i / (float)sunRays.Count * Mathf.PI * 2f - t * 0.15f; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(i * 1.7f) * 0.25f, Mathf.Sin(a));
                    l.SetPosition(0, Center + d * radius * 0.4f); l.SetPosition(1, Center + d * radius * (3.2f + Mathf.PerlinNoise(t * 1.5f, i) * 1.5f));
                    l.widthMultiplier = (0.25f + 0.35f * Mathf.PerlinNoise(t * 2f, i + 9f)) * s * (1f + burst);
                }
                if (fade >= 0.6f) { Object.Destroy(go); return false; }
                return true;
            }
        }

        /// <summary>화면 연출(사용자 참고 영상): 사선 레터박스 띠 · 화면 색(어둠 → 금빛) · 번쩍임(흰빛).</summary>
        class Overlay
        {
            GameObject go; RectTransform top, bottom; Image tint, flash; Color tintFrom, tintTo; float tintT = 1f, tintDur = 1f, barK, barTo; bool ending;

            public static Overlay Make()
            {
                var o = new Overlay(); var canvas = UI.UIFactory.MakeCanvas(null, "JudgmentOverlay", 940); o.go = canvas.gameObject;
                var root = (RectTransform)canvas.transform;
                o.tint = UI.UIFactory.Box(root, "Tint", new Color(0, 0, 0, 0)); UI.UIFactory.Stretch(o.tint.rectTransform);
                o.top = Bar(root, true); o.bottom = Bar(root, false);
                o.flash = UI.UIFactory.Box(root, "Flash", new Color(1, 1, 1, 0)); UI.UIFactory.Stretch(o.flash.rectTransform);
                o.tintFrom = o.tintTo = new Color(0, 0, 0, 0); return o;
            }
            static RectTransform Bar(RectTransform root, bool top)
            {
                var im = UI.UIFactory.Box(root, top ? "BarTop" : "BarBottom", Color.black); var r = im.rectTransform;
                UI.UIFactory.Set(r, new Vector2(.5f, top ? 1f : 0f), new Vector2(.5f, top ? 1f : 0f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(3200f, 260f));
                r.localRotation = Quaternion.Euler(0f, 0f, -7f); return r;
            }
            public void Bars(bool on) { barTo = on ? 1f : 0f; }
            public void Tint(Color c, float seconds) { tintFrom = tint.color; tintTo = c; tintT = 0f; tintDur = Mathf.Max(0.05f, seconds); }
            public void Flash(Color c, float a) { c.a = Mathf.Max(flash.color.a, a); flash.color = c; }
            public void End() { ending = true; Bars(false); Tint(new Color(0, 0, 0, 0), 0.5f); }
            public void Kill() { if (go) Object.Destroy(go); }

            public bool Tick(float dt)
            {
                if (!go) return false;
                barK = Mathf.MoveTowards(barK, barTo, dt * 3f); float e = barK * barK * (3f - 2f * barK);
                top.anchoredPosition = new Vector2(0f, Mathf.Lerp(150f, 20f, e)); bottom.anchoredPosition = new Vector2(0f, Mathf.Lerp(-150f, -20f, e));
                tintT += dt; tint.color = Color.Lerp(tintFrom, tintTo, Mathf.Clamp01(tintT / tintDur));
                var fc = flash.color; fc.a = Mathf.MoveTowards(fc.a, 0f, dt * 2.2f); flash.color = fc;
                if (ending && barK <= 0f && tintT >= tintDur && fc.a <= 0f) { Object.Destroy(go); return false; }
                return true;
            }
        }
    }
}
