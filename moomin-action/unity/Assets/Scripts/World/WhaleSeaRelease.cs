using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 「서릿발의 반란」을 끝내고 여왕이 석방을 선포한 뒤 — 감방에서 풀려난 고래족이 남쪽 선착장 다리를 따라 통통 뛰어가 다리 끝에서 바다로 첨벙첨벙.
    /// RebellionBattle.Conclude 가 Queue → 대화가 닫히면(UIState.Paused 가 풀리면) 시작:
    ///  ① (난전 중이면) 알현실에서 고래들이 정문으로 우르르 → 암전 · 난전 정리(RebellionBattle.Shutdown)
    ///  ② 민미는 다리 끝 왼쪽, 입력 잠금 · 연출 카메라(옆에서 다리 → 다리 끝 → 바다 쪽에서 크게)
    ///  ③ 고래 RebellionMath.ReleaseCount 마리가 0.12초 간격으로 해변 쪽에서 나와 다리를 통통 → 다리 끝에서 부채꼴로 퍼져 포물선 도약(LeapHeight · 몇은 공중제비)
    ///     → 첨벙(WaterFx.Splash) → 잠겼다가 떠올라 물 뿜기 → 바다 쪽으로 통통 헤엄쳐 멀어짐
    ///  ④ 간수 하프(배웅) · 어부 철썩이 외침(Toast) · 아무 키로 건너뛰기(3초 뒤부터)
    ///  ⑤ 끝: 카메라 · 입력 되돌림 → "고래들이 바다로 돌아갔다!" → 돌고래 1번 · 간수 · 철썩이 짧은 대화(줄마다 다른 초상화)
    /// 선착장 좌표 = build_seaside.py 의 H(a, b, c): a 다리 방향(Mark_Harbor 0 → Mark_HarborSea 60), b 옆, c 높이. 다리 a -8~40 폭 3.4, 다리 끝 a 40~47 폭 10, 바닥 0.45.
    /// 선착장이 없으면(Seaside.fbx 없음) 연출 없이 알림만.
    /// </summary>
    public class WhaleSeaRelease : MonoBehaviour
    {
        static WhaleSeaRelease inst; static bool queued;
        public static bool Playing { get; private set; }

        /// <summary>석방 선포 직후 부름 — 대화가 닫히면 연출 시작.</summary>
        public static void Queue()
        {
            queued = true;
            if (inst == null) { var go = new GameObject("WhaleSeaRelease"); inst = go.AddComponent<WhaleSeaRelease>(); }
        }
        void OnDestroy() { if (inst == this) { if (Playing && jailer != null) Destroy(jailer); inst = null; if (Playing) { Playing = false; InputAdapter.Locked = false; ThirdPersonCamera.EndCinematic(); } } }

        void Update()
        {
            if (UIState.Paused) return;
            if (queued && !Playing && !SceneFader.Busy) { queued = false; StartCoroutine(Run()); }
        }

        // ── 선착장 좌표
        Seaside sea; Vector3 origin, dir, side; float unit = 1f; int groundMask;
        Vector3 H(float a, float b, float c) => origin + (dir * a + side * b + Vector3.up * c) * unit;
        float Deck(float a, float b)
        {
            Vector3 top = H(a, b, 6f);
            return Physics.Raycast(top, Vector3.down, out var hit, 12f * unit, groundMask, QueryTriggerInteraction.Ignore) ? hit.point.y : H(a, b, 0.45f).y;
        }
        float SeaY(Vector3 p) => Ocean.Exists ? Ocean.SurfaceAt(p) : sea.Mark("Mark_SeaLevel", H(0, 0, -0.8f)).y;

        readonly List<GameObject> spawned = new(); bool skip; int swimming; GameObject jailer;

        static IEnumerator Wait(float s) { float t = 0f; while (t < s) { if (!UIState.Paused) t += Time.deltaTime; yield return null; } }

        IEnumerator Run()
        {
            Playing = true;
            var battle = RebellionBattle.Current;
            if (battle != null) yield return Wait(1.8f);                                                   // 알현실에서 고래들이 정문으로 몰려가는 모습 잠깐
            sea = Seaside.Instance; var gm = GameManager.Instance;
            if (sea == null || gm == null || gm.dolphinPrefab == null)
            {
                if (battle != null) battle.Shutdown();
                Quests.AnnounceNow("고래들이 바다로 돌아갔다!", "다음 — 「세 나라의 약속」: 구름 위의 황제에게 소식을 전하자");
                UI.BetaEnding.PlayIfFirst();
                Playing = false; Destroy(gameObject); yield break;
            }
            origin = sea.Harbor; Vector3 d = sea.HarborSea - sea.Harbor; d.y = 0f; unit = Mathf.Max(0.01f, d.magnitude / 60f);
            dir = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward; side = Vector3.Cross(Vector3.up, dir);
            groundMask = ~0; foreach (var n in new[] { "Player", "Enemy", "Pet" }) { int l = LayerMask.NameToLayer(n); if (l >= 0) groundMask &= ~(1 << l); }

            InputAdapter.Locked = true;
            bool covered = false;
            SceneFader.Cover(() => { if (RebellionBattle.Current != null) RebellionBattle.Current.Shutdown(); Arrive(); covered = true; }, 0.6f, 0.9f);
            float wait = 0f; while (!covered && wait < 3f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (!covered) { if (RebellionBattle.Current != null) RebellionBattle.Current.Shutdown(); Arrive(); }   // 다른 암전이 돌고 있었으면 바로

            SynthSfx.Play(SynthSfx.Kind.Rumble, 0.5f, 1.3f);
            Toast.Show("끼룩끼룩끼룩! 고래들이 선착장으로 몰려온다!");
            StartCoroutine(Shots());
            StartCoroutine(Cheers());
            int n2 = RebellionMath.ReleaseCount;
            for (int i = 0; i < n2 && !skip; i++) { StartCoroutine(Dolphin(i)); float t = 0f; while (t < 0.12f && !skip) { if (!UIState.Paused) t += Time.deltaTime; if (CanSkip()) skip = true; yield return null; } }
            float tail = 0f;
            while (!skip && (swimming > 0 || tail < 1f) && tail < 30f) { if (!UIState.Paused) tail += Time.deltaTime; if (CanSkip()) skip = true; yield return null; }
            if (skip)
            {
                bool done = false; SceneFader.Cover(() => { ClearClones(); done = true; }, 0.35f, 0.5f);
                float w2 = 0f; while (!done && w2 < 2.5f) { w2 += Time.unscaledDeltaTime; yield return null; }
                if (!done) ClearClones();
            }
            yield return Finish();
        }
        float startedAt;
        bool CanSkip() => Time.time - startedAt > 3f && InputAdapter.AdvancePressed();

        /// <summary>암전 속: 민미를 다리 끝 왼쪽에 · 간수 하프(배웅) · 첫 카메라.</summary>
        void Arrive()
        {
            startedAt = Time.time;
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                var t = p.transform; var cc = t.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                Vector3 at = H(42.5f, -4f, 0f); at.y = Deck(42.5f, -4f) + 0.05f;
                t.SetPositionAndRotation(at, Quaternion.LookRotation(dir));
                if (cc != null) cc.enabled = true; Physics.SyncTransforms();
                if (t.TryGetComponent<PlayerController>(out var pc)) pc.ResetFall();
                var pet = PetSeal.Current; if (pet != null && pet.command == PetCommand.Follow) pet.WarpNear(at - dir * 1.5f * unit);
            }
            var gm = GameManager.Instance;
            if (gm != null && gm.npcPrefab != null)
            {
                Vector3 jp = H(41f, -2.6f, 0f); jp.y = Deck(41f, -2.6f);
                var go = Instantiate(gm.npcPrefab, jp, Quaternion.LookRotation(dir + side * 0.4f)); go.name = "배웅_간수하프";
                if (go.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var ag)) ag.enabled = false;
                if (go.TryGetComponent<Npc>(out var npc)) { npc.scarfColor = new Color(0.86f, 0.3f, 0.27f); npc.ApplyLook(); npc.enabled = false; }
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                NpcAccessory.Attach(go, "Npc/JailerHelmet", "head"); NpcAccessory.Attach(go, "Npc/JailerKeys", "body");
                jailer = go; StartCoroutine(Waver(go.GetComponentInChildren<Animator>()));
            }
            ThirdPersonCamera.Cinematic(H(26f, -13f, 5.5f), H(36f, 0f, 1f), 99f);
        }
        IEnumerator Waver(Animator a)
        {
            while (a != null) { if (a.HasState(0, Animator.StringToHash("Wave"))) a.CrossFadeInFixedTime(Random.value < 0.7f ? "Wave" : "Laugh", 0.15f); yield return Wait(Random.Range(2.2f, 3.4f)); }
        }

        /// <summary>카메라: 다리 옆(고래 줄) → 다리 끝(도약) → 바다에서 크게(첨벙 바다).</summary>
        IEnumerator Shots()
        {
            yield return Wait(5.5f); if (skip) yield break;
            ThirdPersonCamera.Cinematic(H(37f, -10f, 4f), H(50f, 1f, 0.5f), 1.4f);
            yield return Wait(7f); if (skip) yield break;
            ThirdPersonCamera.Cinematic(H(72f, -18f, 7.5f), H(48f, 0f, 0.5f), 0.9f);
            yield return Wait(7f); if (skip) yield break;
            ThirdPersonCamera.Cinematic(H(48f, -9f, 3f), H(80f, 2f, 0f), 0.9f);
        }
        static readonly string[] CheerLines =
        {
            "철썩이: 우와아아! 바다가 고래로 들끓는다!", "간수 하프: 흠흠… 잘 가라, 돌고래 7번! 곡괭이는 두고 가라!",
            "끼룩! 끼룩끼룩! (고래들이 신나서 소리친다)", "철썩이: 내 배 조심해, 얘들아! 헤헤, 괜찮아 괜찮아!",
            "간수 하프: 흠흠… 노역장이 넓어지겠군. …조금 쓸쓸하겠다.", "철썩이: 저 녀석 공중제비 봤어?! 10점 만점에 10점!",
        };
        IEnumerator Cheers()
        {
            yield return Wait(3.5f);
            foreach (var l in CheerLines) { if (skip) yield break; Toast.Show(l); yield return Wait(3.2f); }
        }

        // ── 고래 한 마리: 다리 통통 → 도약 → 첨벙 → 떠올라 물 뿜기 → 헤엄쳐 멀어짐
        IEnumerator Dolphin(int i)
        {
            var gm = GameManager.Instance; if (gm == null) yield break;
            float a = Random.Range(-6f, -2f), b = Random.Range(-1.1f, 1.1f);
            Vector3 at = H(a, b, 0f); at.y = Deck(a, b);
            var go = Instantiate(gm.dolphinPrefab, at, Quaternion.LookRotation(dir)); go.name = "바다로_돌고래_" + (i + 1);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var anim = go.GetComponentInChildren<Animator>(); if (anim != null) { anim.applyRootMotion = false; Loco(anim, 1f); }
            spawned.Add(go); swimming++;
            var tr = go.transform; Vector3 baseScale = tr.localScale;
            float hopLen = Random.Range(1.0f, 1.25f), hopTime = Random.Range(0.27f, 0.33f), bEnd = Random.Range(-1.6f, 4.2f);
            // ① 다리 위 통통
            while (a < 46.2f && !skip && tr != null)
            {
                float a0 = a, b0 = b; a = Mathf.Min(46.2f, a + hopLen);
                b = a < 40f ? Mathf.Clamp(b + Random.Range(-0.25f, 0.25f), -1.2f, 1.2f) : Mathf.Lerp(b, bEnd, 0.45f);   // 다리 끝에 오면 부채꼴로 퍼짐
                float y0 = Deck(a0, b0), y1 = Deck(a, b), t = 0f;
                while (t < hopTime && tr != null)
                {
                    if (!UIState.Paused) t += Time.deltaTime; float k = Mathf.Clamp01(t / hopTime);
                    Vector3 p = H(Mathf.Lerp(a0, a, k), Mathf.Lerp(b0, b, k), 0f); p.y = Mathf.Lerp(y0, y1, k) + 0.5f * unit * Mathf.Sin(k * Mathf.PI);
                    Vector3 f = H(a, b, 0f) - H(a0, b0, 0f); f.y = 0f;
                    tr.SetPositionAndRotation(p, Quaternion.LookRotation(f.sqrMagnitude > 1e-4f ? f.normalized : dir));
                    float sq = k < 0.15f ? 1f - k / 0.15f : k > 0.85f ? (k - 0.85f) / 0.15f : 0f;                 // 뛰기 전 · 내려앉을 때 납작
                    tr.localScale = Vector3.Scale(baseScale, new Vector3(1f + 0.12f * sq, 1f - 0.16f * sq, 1f + 0.06f * sq));
                    yield return null;
                }
            }
            if (tr == null || skip) { swimming--; yield break; }
            tr.localScale = baseScale;
            // ② 도약(포물선, 다섯에 하나는 공중제비)
            float a2 = 47f + Random.Range(5.5f, 9f), b2 = b * 1.3f + Random.Range(-0.8f, 0.8f), peak = Random.Range(2.0f, 3.0f), dur = Random.Range(0.85f, 1.05f);
            Vector3 from = tr.position, to = H(a2, b2, 0f); float fromY = from.y, toY = SeaY(to) - 0.3f * unit; to.y = toY;
            bool flip = Random.value < 0.2f; Vector3 fl = to - from; fl.y = 0f; float dist = Mathf.Max(0.1f, fl.magnitude); Vector3 fwd = fl / dist;
            if (anim != null && anim.HasState(0, Animator.StringToHash("Jump"))) { anim.speed = 1.3f; anim.CrossFadeInFixedTime("Jump", 0.08f); }
            float tt = 0f;
            while (tt < dur && tr != null && !skip)
            {
                if (!UIState.Paused) tt += Time.deltaTime; float k = Mathf.Clamp01(tt / dur);
                Vector3 p = Vector3.Lerp(from, to, k); p.y = RebellionMath.LeapHeight(k, fromY, toY, peak * unit);
                float pitch = -Mathf.Atan2(RebellionMath.LeapSlope(k, fromY, toY, peak * unit), dist) * Mathf.Rad2Deg;
                if (flip) pitch -= 360f * Mathf.SmoothStep(0f, 1f, k);
                tr.SetPositionAndRotation(p, Quaternion.LookRotation(fwd) * Quaternion.Euler(pitch, 0f, 0f));
                yield return null;
            }
            if (tr == null || skip) { swimming--; yield break; }
            // ③ 첨벙 → 잠김 → 떠올라 물 뿜기
            WaterFx.Splash(new Vector3(to.x, SeaY(to), to.z), 22, 3.2f * unit, 1.3f * unit);
            if (i % 6 == 0) SynthSfx.Play(SynthSfx.Kind.Slam, 0.18f, Random.Range(1.6f, 2.1f));
            Vector3 under = to + fwd * 2.5f * unit; under.y = SeaY(under) - 1.3f * unit;
            yield return Glide(tr, to, under, 0.45f, 35f, fwd);
            Vector3 up = under + fwd * 1.5f * unit; up.y = SeaY(up) - 0.15f * unit;
            yield return Glide(tr, under, up, 0.5f, -20f, fwd);
            if (tr == null || skip) { swimming--; yield break; }
            WaterFx.Splash(up + Vector3.up * 0.1f, 8, 1.6f * unit, 0.6f * unit);
            if (Random.value < 0.6f) { SparkBurst.Spawn(up + Vector3.up * 0.5f * unit, Vector3.up, 14, 5f * unit, new Color(0.85f, 0.95f, 1f)); if (anim != null) { anim.speed = 1f; anim.CrossFadeInFixedTime("Spout", 0.1f); } }
            // ④ 바다 쪽으로 통통 헤엄쳐 멀어짐(물 위로 튀었다 들어갔다)
            Vector3 swimDir = Quaternion.Euler(0f, Random.Range(-28f, 28f), 0f) * dir; float sp = Random.Range(4.5f, 6.5f) * unit, life = Random.Range(5f, 7f), ph = Random.value * 6f, s = 0f;
            Vector3 pos = up; float nextFoam = 0f;
            if (anim != null) Loco(anim, 1f);
            while (s < life && tr != null && !skip)
            {
                if (!UIState.Paused) { s += Time.deltaTime; pos += swimDir * sp * Time.deltaTime; }
                float hop = Mathf.Sin((s * 1.5f + ph) * Mathf.PI), y = SeaY(pos) - 0.35f * unit + Mathf.Max(0f, hop) * 0.9f * unit;
                float dy = Mathf.Cos((s * 1.5f + ph) * Mathf.PI) * (hop > 0f ? 1f : 0.2f);
                tr.SetPositionAndRotation(new Vector3(pos.x, y, pos.z), Quaternion.LookRotation(swimDir) * Quaternion.Euler(-dy * 28f, 0f, 0f));
                if (s >= nextFoam) { nextFoam = s + 0.35f; WaterFx.Foam(new Vector3(pos.x, SeaY(pos), pos.z), -swimDir * 0.5f, 1, 0.5f * unit); }
                yield return null;
            }
            swimming--;
            if (tr != null) { spawned.Remove(go); Destroy(go); }
        }
        static void Loco(Animator a, float speed)
        {
            foreach (var p in a.parameters) if (p.name == "Speed") a.SetFloat("Speed", speed);
            if (a.HasState(0, Animator.StringToHash("Locomotion"))) a.CrossFadeInFixedTime("Locomotion", 0.15f);
            a.speed = 1.4f;
        }
        IEnumerator Glide(Transform tr, Vector3 from, Vector3 to, float dur, float pitch, Vector3 fwd)
        {
            float t = 0f;
            while (t < dur && tr != null && !skip)
            {
                if (!UIState.Paused) t += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                tr.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.LookRotation(fwd) * Quaternion.Euler(pitch * (1f - k), 0f, 0f));
                yield return null;
            }
        }
        void ClearClones()
        {
            foreach (var g in spawned) if (g != null) Destroy(g);
            spawned.Clear(); swimming = 0;
        }

        IEnumerator Finish()
        {
            yield return Wait(0.6f);
            ClearClones();
            ThirdPersonCamera.EndCinematic(); var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) tpc.SnapBehind();
            InputAdapter.Locked = false; Playing = false;
            SynthSfx.Play(SynthSfx.Kind.Shine, 0.45f, 1.1f);
            Quests.AnnounceNow("고래들이 바다로 돌아갔다!", "다음 — 「세 나라의 약속」: 풍선고래 열기구를 타고 구름 위의 황제에게");
            yield return Wait(2.2f);
            var ui = UI.UIRoot.Instance; var bye = RebellionStory.Farewell(); bye.onEnd = () => UI.BetaEnding.PlayIfFirst();   // 배웅 대화가 닫히면 베타 테스트 완결 엔딩(처음 한 번)
            if (ui == null || !ui.StartDialogue(bye)) UI.BetaEnding.PlayIfFirst();
            if (jailer != null) Destroy(jailer, 25f);                                                     // 간수는 조금 더 머물다(대화 중엔 시간이 멈춤) 사라짐
            Destroy(gameObject);
        }
    }
}
