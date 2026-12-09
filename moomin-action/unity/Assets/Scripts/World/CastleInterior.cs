using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 하프물범 여왕의 성 — 성 안(blender/build_castle_hall.py → Resources/World/CastleHall.fbx, 맵 좌표 그대로).
    /// 지금은 알현실(왕좌의 방)만. 실내는 성 위 하늘(높이 260m)에 따로 있는 닫힌 공간이고, 바깥과는 문으로만 오감.
    ///  · 바깥 문(CastleDoor): 성 팔각 성벽 앞(맨두가 지키는 성문 안쪽). F "성 안으로" → 실내 정문 앞
    ///    맨두를 통과해야 열림(CastleGate.Passed — 꿀바른 땅콩빵). 아니면 "근위대의 허락이 필요해요"
    ///  · 실내 정문: F "성 밖으로" → 바깥 문 앞
    ///  · 충돌(CastleHall_Collision) · 스테인드글라스·촛불(이름에 Glow) · 점광원(샹들리에 3 · 창 · 왕좌) · NavMesh(실내 바닥)
    /// GameManager.Start 가 NavMesh 전에 Ensure().
    /// </summary>
    public class CastleInterior : MonoBehaviour
    {
        public static CastleInterior Instance { get; private set; }
        readonly Dictionary<string, Transform> marks = new();
        readonly List<(Light l, float baseI, float ph)> flicker = new();
        bool inited;
        public Vector3 Mark(string n, Vector3 fb) => marks.TryGetValue(n, out var t) && t != null ? t.position : fb;
        /// <summary>성 안(실내 공간 근처)에 있는가 — 장소 이름 · 웨이브 · 날씨용.</summary>
        public static bool Inside(Vector3 p) { if (Instance == null) return false; if (InDungeon(p) || InLibrary(p)) return true; var d = p - Instance.Mark("Mark_HallCenter", Instance.transform.position); return Mathf.Abs(d.y) < 40f && new Vector2(d.x, d.z).magnitude < 60f; }

        public static CastleInterior Ensure()
        {
            if (Instance != null) return Instance;
#if UNITY_2023_1_OR_NEWER
            var found = FindFirstObjectByType<CastleInterior>();
#else
            var found = FindObjectOfType<CastleInterior>();
#endif
            if (found != null) { found.Init(); return found; }
            var prefab = Resources.Load<GameObject>("World/CastleHall");
            if (prefab == null) { Debug.Log("[성 안] Resources/World/CastleHall.fbx 없음 — blender/build_castle_hall.py"); return null; }
            var go = Instantiate(prefab); go.name = "CastleHall";
            var world = GameObject.Find("World"); if (world != null) go.transform.SetParent(world.transform, false);
            var c = go.AddComponent<CastleInterior>(); c.Init(); return c;
        }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Init()
        {
            if (inited) return; inited = true; Instance = this;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Mark_") && !marks.ContainsKey(t.name)) marks[t.name] = t;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); bool collider = mf.name.StartsWith("CastleHall_Collision");
                if (collider || mf.name.StartsWith("CastleDoor"))
                {
                    var mc = mf.gameObject.GetComponent<MeshCollider>(); if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                }
                if (collider && r != null) r.enabled = false;
                else if (r != null && mf.name.StartsWith("CastleHall")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // 실내는 그림자 대신 등불 빛
            }
            CastleTextures.Apply(gameObject, CastleTextures.Hall);                                  // 대리석 · 금박 카펫 · 나무(tools/castle_texture_art.py)
            Seaside.GlowLamps(gameObject);
            Physics.SyncTransforms();
            Vector3 hc = Mark("Mark_HallCenter", transform.position);
            NavMeshBaker.Extra.Add(new Bounds(hc + Vector3.up * 4f, new Vector3(70f, 14f, 70f)));
            for (int i = 1; i <= 3; i++) AddLight(Mark("Mark_Chandelier_" + i, hc + Vector3.up * 12f), new Color(1f, 0.82f, 0.6f), 26f, 2.4f, true);
            AddLight(Mark("Mark_Window", hc), new Color(0.65f, 0.75f, 1f), 30f, 1.8f, false);
            AddLight(Mark("Mark_ThroneSeat", hc) + Vector3.up * 4f, new Color(1f, 0.9f, 0.7f), 16f, 1.6f, false);
            BuildDoors();
            BuildDungeon();
            BuildLibrary();
        }

        void Start() { SpawnQueen(); SpawnJailer(); if (!Quests.Log.IsDone(Quests.WhalesFreed)) SpawnDolphins(); SpawnLibrarian(); SpawnFrostGeneral(); }

        // ── 왕궁 도서관(알현실 위 2층 — blender/build_castle_library.py, 사용자 참고 그림 구조): 본당 + 가로 홀 + 열람실 3 · 2층 회랑 · 계단 3
        //    알현실 입구 벽 옆 계단 문(LibraryHallDoor) ↔ 도서관 초록 양문 · 사서 책갈피(책상 뒤) · 전설의 책 자리 Mark_Book_1..5
        GameObject library; Npc librarian;
        static readonly string[] LibraryTextures = { "Damask", "Tile", "Carpet", "Books" };
        void BuildLibrary()
        {
            var prefab = Resources.Load<GameObject>("World/CastleLibrary");
            if (prefab == null) { Debug.Log("[성 안] Resources/World/CastleLibrary.fbx 없음 — blender/build_castle_library.py"); return; }
            library = Instantiate(prefab, transform.parent); library.name = "CastleLibrary";
            foreach (var t in library.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Mark_") && !marks.ContainsKey(t.name)) marks[t.name] = t;
            var texMats = new Dictionary<string, Material>();
            foreach (var mf in library.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); bool col = mf.name.Contains("_Collision");
                if (col)
                {
                    var mc = mf.gameObject.GetComponent<MeshCollider>(); if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                    if (r != null) r.enabled = false; continue;
                }
                if (r == null) continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var ms = r.sharedMaterials; bool any = false;
                for (int i = 0; i < ms.Length; i++)                                                       // 다마스크 벽지 · 타일 · 카펫 · 책등 그림(tools/library_art.py)
                {
                    if (ms[i] == null) continue;
                    foreach (var tn in LibraryTextures)
                    {
                        if (!ms[i].name.StartsWith("Lib_" + tn)) continue;
                        if (!texMats.TryGetValue(tn, out var m))
                        {
                            m = new Material(ms[i]); var tex = Resources.Load<Texture2D>("World/Library/" + tn);
                            if (tex != null) { tex.wrapMode = TextureWrapMode.Repeat; m.mainTexture = tex; m.color = Color.white; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white); }
                            texMats[tn] = m;
                        }
                        ms[i] = m; any = true; break;
                    }
                }
                if (any) r.sharedMaterials = ms;
            }
            CastleTextures.Apply(library, CastleTextures.Library);                                    // 짙은 나무 · 양피지
            Seaside.GlowLamps(library); Physics.SyncTransforms();
            Vector3 lc = Mark("Mark_LibraryCenter", library.transform.position);
            NavMeshBaker.Extra.Add(new Bounds(lc + Vector3.up * 5f, new Vector3(100f, 16f, 100f)));
            for (int i = 1; i <= 10; i++) AddLight(Mark("Mark_Chandelier_" + i, lc + Vector3.up * 8f), new Color(1f, 0.85f, 0.62f), 20f, 2.2f, true);
            var hall = new GameObject("LibraryStair_Up").AddComponent<SeaGate>(); hall.transform.SetParent(transform, true); hall.signHeight = 5.6f;
            Vector3 hs = Mark("Mark_HallStair", transform.position), hsl = Mark("Mark_HallStairLook", hs + Vector3.right);
            hall.Configure(hs, Mark("Mark_Arrive", lc), Mark("Mark_ArriveLook", lc), "F   계단으로 2층 도서관에 올라가기", "왕궁 도서관", false);
            hall.arriveText = "구래성 왕궁 도서관 — 쉿, 발소리는 작게"; hall.onArrive = () => Quests.AnnounceNow("왕궁 도서관", "구래성 2층");
            var down = new GameObject("LibraryStair_Down").AddComponent<SeaGate>(); down.transform.SetParent(library.transform, true); down.signHeight = 5.2f;
            down.Configure(Mark("Mark_ExitDoor", lc), hs, hsl, "F   알현실로 내려가기", "알현실", false);
            down.arriveText = "알현실로 내려왔다";
            for (int i = 0; i < RainbowLegend.Chapters.Length && i < 5; i++)                              // 전설의 책 5권(퀘스트 중에만 보이고 빛남 — LegendBook)
                LegendBook.Spawn(i, Mark("Mark_Book_" + (i + 1), lc), Quaternion.Euler(0f, 37f * i, 0f), library.transform);
        }
        void SpawnLibrarian()
        {
            var gm = GameManager.Instance; if (library == null || gm == null || gm.npcPrefab == null || librarian != null) return;
            Vector3 at = Mark("Mark_Librarian", library.transform.position), look = Mark("Mark_LibrarianLook", at + Vector3.left) - at; look.y = 0;
            var go = Instantiate(gm.npcPrefab, at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, library.transform); go.name = "NPC_사서책갈피";
            if (go.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var ag)) ag.enabled = false;            // 책상 뒤에서 움직이지 않음
            if (!go.TryGetComponent<Npc>(out var npc)) npc = go.AddComponent<Npc>();
            npc.npcName = "사서 책갈피"; npc.portrait = "librarian"; npc.place = "구래성 · 왕궁 도서관"; npc.story = LibrarianStory.Build; npc.questId = Quests.LegendBooks;
            npc.wanderRadius = 0f; npc.interactRange = 3.4f; npc.scarfColor = new Color(0.16f, 0.45f, 0.27f); npc.ApplyLook();
            NpcAccessory.Attach(go, "Npc/LibrarianSpecs", "head"); NpcAccessory.Attach(go, "Npc/LibrarianBook", "body");   // 둥근 금테 안경·베레모·깃펜 · 품에 안은 책(blender/build_joraeng.py --librarian)
            librarian = npc;
        }
        /// <summary>왕궁 도서관 안에 있는가(장소 이름 · 웨이브).</summary>
        public static bool InLibrary(Vector3 p) { if (Instance == null || Instance.library == null) return false; var d = p - Instance.Mark("Mark_LibraryCenter", p); return d.y > -4f && d.y < 18f && Mathf.Abs(d.x) < 50f && Mathf.Abs(d.z) < 50f; }

        /// <summary>돌고래 죄수 20: 노역장에서 곡괭이질 7 · 분주히 통통 6 · 감방에 박혀 있음 7(Mark_Cell_*).</summary>
        void SpawnDolphins()
        {
            var gm = GameManager.Instance; if (dungeon == null || gm == null || gm.dolphinPrefab == null) return;
            var rocks = new List<Transform>(); var cells = new List<Transform>();
            foreach (var t in dungeon.GetComponentsInChildren<Transform>(true)) { if (t.name == "MineRock") rocks.Add(t); else if (t.name.StartsWith("Mark_Cell_")) cells.Add(t); }
            Vector3 dc = Mark("Mark_DungeonCenter", dungeon.transform.position); int no = 101;
            void One(DolphinPrisoner.Mode m, Vector3 at, Transform rock)
            {
                var go = Instantiate(gm.dolphinPrefab, at, Quaternion.Euler(0, Random.Range(0f, 360f), 0), dungeon.transform); go.name = "Dolphin_" + no;
                go.AddComponent<DolphinPrisoner>().Setup(m, no++, at, rock);
            }
            for (int i = 0; i < 7 && rocks.Count > 0; i++) { var rk = rocks[(i * 2 + 1) % rocks.Count]; One(DolphinPrisoner.Mode.Mine, rk.position + new Vector3(Mathf.Cos(i * 2.1f), 0, Mathf.Sin(i * 2.1f)) * 1.3f, rk); }
            for (int i = 0; i < 6; i++) One(DolphinPrisoner.Mode.Busy, dc + new Vector3(Random.Range(-14f, 14f), 0.05f, Random.Range(-6f, 4f)), null);
            for (int i = 0; i < 7 && i < cells.Count; i++) One(DolphinPrisoner.Mode.Caged, cells[i].position, null);
        }

        // ── 하프물범 여왕: 조랭하프(GameManager.npcPrefab) × 1.8 + 왕관·망토·보석 지팡이(Resources/Npc/Queen*) · 왕좌 계단 위
        public const float QueenScale = 1.8f;
        /// <summary>여왕이 "지하감옥으로 가라" 한 뒤 — 대화창이 닫히면 끌려감.</summary>
        [System.NonSerialized] public bool pendingDungeon;
        /// <summary>여왕이 "노역장으로 보내 주마" 한 뒤 — 대화창이 닫히면 손님으로 내려감(VisitDungeon).</summary>
        [System.NonSerialized] public bool pendingVisit;
        public Npc Queen { get; private set; }
        void SpawnQueen()
        {
            var gm = GameManager.Instance; if (gm == null || gm.npcPrefab == null || Queen != null) return;
            Vector3 at = Mark("Mark_Throne", transform.position), look = Mark("Mark_Arrive", at - Vector3.right) - at; look.y = 0;
            var go = Instantiate(gm.npcPrefab, at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity); go.name = "NPC_하프물범여왕";
            go.transform.localScale = Vector3.one * QueenScale;
            if (go.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var ag)) ag.enabled = false;            // 왕좌 앞에서 움직이지 않음
            if (!go.TryGetComponent<Npc>(out var npc)) npc = go.AddComponent<Npc>();
            npc.npcName = "하프물범 여왕"; npc.portrait = "queen"; npc.place = "하프물범 여왕의 성"; npc.story = QueenStory.Build; npc.questId = Quests.QueenLamps;
            npc.wanderRadius = 0f; npc.interactRange = 4.2f; npc.scarf = false; npc.ApplyLook();
            foreach (var part in new[] { ("Npc/QueenCrown", "head"), ("Npc/QueenCape", "body"), ("Npc/QueenScepter", "flip.R") }) NpcAccessory.Attach(go, part.Item1, part.Item2);
            var pattern = Resources.Load<Texture2D>("Npc/QueenPattern");                                   // 여왕이 좋아하는 무늬(사용자 사진 → tools/queen_pattern.py)
            if (pattern != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.materials; bool hit = false;
                    for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.StartsWith("Queen_Velvet")) { ms[i].mainTexture = pattern; ms[i].color = Color.white; hit = true; }
                    if (hit) r.materials = ms;
                }
            Seaside.GlowLamps(go);                                                                          // 지팡이 사파이어 빛
            Queen = npc;
        }

        // ── 지하감옥 + 광산 노역장: 여왕에게 고래 말을 하면 끌려감 → 간수가 감방 문을 열고 곡괭이를 줌
        //    → 바위를 캐서 돌덩이 MineMath.Quota 개 → 간수에게 내면 출구 쇠창살이 올라감 → 계단으로 알현실
        Vector3 gateBase; GameObject dungeon; Transform cellDoor, exitGate; float doorOpen, doorTarget, gateOpen, gateTarget, openCellAt = -1f;
        /// <summary>노역 중(할당량을 아직 안 냄).</summary>
        public bool Imprisoned { get; private set; }
        Npc jailer;
        void BuildDungeon()
        {
            var prefab = Resources.Load<GameObject>("World/CastleDungeon");
            if (prefab == null) { Debug.Log("[성 안] Resources/World/CastleDungeon.fbx 없음 — blender/build_castle_dungeon.py"); return; }
            dungeon = Instantiate(prefab, transform.parent); dungeon.name = "CastleDungeon";
            CastleTextures.Apply(dungeon, CastleTextures.Dungeon);                                  // 젖은 돌 · 녹슨 쇠 · 나무
            Transform template = null; var rockMarks = new List<Transform>();
            foreach (var t in dungeon.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Mark_") && !marks.ContainsKey(t.name)) marks[t.name] = t;
                if (t.name.StartsWith("Mark_Rock_")) rockMarks.Add(t);
                if (t.name == "DungeonCellDoor") cellDoor = t; else if (t.name == "DungeonExitGate") exitGate = t; else if (t.name == "MineRock_Template") template = t;
            }
            foreach (var mf in dungeon.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); bool col = mf.name.Contains("_Collision");
                if (col || mf.name == "DungeonCellDoor" || mf.name == "DungeonExitGate" || mf.name == "MineRock_Template")
                {
                    var mc = mf.gameObject.GetComponent<MeshCollider>(); if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                }
                if (col && r != null) r.enabled = false;
            }
            Seaside.GlowLamps(dungeon); if (exitGate != null) gateBase = exitGate.localPosition;
            if (template != null)
            {
                foreach (var m in rockMarks) { var rk = Instantiate(template.gameObject, m.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0), dungeon.transform); rk.name = "MineRock"; rk.transform.localScale = Vector3.one * Random.Range(0.9f, 1.2f); rk.AddComponent<MineRock>(); }
                template.gameObject.SetActive(false);
            }
            Vector3 dc = Mark("Mark_DungeonCenter", dungeon.transform.position);
            NavMeshBaker.Extra.Add(new Bounds(dc + Vector3.up * 3f, new Vector3(56f, 14f, 40f)));
            for (int i = 1; i <= 6; i++) AddLight(Mark("Mark_Torch_" + i, dc), new Color(1f, 0.6f, 0.3f), 8f, 1.5f, true);
            for (int i = 1; i <= 8; i++) AddLight(Mark("Mark_Lantern_" + i, dc), new Color(1f, 0.72f, 0.4f), 10f, 1.6f, true);
            AddLight(Mark("Mark_Chandelier", dc), new Color(1f, 0.65f, 0.35f), 18f, 2.2f, true);
            for (int i = 1; i <= 3; i++)                                                                   // 노을빛: 천장 창살 틈에서 비스듬히 내리쬠
            {
                var sl = new GameObject("SunsetLight").AddComponent<Light>(); sl.transform.SetParent(dungeon.transform, true);
                sl.transform.position = Mark("Mark_Sunset_" + i, dc + Vector3.up * 12f); sl.transform.rotation = Quaternion.Euler(70f, 25f, 0f);
                sl.type = LightType.Spot; sl.spotAngle = 70f; sl.range = 26f; sl.intensity = 2.6f; sl.color = new Color(1f, 0.56f, 0.3f); sl.shadows = LightShadows.Soft;
            }
            BuildSunsetShafts(dc);
            var up = new GameObject("DungeonExit").AddComponent<SeaGate>(); up.transform.SetParent(dungeon.transform, true); up.signHeight = 6.5f;
            up.Configure(Mark("Mark_ExitGate", dc), Mark("Mark_Arrive", transform.position), Mark("Mark_ArriveLook", transform.position), "F   계단 올라가기", "출구", false);
            up.arriveText = "알현실로 돌아왔다…"; up.canUse = () => !Imprisoned; up.blockedText = $"쇠창살이 내려져 있다. 간수 하프에게 돌덩이 {MineMath.Quota}개를 내자";
        }
        void SpawnJailer()
        {
            var gm = GameManager.Instance; if (dungeon == null || gm == null || gm.npcPrefab == null || jailer != null) return;
            Vector3 at = Mark("Mark_Jailer", dungeon.transform.position), look = Mark("Mark_JailerLook", at + Vector3.left) - at; look.y = 0;
            var go = Instantiate(gm.npcPrefab, at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity); go.name = "NPC_간수하프";
            if (!go.TryGetComponent<Npc>(out var npc)) npc = go.AddComponent<Npc>();
            npc.npcName = "간수 하프"; npc.portrait = "jailer"; npc.place = "지하 광산 노역장"; npc.story = JailerStory.Build; npc.wanderRadius = 1.0f;
            npc.scarfColor = new Color(0.86f, 0.3f, 0.27f); npc.ApplyLook();
            NpcAccessory.Attach(go, "Npc/JailerHelmet", "head"); NpcAccessory.Attach(go, "Npc/JailerKeys", "body");
            jailer = npc;
        }
        // ── 서릿발 장군(고래 석방 반대파 보스) · 노역장 방문 · 고래 석방
        /// <summary>이미 꺾은 서릿발 장군을 삐진 NPC 로 노역장 가운데(간수 반대쪽)에 세움(F 대화 · 재대결). 처음 싸움은 반란 난전(RebellionBattle) 2막 알현실에서.</summary>
        public void SpawnFrostGeneral()
        {
            var gm = GameManager.Instance; if (dungeon == null || gm == null || FrostGeneral.Current != null || RebellionBattle.Running) return;
            bool active = Quests.Log.IsActive(Quests.FrostKey), beaten = FrostGeneral.EverDefeated; if (!beaten) return;
            GameObject pf = null; foreach (var e in gm.enemyPrefabs) if (e != null && e.name == "FrostGeneral") { pf = e; break; }
            if (pf == null) { Debug.Log("[성 안] 서릿발 장군 프리팹 없음 — blender/build_joraeng.py --frost + Moomin 메뉴"); return; }
            Vector3 dc = Mark("Mark_DungeonCenter", dungeon.transform.position), jl = Mark("Mark_Jailer", dc + Vector3.left * 6f);
            Vector3 away = dc - jl; away.y = 0; if (away.sqrMagnitude < 0.01f) away = Vector3.right; Vector3 at = dc + away.normalized * 5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = h.position;
            if (frostHome == null) { frostHome = new GameObject("FrostArena").transform; frostHome.SetParent(dungeon.transform, true); }
            frostHome.position = at;
            var go = Instantiate(pf, at, Quaternion.LookRotation(-away.normalized), dungeon.transform); go.name = "서릿발 장군";
            go.AddComponent<FrostGeneral>().Setup(frostHome, sulk: true);
            if (active) SparkBurst.Spawn(at + Vector3.up * 1.2f, Vector3.up, 20, 3f, new Color(0.7f, 0.92f, 1f));
        }
        Transform frostHome;
        // ── 서릿발의 반란(World/RebellionBattle)이 쓰는 손잡이
        public GameObject Dungeon => dungeon;
        /// <summary>감방 문 · 출구 쇠창살을 모두 엶.</summary>
        public void OpenGates() { doorTarget = 1f; gateTarget = 1f; Imprisoned = false; }
        /// <summary>돌고래 죄수를 모두 치움(난전의 아군 돌고래로 바뀜).</summary>
        public void ClearPrisoners() { if (dungeon == null) return; foreach (var dp in dungeon.GetComponentsInChildren<DolphinPrisoner>(true)) Destroy(dp.gameObject); }
        /// <summary>반란을 막지 못하고 물러났을 때 — 돌고래들이 다시 노역장에(감방 문은 열린 채).</summary>
        public void RespawnPrisoners() { if (dungeon != null && dungeon.GetComponentInChildren<DolphinPrisoner>() == null && !Quests.Log.IsDone(Quests.WhalesFreed)) SpawnDolphins(); }
        /// <summary>진짜 간수 NPC 를 숨기거나(난전 동안은 아군 간수가 대신 싸움) 다시 보임.</summary>
        public void ShowJailer(bool on) { if (jailer != null) jailer.gameObject.SetActive(on); }
        /// <summary>여왕의 허락으로 노역장에 "손님으로" 내려감 — 갇히지 않음(출구 쇠창살도 열려 있음).</summary>
        public void VisitDungeon()
        {
            if (dungeon == null) return; var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; var t = p.transform;
            Imprisoned = false; gateTarget = 1f;
            SceneFader.Cover(() =>
            {
                var cc = t.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                Vector3 dc = Mark("Mark_DungeonCenter", dungeon.transform.position), gate = Mark("Mark_ExitGate", dc), to = dc - gate; to.y = 0;
                Vector3 at = gate + (to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward) * 3f;
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = h.position;
                t.SetPositionAndRotation(at + Vector3.up * 0.05f, to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : t.rotation);
                if (cc != null) cc.enabled = true; Physics.SyncTransforms();
                if (t.TryGetComponent<PlayerController>(out var pc)) pc.ResetFall();
                var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) tpc.SnapBehind();
                Quests.AnnounceNow("지하 광산 노역장", "이번엔 손님으로 내려왔다 — 간수 하프를 찾자");
            });
        }
        /// <summary>서릿발 열쇠로 감방을 모두 엶 → 돌고래들이 기뻐 콩콩 뛰다가 출구 계단 쪽으로 사라짐(기록 whales_freed — 다시 세우지 않음).</summary>
        public void FreeWhales()
        {
            EmperorDuck.Mark(Quests.WhalesFreed); doorTarget = 1f; gateTarget = 1f; ThirdPersonCamera.Shake(0.2f, 0.8f);
            Quests.AnnounceNow("고래들이 풀려났다!", "끼룩끼룩! 돌고래들이 바다로 돌아간다");
            if (dungeon != null) StartCoroutine(DolphinsLeave());
        }
        System.Collections.IEnumerator DolphinsLeave()
        {
            var list = new List<DolphinPrisoner>(dungeon.GetComponentsInChildren<DolphinPrisoner>(true)); Vector3 exit = Mark("Mark_ExitGate", dungeon.transform.position);
            foreach (var dp in list) if (dp != null) dp.Celebrate(exit);
            float t = 0f; while (t < 9f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            foreach (var dp in list) if (dp != null) { SparkBurst.Spawn(dp.transform.position + Vector3.up * 0.4f, Vector3.up, 8, 2.5f, new Color(0.5f, 0.8f, 1f)); Destroy(dp.gameObject); }
            Toast.Show("노역장이 조용해졌다… 멀리서 파도 소리와 끼룩 소리가 들려온다");
        }

        /// <summary>노을 빛줄기: 창살 틈에서 비스듬히 내려오는 반투명 주황 판 6장(카메라 쪽으로 돌아섬).</summary>
        readonly List<Transform> shafts = new();
        void BuildSunsetShafts(Vector3 dc)
        {
            var m = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.6f, 0.32f, 0.09f), renderQueue = 3050 };
            for (int i = 0; i < 6; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "SunsetShaft"; q.transform.SetParent(dungeon.transform, true);
                Vector3 top = Mark("Mark_Sunset_" + (1 + i % 3), dc + Vector3.up * 12f) + new Vector3((i - 2.5f) * 1.6f, 0f, (i % 2 - 0.5f) * 3f);
                q.transform.position = top + new Vector3(0.8f, -6f, 1.2f); q.transform.localScale = new Vector3(1.6f + i % 3 * 0.6f, 13f, 1f);
                var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; shafts.Add(q.transform);
            }
        }
        /// <summary>지하감옥에 있는가.</summary>
        public static bool InDungeon(Vector3 p) { if (Instance == null || Instance.dungeon == null) return false; var d = p - Instance.Mark("Mark_DungeonCenter", p); return Mathf.Abs(d.y) < 14f && new Vector2(d.x, d.z).magnitude < 36f; }
        /// <summary>여왕이 "지하감옥으로 가라" — 화면이 어두워졌다가 감방 안으로. 곧 간수가 문을 열어 노역장으로 내보냄.</summary>
        public void SendToDungeon()
        {
            if (dungeon == null) return; var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; var t = p.transform;
            Imprisoned = true; doorTarget = 0f; doorOpen = 0f; gateTarget = 0f; openCellAt = -1f;
            SceneFader.Cover(() =>
            {
                var cc = t.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                Vector3 at = Mark("Mark_CellArrive", t.position), look = Mark("Mark_CellLook", at + Vector3.forward) - at; look.y = 0;
                t.SetPositionAndRotation(at + Vector3.up * 0.05f, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : t.rotation);
                if (cc != null) cc.enabled = true; Physics.SyncTransforms();
                if (t.TryGetComponent<PlayerController>(out var pc)) pc.ResetFall();
                var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) tpc.SnapBehind();
                Quests.AnnounceNow("지하감옥", "고래 말을 했다가 끌려왔다…");
                Toast.Show("철컹! 철창 밖으로 노을이 드는 광산 노역장… 곡괭이를 든 돌고래들이 통통 뛰어다닌다");
                openCellAt = Time.time + 3.5f;
            });
        }
        /// <summary>간수에게 할당량을 냄 — 돌덩이·곡괭이 회수, 출구 쇠창살 올림.</summary>
        public bool Release()
        {
            var gm = GameManager.Instance; if (gm == null || gm.player == null || !gm.player.TryGetComponent<Inventory>(out var inv)) return false;
            if (!MineMath.QuotaMet(inv.Count(MineMath.Rubble))) return false;
            inv.Remove(MineMath.Rubble, MineMath.Quota); int pk = inv.Count(MineMath.Pickaxe); if (pk > 0) inv.Remove(MineMath.Pickaxe, pk);
            Imprisoned = false; gateTarget = 1f; ThirdPersonCamera.Shake(0.15f, 0.6f);
            Quests.AnnounceNow("석방!", "출구 쇠창살이 올라간다 — 계단으로 알현실에"); return true;
        }

        /// <summary>채석장 숨은 포탈(탈옥 루트)로 빠져나감 — 수감 끝(곡괭이는 몰래 챙김). BearCave 의 EscapePortal 이 부름.</summary>
        public void Escape()
        {
            if (!Imprisoned) return; Imprisoned = false;
            Quests.AnnounceNow("탈옥!", "채석장 숨은 틈으로 빠져나왔다 — 여기는 곰곰이의 동굴?!");
        }

        void Update()
        {
            if (UIState.Paused) return;
            if (pendingDungeon) { pendingDungeon = false; SendToDungeon(); }
            if (pendingVisit) { pendingVisit = false; VisitDungeon(); }
            if (RebellionBattle.PendingStart) { RebellionBattle.PendingStart = false; RebellionBattle.Begin(); }
            var cam = Camera.main;
            if (cam != null) foreach (var sh in shafts) if (sh != null) { Vector3 f = sh.position - cam.transform.position; f.y = 0; if (f.sqrMagnitude > 0.01f) sh.rotation = Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, 18f); }
            float t = Time.time;
            foreach (var (l, bi, ph) in flicker) if (l != null) l.intensity = bi * (0.9f + 0.1f * Mathf.PerlinNoise(t * 3f + ph, ph));   // 촛불·횃불 일렁임
            if (openCellAt > 0f && Time.time >= openCellAt)
            {
                openCellAt = -1f; doorTarget = 1f; ThirdPersonCamera.Shake(0.1f, 0.4f);
                Toast.Show("간수 하프: 일어나라, 신입! 노역 시간이다. 이리 와서 곡괭이를 받아라.");
            }
            if (cellDoor != null) { doorOpen = Mathf.MoveTowards(doorOpen, doorTarget, Time.deltaTime * 1.2f); cellDoor.localRotation = Quaternion.Euler(0f, -100f * doorOpen, 0f); }
            if (exitGate != null)
            {
                gateOpen = Mathf.MoveTowards(gateOpen, gateTarget, Time.deltaTime * 0.5f);
                exitGate.localPosition = gateBase + Vector3.up * 5.2f * gateOpen;
            }
        }

        void AddLight(Vector3 at, Color c, float range, float intensity, bool candle)
        {
            var l = new GameObject("HallLight").AddComponent<Light>(); l.transform.SetParent(transform, true); l.transform.position = at;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            if (candle) flicker.Add((l, intensity, Random.Range(0f, 10f)));
        }

        /// <summary>바깥 문 ↔ 실내 정문(SeaGate 를 그대로 씀 — 화면이 어두워졌다 밝아지며 건너감).</summary>
        void BuildDoors()
        {
            Vector3 outFront = Mark("Mark_DoorFront", transform.position), outLook = Mark("Mark_DoorLook", outFront + Vector3.forward);
            Vector3 inArrive = Mark("Mark_Arrive", outFront + Vector3.up * 260f), inLook = Mark("Mark_ArriveLook", inArrive + Vector3.right), inExit = Mark("Mark_ExitDoor", inArrive);
            var a = new GameObject("CastleDoor_Out").AddComponent<SeaGate>(); a.transform.SetParent(transform, true); a.signHeight = 8.2f;
            a.Configure(outFront, inArrive, inLook, "F   성 안으로 들어가기", "하프물범 여왕의 성", false);
            a.arriveText = "하프물범 여왕의 성 — 알현실"; a.canUse = () => CastleGate.Passed;
            a.blockedText = "성문 지기 맨두의 허락이 필요해요 (꿀바른 땅콩빵)";
            a.onArrive = () => Quests.AnnounceNow("하프물범 여왕의 성", "알현실");
            var b = new GameObject("CastleDoor_In").AddComponent<SeaGate>(); b.transform.SetParent(transform, true); b.signHeight = 9.5f;
            b.Configure(inExit, outFront, outLook, "F   성 밖으로 나가기", "정문", false);
            b.arriveText = "성 앞뜰로 나왔다";
        }

    }
}
