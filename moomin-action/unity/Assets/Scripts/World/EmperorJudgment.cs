using System.Collections;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 황제오리 「끼룩으로 얼룩진 주댕이, 응당 마땅한 천벌을 내리노니라!」(EMP_KIRUK — 반드시 합, 파란 코인) 를 맞았을 때의 컷신(사용자 지정 연출):
    ///  ① 민미 머리 위에 먹구름(금 고리) → ② 구름에서 엄청난 오리 부리가 내려와 민미를 못처럼 박음(민미는 못 움직이고 맞는 동작)
    ///  ③ 우르르쾅쾅 — 4초 동안 고리에서 민미에게 벼락 7줄기(노란 불티 크게, 고리에서 모이는 금빛 살)
    ///  ④ 먹구름이 걷히고 햇빛 기둥 → 그 가운데로 황제오리가 내려와 빛나는 거대 번개 삼지창으로 꿰뚫음(진동 폭발 + 감전)
    ///  → 민미 체력은 반드시 1 남음(EmperorDuckMath.KirukBoltDamage/KirukFinalDamage, LoseHealth 라 회피·방어·무적 무관).
    /// 컷신 동안: 입력 잠금(InputAdapter.Locked) · 두 캐릭터 InClash · 황제 스킬 Held · 연출 카메라(ThirdPersonCamera.Cinematic). 일시 정지면 같이 멈춤.
    /// </summary>
    public class EmperorJudgment : MonoBehaviour
    {
        public static bool Running { get; private set; }
        static Material billMat, billDark, billDot, tridentMat;

        /// <summary>emp = 황제(이 컴포넌트를 단 쪽), target = 민미, ctx = 천벌 코인(진동 폭발용).</summary>
        public static void Play(EmperorDuck emp, CharacterStats target, AttackContext ctx)
        {
            if (Running || emp == null || target == null || !target.IsAlive) return;
            var j = emp.GetComponent<EmperorJudgment>(); if (j == null) j = emp.gameObject.AddComponent<EmperorJudgment>();
            j.StartCoroutine(j.Run(emp, target, ctx));
        }

        static IEnumerator Wait(float seconds) { float t = 0f; while (t < seconds) { if (!UIState.Paused) t += Time.deltaTime; yield return null; } }

        IEnumerator Run(EmperorDuck emp, CharacterStats target, AttackContext ctx)
        {
            Running = true;
            var me = emp.GetComponent<CharacterStats>(); var exec = emp.GetComponent<SkillExecutor>(); var agent = emp.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var pc = target.GetComponent<PlayerController>(); Animator pAnim = pc != null && pc.animator ? pc.animator : target.GetComponentInChildren<Animator>();
            Transform pVis = pAnim != null ? pAnim.transform : null; Vector3 visScale = pVis ? pVis.localScale : Vector3.one;
            InputAdapter.Locked = true; target.InClash = true; me.InClash = true; if (exec) exec.Held = true;
            Vector3 P = target.transform.position, toE = emp.transform.position - P; toE.y = 0; toE = toE.sqrMagnitude > 0.01f ? toE.normalized : -target.transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, toE);
            ThirdPersonCamera.Cinematic(P - toE * 3.5f + side * 5.5f + Vector3.up * 3.2f, P + Vector3.up * 3.4f, 3f);
            Quests.AnnounceNow("끼룩으로 얼룩진 주댕이,", "응당 마땅한 천벌을 내리노니라!"); Toast.Show("황제오리: 끼룩으로 얼룩진 주댕이… 천벌을 받으라오리!!");
            PlayAnim(pAnim, "Hit");

            // ① 먹구름
            var cloud = StormCloudFx.Spawn(P + Vector3.up * 9f, 3.4f, goldHalo: true);
            yield return Wait(0.9f);

            // ② 거대 오리 부리가 내려와 못처럼 박음
            var bill = MakeBill(); Vector3 nail = P + Vector3.up * 2.9f, from = P + Vector3.up * 9.5f;
            bill.position = from; cloud.Flash(1f);
            for (float t = 0f; t < 0.28f;) { if (!UIState.Paused) t += Time.deltaTime; float u = Mathf.Clamp01(t / 0.28f); bill.position = Vector3.Lerp(from, nail, u * u); yield return null; }
            bill.position = nail; ThirdPersonCamera.Shake(0.35f, 0.5f); HitStop.Do(0.12f, 0.05f);
            SparkBurst.Spawn(P + Vector3.up * 1.6f, Vector3.up, 70, 9f, new Color(1f, 0.6f, 0.15f)); SparkBurst.Spawn(P + Vector3.up * 0.1f, Vector3.up, 50, 7f, SparkBurst.Gold);
            ClashFlash.Spawn(P + Vector3.up * 1.5f, new Color(1f, 0.7f, 0.3f), 9f, 7f, 0.2f);
            if (pVis) pVis.localScale = new Vector3(visScale.x * 1.12f, visScale.y * 0.8f, visScale.z * 1.12f);   // 꾹 눌림
            PlayAnim(pAnim, "Hit"); Toast.Show("민미: 꾸엑?!");
            yield return Wait(0.45f);

            // ③ 4초 벼락(고리 → 민미)
            cloud.Rays(target.transform, true);
            float hp0 = target.currentHealth, chunk = EmperorDuckMath.KirukBoltDamage(hp0, EmperorDuckMath.KirukBolts, EmperorDuckMath.KirukBoltShare);
            for (int k = 0; k < EmperorDuckMath.KirukBolts; k++)
            {
                if (!target.IsAlive) break;
                Vector3 hitAt = target.transform.position + Vector3.up * 1.0f;
                LightningFx.Bolt(cloud.HaloPoint(k * 2.3f + Random.value), hitAt, 0.75f, k % 2 == 0, 0, SparkBurst.Yellow, 0.22f);
                LightningFx.Bolt(cloud.HaloPoint(k * 2.3f + 3.1f), hitAt + Vector3.up * 0.4f, 0.4f, false, 0, null, 0f);
                SparkBurst.Spawn(hitAt, Vector3.up, 110, 11f, SparkBurst.Yellow); SparkBurst.Spawn(hitAt, Vector3.up, 40, 6f, Color.white);
                ClashFlash.Spawn(hitAt, new Color(1f, 0.92f, 0.45f), 10f, 9f, 0.12f); cloud.Flash(1f);
                float amt = Mathf.Min(chunk, target.currentHealth - 1f); if (amt > 0f) target.LoseHealth(amt, "천벌 벼락");
                PlayAnim(pAnim, "Hit"); bill.position = nail + Random.insideUnitSphere * 0.06f;
                yield return Wait(4f / EmperorDuckMath.KirukBolts);
            }

            // ④ 먹구름이 걷히고 햇빛 — 황제오리가 내려와 번개 삼지창으로 꿰뚫음
            cloud.Rays(null, false); cloud.Part(1.2f); var sun = SunbeamFx.Spawn(P, 2.4f);
            for (float t = 0f; t < 0.45f;) { if (!UIState.Paused) t += Time.deltaTime; bill.position = Vector3.Lerp(nail, from + Vector3.up * 3f, Mathf.Clamp01(t / 0.45f)); yield return null; }
            Destroy(bill.gameObject); if (pVis) pVis.localScale = visScale;
            bool agentOn = agent != null && agent.enabled; if (agentOn) agent.enabled = false;
            Vector3 land = P + toE * 3.0f; land.y = emp.transform.position.y; Vector3 sky = land + Vector3.up * 7f;
            emp.transform.rotation = Quaternion.LookRotation(-toE); emp.Play("Windup");
            var trident = MakeTrident(emp.transform); trident.localScale = Vector3.zero;
            ThirdPersonCamera.Cinematic(P + side * 6.5f + toE * 1.5f + Vector3.up * 2.6f, (P + land) * 0.5f + Vector3.up * 2.2f, 3.5f);
            for (float t = 0f; t < 0.9f;)
            {
                if (!UIState.Paused) t += Time.deltaTime; float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.9f));
                emp.transform.position = Vector3.Lerp(sky, land, u); trident.localScale = Vector3.one * u; yield return null;
            }
            Toast.Show("황제오리: 뇌황의 이름으로 — 꿰뚫어라오리!!!"); SparkBurst.Spawn(trident.position, Vector3.up, 60, 6f, SparkBurst.Gold);
            yield return Wait(0.35f);
            emp.Play("Attack1");
            Vector3 hold = trident.localPosition, stab = hold + Vector3.forward * 2.4f;
            for (float t = 0f; t < 0.18f;) { if (!UIState.Paused) t += Time.deltaTime; trident.localPosition = Vector3.Lerp(hold, stab, Mathf.Clamp01(t / 0.18f)); yield return null; }
            // 꿰뚫음: 진동 폭발 + 감전, 체력 1
            Vector3 at = target.transform.position + Vector3.up * 1.0f;
            var se = target.GetComponent<StatusEffectManager>(); if (se == null) se = target.gameObject.AddComponent<StatusEffectManager>();
            se.Apply(StatusType.Tremor, new StatusAmount(5, 2)); if (ctx != null) se.TryTremorBurst(ctx, out _);
            se.Apply(StatusType.Shock, new StatusAmount(3, 2));
            float fin = EmperorDuckMath.KirukFinalDamage(target.currentHealth); if (fin > 0f) target.LoseHealth(fin, "천벌 — 뇌황의 삼지창");
            SparkBurst.Spawn(at, Vector3.up, 140, 13f, SparkBurst.Gold); SparkBurst.Spawn(at, toE * -1f + Vector3.up * 0.3f, 90, 14f, SparkBurst.Yellow);
            ClashFlash.Spawn(at, new Color(1f, 0.9f, 0.5f), 18f, 12f, 0.45f); HitStop.Do(0.45f, 0.15f); ThirdPersonCamera.Shake(0.45f, 0.7f);
            LightningFx.Strike(target.transform.position, 18f, 0.9f); PlayAnim(pAnim, "Hit");
            Quests.AnnounceNow("천벌", "민미의 체력이 1 남았다… (진동 폭발 · 감전)");
            yield return Wait(1.0f);

            // 정리
            sun.Fade(); Destroy(trident.gameObject);
            if (agentOn) { agent.enabled = true; agent.Warp(emp.transform.position); }
            target.InClash = false; me.InClash = false; if (exec) exec.Held = false; InputAdapter.Locked = false; ThirdPersonCamera.EndCinematic();
            Running = false;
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

        /// <summary>빛나는 거대 번개 삼지창(황제 손 앞, 앞 = 황제 정면): 자루 + 가로대 + 날 셋(번개 꺾임) + 점광원.</summary>
        static Transform MakeTrident(Transform owner)
        {
            var root = new GameObject("ThunderTrident").transform; root.SetParent(owner, false); root.localPosition = new Vector3(0.6f, 1.7f, 0.6f);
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
            l.type = LightType.Point; l.color = new Color(1f, 0.9f, 0.5f); l.range = 10f; l.intensity = 6f;
            return root;
        }
    }
}
