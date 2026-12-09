using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 「서릿발의 반란」 난전 — 여왕의 허락으로 감방이 열리자 고래 석방에 반대한 반란 하프들이 들이닥침. 탈출한 고래들 · 간수 · 여왕 근위병 ↔ 반란 하프 · 서릿발 장군.
    /// 규칙 = Crafting/RebellionMath(고래 20 vs 반란 16, 고래 3 이하 = 패배, 증원 · 장군 등장 · 재도전 고래 수).
    ///  · 1막 노역장: 돌고래 20 + 간수가 반란군 선봉 6(출구 계단에서 내려옴) → 2 이하로 줄면 증원 2 → 전멸시키면 "본대가 알현실로!" → 암전, 알현실로
    ///  · 2막 알현실: 살아남은 고래 + 간수 + 근위병 3 이 왕좌 앞을 지킴, 반란군 본대 5 가 정문으로 → 증원 3 → 증원이 다 나오면 서릿발 장군(보스바) 등장
    ///  · 장군을 꺾으면 남은 반란군은 창을 내려놓고 항복 → 서릿발 열쇠 → 여왕의 승전 대화(Story/RebellionStory.Victory: 열쇠를 바침 → 고래들이 정문으로 바다를 향해 · 「세 나라의 약속」)
    ///  · 고래가 3 이하 = 패배 → 간수 대화(다시 싸운다 = 그 막을 다시, 물러난다 = 반란군이 노역장을 차지 — 간수에게 말하면 다시)
    /// 반란군은 EnemyBrain.pickTarget 으로 민미 · 고래 · 간수 · 근위병 가운데 가까운 상대를 노림(민미를 조금 더). 아군은 SkirmishAlly.
    /// 저장·불러오기 중간이면 처음(1막)부터 — 간수에게 "반란군을 다시 막자".
    /// </summary>
    public class RebellionBattle : MonoBehaviour
    {
        public static RebellionBattle Current { get; private set; }
        public static bool Running => Current != null;
        /// <summary>간수 대화가 닫히면 시작(CastleInterior.Update 가 봄).</summary>
        public static bool PendingStart;
        static string trackerLine;
        /// <summary>퀘스트 추적 줄(Quests.Tracker) — 진행 중일 때만.</summary>
        public static bool TrackerLine(out string line) { line = trackerLine; return Current != null && !string.IsNullOrEmpty(trackerLine); }

        readonly RebellionFlow flow = new(); int act => flow.Act;
        int lastWhales = -1, lastRebels = -1; bool live, jailerUp = true, pendingRetry, pendingQuit, vanguardTalked, hallCried;
        Light alarm;
        readonly List<SkirmishAlly> allies = new(); readonly List<CharacterStats> rebels = new();
        FrostGeneral general; GameObject rebelPf, generalPf; Transform player, home; CharacterStats playerStats; CastleInterior ci;

        public static void Begin()
        {
            var ci = CastleInterior.Instance; if (ci == null || Current != null) return;
            var go = new GameObject("RebellionBattle"); go.transform.SetParent(ci.transform, false);
            var b = go.AddComponent<RebellionBattle>(); b.ci = ci; Current = b; b.Open();
        }
        void OnDestroy() { if (Current == this) { Current = null; trackerLine = null; SkirmishAlly.FindFoe = null; Quests.Refresh(); } }

        void Open()
        {
            var gm = GameManager.Instance;
            if (gm != null) foreach (var e in gm.enemyPrefabs) { if (e == null) continue; if (e.name == "FrostRebel") rebelPf = e; else if (e.name == "FrostGeneral") generalPf = e; }
            var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) { player = p.transform; p.TryGetComponent(out playerStats); }
            if (rebelPf == null) Debug.Log("[반란] FrostRebel 프리팹 없음 — blender/build_joraeng.py --rebel + Moomin 메뉴");
            SkirmishAlly.FindFoe = NearestRebel;
            if (FrostGeneral.Current != null && !FrostGeneral.Current.BattleMode) Destroy(FrostGeneral.Current.gameObject);   // 노역장 구석에서 삐져 있던 장군(이전 저장)
            ci.OpenGates(); ci.ClearPrisoners(); ci.ShowJailer(false);
            ThirdPersonCamera.Shake(0.3f, 1.2f); SynthSfx.Play(SynthSfx.Kind.Rumble, 0.7f, 0.8f);
            Quests.AnnounceNow("⚔  서릿발의 반란  ⚔", "반란 하프들이 노역장으로 쳐들어온다! 고래들을 지켜라");
            StartAct(0, RebellionMath.WhaleTotal, 2.5f);
            StartCoroutine(Alarm());
        }
        /// <summary>1막 동안 노역장 천장에서 붉은 경보 불빛이 깜빡(반란군이 울린 경종).</summary>
        IEnumerator Alarm()
        {
            var go = new GameObject("RebellionAlarm"); go.transform.SetParent(transform, false);
            go.transform.position = ci.Mark("Mark_DungeonCenter", ci.transform.position) + Vector3.up * 7f;
            alarm = go.AddComponent<Light>(); alarm.type = LightType.Point; alarm.color = new Color(1f, 0.18f, 0.12f); alarm.range = 38f; alarm.shadows = LightShadows.None;
            float t = 0f;
            while (alarm != null && act == 0 && !flow.Over)
            {
                if (!UIState.Paused) t += Time.deltaTime;
                alarm.intensity = 0.4f + 2.2f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 5.2f), 3f);
                yield return null;
            }
            if (alarm != null) Destroy(alarm.gameObject);
        }

        // ── 막 시작 · 유닛 만들기
        void StartAct(int a, int whales, float rebelDelay)
        {
            flow.StartAct(a, whales); live = true; lastWhales = lastRebels = -1;
            Vector3 front, foeGate; Transform parent = ci.Dungeon != null ? ci.Dungeon.transform : ci.transform;
            if (act == 0)
            {
                Vector3 dc = ci.Mark("Mark_DungeonCenter", ci.transform.position); foeGate = ci.Mark("Mark_ExitGate", dc + Vector3.forward * 10f);
                Vector3 away = dc - foeGate; away.y = 0; front = dc + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 2f;
                if (jailerUp) SpawnHarp(RebellionMath.Ally.Jailer, ci.Mark("Mark_Jailer", front), parent);
            }
            else
            {
                parent = ci.transform; Vector3 hc = ci.Mark("Mark_HallCenter", ci.transform.position), throne = ci.Mark("Mark_Throne", hc + Vector3.forward * 12f);
                foeGate = ci.Mark("Mark_ExitDoor", hc - (throne - hc)); front = Vector3.Lerp(hc, throne, 0.35f);
                if (jailerUp) SpawnHarp(RebellionMath.Ally.Jailer, front + Side(front, foeGate) * 2f, parent);
                for (int i = 0; i < RebellionMath.GuardCount; i++) SpawnHarp(RebellionMath.Ally.Guard, Vector3.Lerp(front, throne, 0.45f) + Side(front, foeGate) * (i - 1) * 2.4f, parent);
            }
            if (home == null) { home = new GameObject("RebellionFront").transform; home.SetParent(transform, false); }
            home.position = front;
            for (int i = 0; i < whales; i++)
            {
                float ang = i * 2.39996f, r = 1.6f + 0.55f * Mathf.Sqrt(i);                                  // 해바라기 꼴로 퍼져 섬
                SpawnDolphin(101 + i, front + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r, parent);
            }
            StartCoroutine(RebelsArrive(RebellionMath.FirstWave[act], foeGate, front, rebelDelay));
            UpdateTracker(true);
        }
        static Vector3 Side(Vector3 front, Vector3 gate) { Vector3 f = front - gate; f.y = 0; return f.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, f.normalized) : Vector3.right; }
        /// <summary>아군 레벨 = 민미 레벨(레벨 1 이면 반란군이 3레벨마다 코인 위력 +1, 최대 +3 을 얻어 고래가 녹아내림 — LevelMath.CoinBonus).</summary>
        static int PlayerLevel => Experience.Instance != null ? Experience.Instance.level : 1;
        static Vector3 OnNav(Vector3 p) => UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : p;

        void SpawnDolphin(int no, Vector3 at, Transform parent)
        {
            var gm = GameManager.Instance; if (gm == null || gm.dolphinPrefab == null) return;
            Vector3 look = home.position - at; look.y = 0;
            var go = Instantiate(gm.dolphinPrefab, OnNav(at), look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-look) : Quaternion.identity, parent); go.name = "AllyDolphin_" + no;
            NpcAccessory.Attach(go, "Npc/DolphinPickaxe", "flipper.R"); NpcAccessory.Attach(go, "Npc/DolphinStripes", "body");
            var a = go.AddComponent<SkirmishAlly>(); a.Setup(RebellionMath.Ally.Dolphin, $"돌고래 {no}번", PlayerLevel); a.Fell += OnAllyFell; allies.Add(a);
        }
        void SpawnHarp(RebellionMath.Ally kind, Vector3 at, Transform parent)
        {
            var gm = GameManager.Instance; if (gm == null || gm.npcPrefab == null) return;
            var go = Instantiate(gm.npcPrefab, OnNav(at), Quaternion.identity, parent); go.name = kind == RebellionMath.Ally.Jailer ? "Ally_간수하프" : "Ally_근위병";
            if (go.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var ag)) ag.enabled = false;
            if (go.TryGetComponent<Npc>(out var npc))
            {
                npc.scarfColor = kind == RebellionMath.Ally.Jailer ? new Color(0.86f, 0.3f, 0.27f) : new Color(0.22f, 0.32f, 0.78f); npc.ApplyLook(); npc.enabled = false;
            }
            NpcAccessory.Attach(go, "Npc/JailerHelmet", "head"); if (kind == RebellionMath.Ally.Jailer) NpcAccessory.Attach(go, "Npc/JailerKeys", "body");
            var a = go.AddComponent<SkirmishAlly>(); a.Setup(kind, kind == RebellionMath.Ally.Jailer ? "간수 하프" : "여왕 근위병", PlayerLevel); a.Fell += OnAllyFell; allies.Add(a);
        }
        IEnumerator RebelsArrive(int n, Vector3 gate, Vector3 front, float delay)
        {
            float t = 0f; while (t < delay) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            if (!live) yield break;
            Vector3 f = front - gate; f.y = 0; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward; Vector3 side = Vector3.Cross(Vector3.up, f);
            for (int i = 0; i < n; i++)
            {
                SpawnRebel(gate + f * (2.5f + (i / 3) * 1.6f) + side * ((i % 3) - 1) * 1.8f, f); flow.Spawned();   // 프리팹이 없어도 흐름은 진행
                t = 0f; while (t < 0.35f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            }
            if (!live || flow.Reinforced) yield break;
            if (act == 0 && !vanguardTalked)                                                              // 선봉의 외침 → 전투 개시
            {
                vanguardTalked = true; var ui = UI.UIRoot.Instance;
                if (ui == null || !ui.StartDialogue(RebellionStory.Vanguard())) Battle();
            }
            else if (act == 1 && !hallCried) { hallCried = true; Toast.Show("반란 하프 병사: 정문을 부숴라! 여왕님께 고래를 풀어 주지 말라고 아뢰자!"); }
        }
        /// <summary>선봉 대화가 닫힐 때(RebellionStory.Vanguard 마지막 줄).</summary>
        public static void Battle()
        {
            Quests.AnnounceNow("전투 개시 — 고래를 지켜라!", $"고래가 {RebellionMath.LoseAt}마리 이하가 되면 패배 · 민미는 반란군을 먼저!");
            SynthSfx.Play(SynthSfx.Kind.Slam, 0.45f, 0.9f);
        }
        void SpawnRebel(Vector3 at, Vector3 face)
        {
            if (rebelPf == null) return;
            Vector3 p = OnNav(at); var go = Instantiate(rebelPf, p, Quaternion.LookRotation(face)); go.name = "반란 하프 병사";
            var st = go.GetComponent<CharacterStats>(); st.epithet = "서릿발 반란군"; st.team = Team.Enemy;
            if (go.TryGetComponent<EnemyCombatController>(out var ec))
            {
                ec.kind = "FrostRebel"; ec.SetLevel(RebellionMath.RebelLevel(PlayerLevel));
            }
            if (go.TryGetComponent<EnemyBrain>(out var br)) { var me = go.transform; br.aggroRange = 80f; br.pickTarget = () => Pick(me.position); }
            rebels.Add(st);
            SparkBurst.Spawn(p + Vector3.up * 0.8f, Vector3.up, 12, 3f, new Color(0.85f, 0.25f, 0.2f));
        }
        IEnumerator GeneralEntrance()
        {
            Toast.Show("서릿발 장군: 비켜라! 이 반란은 내가 끝낸다!");
            Quests.AnnounceNow("서릿발 장군 등장!", "고래들은 장군을 무서워한다 — 장군은 민미가, 남은 병사는 고래들이");
            float t = 0f; while (t < 2f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            if (live) SpawnGeneral();
        }
        void SpawnGeneral()
        {
            if (generalPf == null) { flow.GeneralDefeated(); return; }
            Vector3 gate = ci.Mark("Mark_ExitDoor", home.position + Vector3.back * 12f), f = home.position - gate; f.y = 0; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            Vector3 p = OnNav(gate + f * 3f);
            var go = Instantiate(generalPf, p, Quaternion.LookRotation(f)); go.name = "서릿발 장군";
            general = go.AddComponent<FrostGeneral>(); var me = go.transform; general.SetupBattle(home, () => Pick(me.position, true));
            general.Defeated += OnGeneralDown;
            SparkBurst.Spawn(p + Vector3.up * 1.4f, Vector3.up, 50, 6f, new Color(0.7f, 0.92f, 1f)); ThirdPersonCamera.Shake(0.35f, 1f);
        }

        // ── 상대 고르기
        Transform Pick(Vector3 from, bool general = false)
        {
            Transform best = null; float bs = float.MaxValue;
            if (player != null && playerStats != null && playerStats.IsAlive) { bs = RebellionMath.TargetScore(Vector3.Distance(from, player.position), true, general); best = player; }
            foreach (var a in allies)
            {
                if (a == null || a.Down || a.Stats == null || !a.Stats.IsAlive) continue;
                float s = RebellionMath.TargetScore(Vector3.Distance(from, a.transform.position), false, general); if (s < bs) { bs = s; best = a.transform; }
            }
            return best;
        }
        CharacterStats NearestRebel(Vector3 from)
        {
            CharacterStats best = null; float bd = float.MaxValue;
            foreach (var r in rebels) { if (r == null || !r.IsAlive || r.team != Team.Enemy) continue; float d = (r.transform.position - from).sqrMagnitude; if (d < bd) { bd = d; best = r; } }
            return best;
        }
        int WhalesAlive() { int n = 0; foreach (var a in allies) if (a != null && !a.Down && a.kind == RebellionMath.Ally.Dolphin) n++; return n; }
        int RebelsAlive() { int n = 0; foreach (var r in rebels) if (r != null && r.IsAlive && r.team == Team.Enemy) n++; return n; }
        void OnAllyFell(SkirmishAlly a) { if (a.kind == RebellionMath.Ally.Jailer) jailerUp = false; }

        void UpdateTracker(bool force)
        {
            int w = WhalesAlive(), r = RebelsAlive() + flow.Pending + (flow.GeneralOut && !flow.GeneralDown ? 1 : 0); if (!force && w == lastWhales && r == lastRebels) return;
            if (lastWhales > 0 && w < lastWhales && w <= RebellionMath.LoseAt + 3 && w > RebellionMath.LoseAt) Toast.Show($"고래가 {w}마리 남았다! 더 잃으면 안 돼!");
            lastWhales = w; lastRebels = r;
            trackerLine = (act == 0 ? "1막 노역장 · " : flow.GeneralOut ? "2막 알현실 · 장군을 꺾어라 · " : "2막 알현실 · ") + RebellionMath.Tracker(w, r);
            Quests.Refresh();
        }

        void Update()
        {
            if (UIState.Paused) return;
            if (pendingRetry) { pendingRetry = false; Retry(); return; }
            if (pendingQuit) { pendingQuit = false; Quit(); return; }
            if (!live) return;
            allies.RemoveAll(a => a == null); rebels.RemoveAll(r => r == null);
            UpdateTracker(false);
            switch (flow.Step(WhalesAlive(), RebelsAlive()))
            {
                case RebelEvent.Lost: Lose(); break;
                case RebelEvent.Reinforce:
                    Vector3 gate = act == 0 ? ci.Mark("Mark_ExitGate", home.position) : ci.Mark("Mark_ExitDoor", home.position);
                    Quests.AnnounceNow("반란군 증원!", act == 0 ? "계단 위에서 반란 하프들이 더 내려온다!" : "정문으로 반란군 본대가 밀려든다!");
                    StartCoroutine(RebelsArrive(RebellionMath.Reinforce[act], gate, home.position, 1.2f)); break;
                case RebelEvent.GeneralArrives: StartCoroutine(GeneralEntrance()); break;
                case RebelEvent.ActWon: if (act == 0) StartCoroutine(ToHall()); else Win(); break;
            }
        }

        // ── 1막 → 2막
        IEnumerator ToHall()
        {
            live = false; int whales = WhalesAlive();
            Quests.AnnounceNow("1막 승리!", "반란군 본대가 알현실로 향한다 — 여왕님이 위험하다!");
            Toast.Show("간수 하프: 흠흠! 본대는 정문 쪽이다! 고래들아, 계단으로! 여왕님을 지켜라!");
            float t = 0f; while (t < 3f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            SceneFader.Cover(() =>
            {
                ClearUnits();
                Vector3 hc = ci.Mark("Mark_HallCenter", ci.transform.position), throne = ci.Mark("Mark_Throne", hc + Vector3.forward * 12f), door = ci.Mark("Mark_ExitDoor", hc - (throne - hc));
                Vector3 front = Vector3.Lerp(hc, throne, 0.35f); Warp(Vector3.Lerp(front, throne, 0.15f), door);
                StartAct(1, whales, 3f);
                Quests.AnnounceNow("2막 — 알현실 공방전", "정문을 지켜라! 증원이 끝나면 서릿발 장군이 나선다");
            });
        }
        void Warp(Vector3 at, Vector3 lookAt)
        {
            if (player == null) return; var cc = player.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            Vector3 f = lookAt - at; f.y = 0;
            player.SetPositionAndRotation(OnNav(at) + Vector3.up * 0.05f, f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f) : player.rotation);
            if (cc != null) cc.enabled = true; Physics.SyncTransforms();
            if (player.TryGetComponent<PlayerController>(out var pc)) pc.ResetFall();
            var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) tpc.SnapBehind();
        }
        void ClearUnits()
        {
            StopAllCoroutines();
            if (alarm != null) Destroy(alarm.gameObject);
            foreach (var a in allies) if (a != null) Destroy(a.gameObject);
            foreach (var r in rebels) if (r != null) Destroy(r.gameObject);
            allies.Clear(); rebels.Clear();
            if (general != null) { general.Defeated -= OnGeneralDown; Destroy(general.gameObject); general = null; }
        }

        // ── 승리
        void OnGeneralDown()
        {
            flow.GeneralDefeated();
            HitStop.Do(1.3f, 0.25f); SynthSfx.Play(SynthSfx.Kind.Slam, 0.8f, 0.7f); ThirdPersonCamera.Shake(0.4f, 1.1f);
            if (general != null) SparkBurst.Spawn(general.transform.position + Vector3.up * 1.4f, Vector3.up, 60, 7f, new Color(0.75f, 0.93f, 1f));   // 얼음 갑옷이 산산이
            Toast.Show("서릿발 장군: 크윽… 이 서릿발이… 꼬마와 고래 떼에게…!");
        }
        void Win()
        {
            live = false; trackerLine = null; Quests.Refresh();
            foreach (var r in rebels) if (r != null && r.IsAlive) Surrender(r);
            if (RebelsAlive() > 0 || rebels.Count > 0) StartCoroutine(SurrenderLines());
            if (!EmperorDuck.HasItem("frost_key")) EmperorDuck.Give("frost_key");
            Quests.AnnounceNow("반란 진압!", "서릿발 장군이 쓰러지자 반란 하프들이 창을 내려놓았다");
            ThirdPersonCamera.Shake(0.2f, 0.6f);
            StartCoroutine(VictoryTalk());
        }
        static void Surrender(CharacterStats r)
        {
            r.team = Team.Player;
            if (r.TryGetComponent<EnemyBrain>(out var br)) br.enabled = false;
            if (r.TryGetComponent<EnemyCombatController>(out var ec)) { ec.Hold(); ec.showBossBar = false; }
            var an = r.GetComponentInChildren<Animator>(); if (an != null && an.HasState(0, Animator.StringToHash("Sad"))) an.CrossFadeInFixedTime("Sad", 0.2f);
            r.epithet = "항복";
        }
        static readonly string[] SurrenderSay =
        {
            "반란 하프 병사: 자, 장군님이 쓰러지셨다…!", "반란 하프 병사: 창을 내려라… 우리가 졌다.", "반란 하프 병사: 끼룩 전쟁은… 이제 끝난 건가…",
        };
        IEnumerator SurrenderLines()
        {
            foreach (var l in SurrenderSay) { float t = 0f; while (t < 0.8f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; } if (Current != this) yield break; Toast.Show(l); }
        }
        IEnumerator VictoryTalk()
        {
            float t = 0f; while (t < 2.5f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            var ui = UI.UIRoot.Instance; var queen = ci.Queen;
            if (ui == null || !ui.StartDialogue(RebellionStory.Victory(queen, this))) Finish();
            t = 0f; while (t < 6f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            foreach (var r in rebels) if (r != null) { SparkBurst.Spawn(r.transform.position + Vector3.up * 0.6f, Vector3.up, 8, 2f, new Color(0.8f, 0.85f, 1f)); Destroy(r.gameObject); }
            rebels.Clear();
        }
        /// <summary>여왕에게 열쇠를 바침 — 퀘스트 완료 · 고래 석방 · 「세 나라의 약속」, 고래들은 정문으로 바다를 향해(대화의 선택지가 부름).</summary>
        public bool Finish()
        {
            if (!Conclude()) return false;
            Vector3 door = ci.Mark("Mark_ExitDoor", ci.transform.position); int i = 0;
            foreach (var a in allies) if (a != null) a.Leave(door, a.kind == RebellionMath.Ally.Dolphin ? 0.1f + 0.06f * i++ : 99f);
            return true;                                                                                    // 대화가 닫히면 WhaleSeaRelease 가 암전 속에서 Shutdown → 선착장 연출
        }
        /// <summary>서릿발 열쇠를 여왕에게 바침 → 「서릿발의 반란」 완료 · 고래 석방(whales_freed) · 「세 나라의 약속」. 난전 없이(이전 저장) 여왕 대화에서도 부름.</summary>
        public static bool Conclude()
        {
            var fk = Quests.Get(Quests.FrostKey); if (fk != null && Quests.Log.IsActive(fk.id) && !Quests.TurnIn(fk)) return false;
            var ci = CastleInterior.Instance; if (ci != null) ci.FreeWhales();
            WhaleSeaRelease.Queue();                                                                       // 대화가 닫히면: 고래 떼가 선착장 다리 끝에서 바다로
            var tp = Quests.Get(Quests.TriplePact); if (tp != null && !Quests.Log.IsDone(tp.id) && !Quests.Log.IsActive(tp.id)) Quests.Accept(tp);
            return true;
        }
        /// <summary>난전을 치움(승리 뒤 WhaleSeaRelease 의 암전 속): 남은 유닛 · 간수 제자리 · 노역장에 삐진 장군.</summary>
        public void Shutdown()
        {
            ClearUnits(); ci.ShowJailer(true); Current = null; trackerLine = null; ci.SpawnFrostGeneral(); Destroy(gameObject);
        }

        // ── 패배 · 다시
        void Lose()
        {
            live = false; trackerLine = null; Quests.Refresh();
            foreach (var r in rebels) if (r != null && r.TryGetComponent<EnemyBrain>(out var br)) { br.enabled = false; if (r.TryGetComponent<EnemyCombatController>(out var ec)) ec.Hold(); }
            if (general != null && general.TryGetComponent<EnemyBrain>(out var gb)) gb.enabled = false;
            foreach (var a in allies) if (a != null && !a.Down) a.enabled = false;
            Quests.AnnounceNow("패배…", $"고래가 {RebellionMath.LoseAt}마리 이하 — 고래들이 다시 붙잡혔다");
            HitStop.Do(0.9f, 0.3f); SynthSfx.Play(SynthSfx.Kind.Rumble, 0.6f, 0.7f); ThirdPersonCamera.Shake(0.22f, 0.8f);
            StartCoroutine(LoseTalk());
        }
        /// <summary>반란군 환호 → 남은 고래들이 하나씩 끌려감 → 간수의 재도전 대화.</summary>
        IEnumerator LoseTalk()
        {
            foreach (var r in rebels)
            {
                if (r == null || !r.IsAlive) continue; var an = r.GetComponentInChildren<Animator>();
                if (an != null && an.HasState(0, Animator.StringToHash("Shout"))) an.CrossFadeInFixedTime("Shout", 0.15f);
            }
            if (general != null) general.Play("Shout");
            Toast.Show("반란 하프 병사: 와아아! 고래들을 다시 감방으로!");
            float t = 0f; while (t < 1.4f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            foreach (var a in allies)
            {
                if (a == null || a.Down || a.kind != RebellionMath.Ally.Dolphin) continue;
                SparkBurst.Spawn(a.transform.position + Vector3.up * 0.5f, Vector3.up, 10, 2.5f, new Color(0.85f, 0.3f, 0.25f)); Destroy(a.gameObject);
                t = 0f; while (t < 0.3f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            }
            Toast.Show("끼룩… 끼룩… (고래들이 감방으로 끌려간다)");
            t = 0f; while (t < 1.2f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            var ui = UI.UIRoot.Instance; if (ui == null || !ui.StartDialogue(RebellionStory.Retry(this, act))) RequestRetry();
        }
        public void RequestRetry() { pendingRetry = true; }
        public void RequestQuit() { pendingQuit = true; }
        void Retry()
        {
            SceneFader.Cover(() =>
            {
                ClearUnits(); jailerUp = true;
                if (playerStats != null) { playerStats.Heal(playerStats.maxHealth); playerStats.StaggerGauge.Reset(); }
                int w = flow.RetryWhales;
                if (act == 0) { Vector3 dc = ci.Mark("Mark_DungeonCenter", ci.transform.position); Warp(dc, ci.Mark("Mark_ExitGate", dc + Vector3.forward)); }
                else { Vector3 hc = ci.Mark("Mark_HallCenter", ci.transform.position), throne = ci.Mark("Mark_Throne", hc + Vector3.forward * 12f); Warp(Vector3.Lerp(hc, throne, 0.3f), ci.Mark("Mark_ExitDoor", hc)); }
                StartAct(act, w, 3f); if (act == 0) StartCoroutine(Alarm());
                Quests.AnnounceNow(act == 0 ? "재도전 — 1막 노역장" : "재도전 — 2막 알현실", $"고래 {w}마리와 함께 다시!");
            });
        }
        void Quit()
        {
            SceneFader.Cover(() =>
            {
                ClearUnits(); ci.ShowJailer(true); ci.RespawnPrisoners();
                Toast.Show("반란군이 노역장을 차지했다… 간수 하프에게 말하면 다시 막으러 갈 수 있다");
                Destroy(gameObject);
            });
        }
    }
}
