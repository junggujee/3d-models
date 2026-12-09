using System.Collections.Generic;
using UnityEngine;

namespace MoominAction.UI
{
    /// <summary>
    /// 테스트 도구(사용자 요청 — backup/TEST_GUIDE.md §7). **에디터 · 개발 빌드에서만** GameManager 가 만듦(정식 빌드엔 없음).
    ///  · F12 또는 ` = 패널 열기/닫기(게임 멈춤 · 커서) · F9 = 무적 · F10 = 한 방(적 피해 ×20) — 패널 없이도
    ///  · 치트: 회복 · 레벨 +1 · 금화 · 주변 적 처치 · 장비 전부
    ///  · 순간이동: 마을 · 대장간 · 선착장 · 용궁 · 알현실 · 도서관 · 노역장 · 동굴 · 천상국 섬/메인홀
    ///  · 이야기 단계 건너뛰기(Crafting/DebugStageMath — 앞으로만, 지금 상태를 붙잡아 장면을 다시 열어 세계가 기록에 맞게 다시 섬. 저장 파일은 건드리지 않음)
    ///  · 연출 바로 보기: 서릿발의 반란 · 고래 방류 · 베타 엔딩 · 프롤로그
    /// 디버그 기능을 쓰면 기록 "debug_used" 가 남음(저장하면 파일에도 — 테스트 세이브 구분). 무적·한 방은 저장되지 않음.
    /// 그림은 IMGUI(OnGUI) — 테스트용이라 꾸미지 않음.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        static DebugPanel inst; static int closedFrame = -1;
        /// <summary>UIRoot 가 메뉴 입력을 건너뛸 때(패널이 열렸거나 이번 프레임에 Esc 로 닫힘).</summary>
        public static bool Blocking => (inst != null && inst.open) || closedFrame == Time.frameCount;

        bool open, pausedByMe; Vector2 scroll; int confirmStage = -1; GUIStyle box, head, btn, on, note; string last = "";

        public static void Ensure()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (inst != null) return;
            inst = new GameObject("DebugPanel").AddComponent<DebugPanel>();
#endif
        }
        void OnDestroy() { if (inst == this) { if (open && pausedByMe) UIState.SetPaused(false); inst = null; } }

        void Update()
        {
            if (InputAdapter.DebugGodPressed()) ToggleGod();
            if (InputAdapter.DebugOneHitPressed()) ToggleOneHit();
            if (open)
            {
                if (InputAdapter.DebugPanelPressed() || InputAdapter.CancelPressed()) Close();
                return;
            }
            if (InputAdapter.DebugPanelPressed() && CanOpen()) Open();
        }
        static bool CanOpen() => !SceneFader.Busy && !UIState.Paused && !BetaEnding.Showing && !LegendScroll.Showing && GameManager.Instance != null && GameManager.Instance.player != null;
        void Open() { open = true; confirmStage = -1; pausedByMe = true; UIState.SetPaused(true); }
        void Close() { open = false; confirmStage = -1; closedFrame = Time.frameCount; if (pausedByMe) { pausedByMe = false; UIState.SetPaused(false); } }

        // ── 공통
        static CharacterStats Player => GameManager.Instance != null ? GameManager.Instance.player : null;
        static Inventory Bag => Player != null && Player.TryGetComponent<Inventory>(out var b) ? b : null;
        static void Used() => EmperorDuck.Mark(DebugStageMath.UsedId);
        void Say(string m) { last = m; Toast.Show("[테스트] " + m); Debug.Log("[테스트] " + m); }

        void ToggleGod() { DebugCheats.God = !DebugCheats.God; Used(); Say("무적 " + (DebugCheats.God ? "켬" : "끔")); }
        void ToggleOneHit() { DebugCheats.OneHit = !DebugCheats.OneHit; Used(); Say("한 방(적 피해 ×" + DebugStageMath.OneHitMultiplier + ") " + (DebugCheats.OneHit ? "켬" : "끔")); }

        void Heal()
        {
            var p = Player; if (p == null || !p.IsAlive) return; Used();
            p.Heal(p.maxHealth); p.ChangeSanity(p.maxSanity - p.currentSanity, "테스트"); p.StaggerGauge.Reset();
            if (p.TryGetComponent<Stamina>(out var st)) st.Restore(st.max);
            Say("체력 · 정신력 · 스태미나 가득");
        }
        void LevelUp()
        {
            var p = Player; if (p == null || !p.TryGetComponent<Experience>(out var xp)) return; Used();
            xp.Gain(System.Math.Max(1, xp.ToNext - xp.exp)); Say("레벨 " + xp.level);
        }
        void Gold() { var b = Bag; if (b == null) return; Used(); b.AddGold(1000); Say("금화 +1000"); }
        void KillNearby()
        {
            var p = Player; if (p == null) return; Used(); int n = 0;
#if UNITY_2023_1_OR_NEWER
            var all = FindObjectsByType<EnemyCombatController>(FindObjectsSortMode.None);
#else
            var all = FindObjectsOfType<EnemyCombatController>();
#endif
            foreach (var e in all)
            {
                if (e == null || !e.TryGetComponent<CharacterStats>(out var s) || !s.IsAlive || s.team != Team.Enemy) continue;
                if ((s.transform.position - p.transform.position).sqrMagnitude > 60f * 60f) continue;
                s.TakeDamage(s.currentHealth + s.barrier + 1f, s.transform.position + Vector3.up, Vector3.zero); n++;
            }
            Say($"주변 60m 적 {n}마리 처치");
        }
        void GiveAllGear()
        {
            var b = Bag; if (b == null) return; Used(); int n = 0;
            foreach (var d in ItemDatabase.All)
            {
                if (d.type != ItemType.Weapon && d.type != ItemType.Armor && d.type != ItemType.Artifact) continue;
                if (EmperorDuck.Owns(d.id)) continue;
                int left = b.Add(d.id, 1, silent: true); if (left > 0) ItemPickup.Spawn(d.id, left, b.transform.position + Vector3.up * 0.5f); n++;
            }
            Say($"장비 {n}개 지급(가방이 차면 발밑에)");
        }
        void Give(string id, int count)
        {
            var b = Bag; if (b == null) return;
            int have = b.Count(id); if (have >= count) return;
            int left = b.Add(id, count - have, silent: true); if (left > 0) ItemPickup.Spawn(id, left, b.transform.position + Vector3.up * 0.5f);
        }

        // ── 순간이동
        static bool Place(string where, out Vector3 at, out Vector3 look)
        {
            at = look = Vector3.zero; var ci = CastleInterior.Instance; var sk = SkyKingdom.Instance; var sea = Seaside.Instance; var bc = BearCave.Instance;
            switch (where)
            {
                case "village": { var sp = GameObject.Find("PlayerSpawn"); if (sp == null) return false; at = sp.transform.position; look = at + sp.transform.forward; return true; }
                case "smithy": { var s = Smithy.Instance; if (s == null) return false; at = s.Mark("Mark_Yard", s.Center); look = s.Center; return true; }
                case "dock": if (sea == null) return false; at = sea.Dock; look = sea.HarborSea; return true;
                case "palace": { var pl = Palace.Instance; if (pl == null) return false; at = pl.Mark("Mark_DomeCenter", pl.Center) + Vector3.right * 3f; look = pl.Center; return true; }
                case "hall": if (ci == null) return false; at = ci.Mark("Mark_Arrive", ci.transform.position); look = ci.Mark("Mark_Throne", at + Vector3.forward); return true;
                case "library": if (ci == null || !CastleInterior.InLibrary(ci.Mark("Mark_LibraryCenter", Vector3.zero))) return false; { var lb = ci.Mark("Mark_Librarian", Vector3.zero); look = lb; at = lb + (ci.Mark("Mark_LibrarianLook", lb + Vector3.left) - lb).normalized * 3f; return true; }
                case "dungeon": if (ci == null || !CastleInterior.InDungeon(ci.Mark("Mark_DungeonCenter", Vector3.zero))) return false; { var j = ci.Mark("Mark_Jailer", Vector3.zero); look = j; at = j + (ci.Mark("Mark_DungeonCenter", j + Vector3.left) - j).normalized * 3f; return true; }
                case "cave": if (bc == null) return false; at = bc.Mark("Mark_CaveArrive", bc.Mark("Mark_CaveCenter_2", bc.transform.position)); look = bc.Mark("Mark_CaveArriveLook", at + Vector3.right); return true;
                case "sky": if (sk == null) return false; at = sk.Mark("Mark_GateFront", sk.transform.position); look = sk.Mark("Mark_GateLook", at + Vector3.forward); return true;
                case "skyhall": if (sk == null) return false; at = sk.Mark("Mark_InArrive", sk.transform.position); look = sk.Mark("Mark_InArriveLook", at + Vector3.forward); return true;
            }
            return false;
        }
        bool Teleport(string where, string label)
        {
            var p = Player; if (p == null) return false;
            if (!Place(where, out var at, out var look) || at == Vector3.zero) { Say(label + ": 장소를 찾지 못함(그 지역이 아직 안 만들어졌거나 모델 없음)"); return false; }
            Used(); var t = p.transform;
            bool hadCc = t.TryGetComponent<CharacterController>(out var cc) && cc.enabled; if (hadCc) cc.enabled = false;
            Vector3 f = look - at; f.y = 0;
            t.SetPositionAndRotation(at + Vector3.up * 0.1f, f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f) : t.rotation);
            if (hadCc) cc.enabled = true; Physics.SyncTransforms();
            var pet = PetSeal.Current; if (pet != null && pet.command == PetCommand.Follow) pet.WarpNear(t.position - t.forward * 1.5f);
            Say("이동 — " + label); return true;
        }

        // ── 이야기 단계: 기록을 앞으로 → 지금 상태를 붙잡아 장면 다시 열기(세계가 기록에 맞게 다시 섬)
        void JumpStage(int k)
        {
            var give = new List<(string id, int n)>();
            int changed = DebugStageMath.Apply(Quests.Log, k, give);
            foreach (var (id, n) in give)
            {   // 장비(날개 등)는 장착 중이어도 가진 것 · 그 밖은 모자란 만큼만 채움
                var def = ItemDatabase.Get(id); bool gear = def != null && (def.type == ItemType.Weapon || def.type == ItemType.Armor || def.type == ItemType.Artifact);
                if (gear && EmperorDuck.Owns(id)) continue;
                Give(id, n);
            }
            Used();
            var d = SaveSystem.Capture(); if (d == null) { Say("상태를 붙잡지 못함"); return; }
            Say($"{DebugStageMath.Stages[k].name} — 기록 {changed}개 바뀜 · 장면 다시 여는 중");
            Close(); SaveSystem.Pending = d; SceneFader.Load(SaveSystem.GameScene);
        }

        // ── 연출 바로 보기
        void StartRebellion()
        {
            if (CastleInterior.Instance == null) { Say("성 안이 없음"); return; }
            if (RebellionBattle.Running) { Say("이미 반란 중"); return; }
            DebugStageMath.Complete(Quests.Log, Quests.WhaleRelease);
            if (!Quests.Log.IsDone(Quests.FrostKey)) Quests.Log.Accept(Quests.FrostKey);
            if (!Teleport("dungeon", "노역장")) return;
            if (Quests.Log.IsDone(Quests.WhalesFreed)) Say("주의: 고래를 이미 풀어 준 기록이 있어 장면이 어색할 수 있음");
            Close(); RebellionBattle.PendingStart = true;   // 대화가 닫힌 것처럼 CastleInterior.Update 가 시작
        }
        void ReleaseWhales()
        {
            if (RebellionBattle.Running) { Say("반란 중엔 장군을 먼저(또는 패배 뒤)"); return; }
            if (!Quests.Log.IsDone(Quests.FrostKey)) { DebugStageMath.Complete(Quests.Log, Quests.WhaleRelease); Quests.Log.Accept(Quests.FrostKey); Give("frost_key", 1); }
            Used(); Close();
            if (!RebellionBattle.Conclude()) Say("고래 방류를 시작하지 못함(열쇠 건네기 실패)");
        }
        void ReplayEnding() { Used(); Close(); BetaEnding.Play(); }
        void Prologue() { Used(); Close(); LegendScroll.PlayAll(); }

        // ── 화면
        void Styles()
        {
            if (box != null) return;
            var f = UITheme.BodyFont;
            box = new GUIStyle(GUI.skin.box) { font = f, fontSize = 20, alignment = TextAnchor.UpperLeft, padding = new RectOffset(16, 16, 12, 12) };
            head = new GUIStyle(GUI.skin.label) { font = f, fontSize = 22, fontStyle = FontStyle.Normal }; head.normal.textColor = new Color(1f, 0.85f, 0.45f);
            note = new GUIStyle(GUI.skin.label) { font = f, fontSize = 17, wordWrap = true }; note.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            btn = new GUIStyle(GUI.skin.button) { font = f, fontSize = 18, wordWrap = true };
            on = new GUIStyle(btn); on.normal.textColor = on.hover.textColor = new Color(0.4f, 1f, 0.5f);
        }
        void OnGUI()
        {
            if (DebugCheats.God || DebugCheats.OneHit)
            {   // 켜진 치트는 패널을 닫아도 화면 위에 작게
                Styles(); string s = (DebugCheats.God ? "무적 " : "") + (DebugCheats.OneHit ? "한 방" : "");
                GUI.Label(new Rect(Screen.width * 0.5f - 120, 6, 240, 30), "[테스트] " + s, head);
            }
            if (!open) return;
            Styles();
            float sc = Screen.height / 1080f; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float w = 760f, h = 1000f, x = Screen.width / sc - w - 30f;
            GUI.Box(new Rect(x, 40, w, h), "", box);
            GUILayout.BeginArea(new Rect(x + 16, 52, w - 32, h - 24));
            GUILayout.Label("테스트 도구  (F12 / ` 닫기 · 에디터·개발 빌드 전용)", head);
            GUILayout.Label("쓰면 기록 debug_used 가 남음 → 원래 플레이 슬롯에 저장하지 말 것. 이야기 단계는 앞으로만, 저장 파일은 건드리지 않음.", note);
            int reached = DebugStageMath.Reached(Quests.Log);
            GUILayout.Label("지금 이야기 단계: " + (reached < 0 ? "① 전(처음)" : DebugStageMath.Stages[reached].name) + (last.Length > 0 ? "   ·   " + last : ""), note);
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("치트", head);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("무적 [F9] " + (DebugCheats.God ? "켜짐" : "꺼짐"), DebugCheats.God ? on : btn, GUILayout.Height(44))) ToggleGod();
            if (GUILayout.Button("한 방 [F10] " + (DebugCheats.OneHit ? "켜짐" : "꺼짐"), DebugCheats.OneHit ? on : btn, GUILayout.Height(44))) ToggleOneHit();
            GUILayout.EndHorizontal();
            Row(("회복", Heal), ("레벨 +1", LevelUp), ("금화 +1000", Gold));
            Row(("주변 적 처치", KillNearby), ("장비 전부 지급", GiveAllGear), ("민미 날개", () => { Used(); Give(FlightMath.WingsId, 1); Say("민미 날개(장신구 칸에 장착 → V)"); }));

            GUILayout.Label("순간이동", head);
            Row(("마을 시작점", () => Teleport("village", "마을")), ("대장간", () => Teleport("smithy", "대장간")), ("선착장", () => Teleport("dock", "선착장")));
            Row(("용궁", () => Teleport("palace", "용궁")), ("알현실", () => Teleport("hall", "알현실")), ("도서관", () => Teleport("library", "도서관")));
            Row(("노역장(간수)", () => Teleport("dungeon", "노역장")), ("곰곰이 동굴", () => Teleport("cave", "곰곰이 동굴")), ("천상국 섬", () => Teleport("sky", "천상국 섬")));
            Row(("천상국 메인홀", () => Teleport("skyhall", "천상국 메인홀")));

            GUILayout.Label("이야기 단계 건너뛰기 (두 번 눌러 확인 → 장면 다시 열림)", head);
            for (int i = 0; i < DebugStageMath.Stages.Length; i++)
            {
                var st = DebugStageMath.Stages[i]; bool past = i < reached;
                string label = (confirmStage == i ? "정말? 한 번 더 → " : "") + st.name + "  —  " + st.hint + (past ? "  (이미 지남)" : "");
                if (GUILayout.Button(label, confirmStage == i ? on : btn, GUILayout.MinHeight(40)))
                {
                    if (confirmStage == i) JumpStage(i); else confirmStage = i;
                }
            }

            GUILayout.Label("연출 바로 보기", head);
            Row(("서릿발의 반란 시작", StartRebellion), ("고래 방류(열쇠 바침)", ReleaseWhales));
            Row(("베타 엔딩 다시 보기", ReplayEnding), ("프롤로그 전설", Prologue));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.matrix = Matrix4x4.identity;
        }
        void Row(params (string label, System.Action act)[] items)
        {
            GUILayout.BeginHorizontal();
            foreach (var (label, act) in items) if (GUILayout.Button(label, btn, GUILayout.Height(44))) act();
            GUILayout.EndHorizontal();
        }
    }
}
