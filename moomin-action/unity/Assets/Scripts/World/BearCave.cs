using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MoominAction
{
    /// <summary>
    /// 곰곰이의 동굴(거대한 곰의 동지 — 사용자 그림: 숲속 만화풍 동굴 입구 + 단면 설계도). blender/build_bear_cave.py →
    ///  · Resources/World/BearCaveMouth.fbx: 숲속(SpawnPoints nature 자리 중 하나)에 세우는 돌무더기 아치 입구 — 광장 쪽을 바라봄
    ///  · Resources/World/BearCave.fbx(맵 좌표 하늘 z 470~535m 닫힌 실내): ① 입구 방 → ② 채석장(광석 바위 많음) → ③ 좁고 긴 하강 통로 → ④ 종간 구역(종유석 · 청록 물웅덩이 · 나무 다리 · 가시 함정) → ⑤ 보스의 방(곰곰이)
    /// GameManager 가 NavMesh 굽기 전에 Ensure(). 동굴 안에서는 웨이브가 멈춤(Inside).
    /// 광석 바위(OreRock) = MineRock(prison 끔 · 맨손 · 광석 2번 굴림 · 40초 뒤 다시). 곰곰이 = 기존 중간 보스(ConfigureBearBoss) + World/BearSleeper(잠 ↔ 전투).
    /// 쓰러뜨리면 기존 곰 드롭(사골곰뼈 2 · 곰기름 1~2) → 지친 곰곰이가 침대에 뻗어 있음(쓰다듬기만) → RespawnSeconds(10분)마다 새로 잠든 곰곰이.
    /// 탈옥 루트: 구래성 지하 광산 노역장 구석(Mark_Rock_16 옆)의 숨은 포탈(EscapePortal — 가까이 가야 보임) → 동굴 채석장(한 방향).
    /// </summary>
    public class BearCave : MonoBehaviour
    {
        public static BearCave Instance { get; private set; }
        readonly Dictionary<string, Transform> marks = new();
        readonly List<(Light l, float baseI, float ph)> flicker = new();
        Bounds inside; bool inited; GameObject mouth; GameObject bearPrefab; float respawnAt = -1f;
        public Vector3 MouthFront { get; private set; }

        public static bool Inside(Vector3 p) => Instance != null && Instance.inited && Instance.inside.Contains(p);
        public Vector3 Mark(string n, Vector3 fallback) => marks.TryGetValue(n, out var t) && t != null ? t.position : fallback;

        public static BearCave Ensure(GameManager gm)
        {
            if (Instance != null) return Instance;
            var prefab = Resources.Load<GameObject>("World/BearCave");
            if (prefab == null) { Debug.Log("[곰 동굴] Resources/World/BearCave.fbx 없음 — blender/build_bear_cave.py"); return null; }
            var go = Instantiate(prefab); go.name = "BearCave";
            CastleTextures.Apply(go, CastleTextures.Real, "World/Real/");                              // 지층 바위 · 흙바닥 · 나무 · 쇠
            var world = GameObject.Find("World"); if (world != null) go.transform.SetParent(world.transform, false);
            var c = go.AddComponent<BearCave>();
            if (gm != null) foreach (var e in gm.enemyPrefabs) if (e != null && e.name == "SleepyBear") { c.bearPrefab = e; break; }
            c.Init(); return c;
        }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Init()
        {
            if (inited) return; inited = true; Instance = this;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Mark_") && !marks.ContainsKey(t.name)) marks[t.name] = t;
            bool first = true;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); bool col = mf.name.Contains("_Collision"), floor = mf.name.Contains("_Floor");
                if (col || floor) { var mc = mf.gameObject.GetComponent<MeshCollider>(); if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
                if (col && r != null) r.enabled = false;
                else if (r != null) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (first) { inside = r.bounds; first = false; } else inside.Encapsulate(r.bounds); }
            }
            inside.Expand(new Vector3(4f, 10f, 4f));
            foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name.StartsWith("BearCave_BlanketOn")) blanketOn = t.gameObject; else if (t.name.StartsWith("BearCave_BlanketOff")) blanketOff = t.gameObject; }
            SetBlanket(false);
            Seaside.GlowLamps(gameObject);
            Physics.SyncTransforms();
            NavMeshBaker.Extra.Add(new Bounds(inside.center, inside.size + new Vector3(0f, 4f, 0f)));
            // 빛: 등불 · 횃불 · 물웅덩이 청록 · 입구 틈 햇빛 · 보스의 방
            for (int i = 1; i <= 20; i++) if (marks.ContainsKey("Mark_CaveLamp_" + i)) AddLight(Mark("Mark_CaveLamp_" + i, Vector3.zero), new Color(1f, 0.7f, 0.38f), 11f, 1.7f, true);
            for (int i = 1; i <= 12; i++) if (marks.ContainsKey("Mark_CaveTorch_" + i)) AddLight(Mark("Mark_CaveTorch_" + i, Vector3.zero), new Color(1f, 0.55f, 0.25f), 12f, 1.8f, true);
            Vector3 c4 = Mark("Mark_CaveCenter_4", inside.center), c5 = Mark("Mark_CaveCenter_5", inside.center);
            AddLight(c4 + Vector3.up * 2f, new Color(0.3f, 0.9f, 0.9f), 22f, 1.6f, false);
            AddLight(Mark("Mark_Sky", inside.center), new Color(0.92f, 1f, 0.82f), 16f, 2.2f, false);
            AddLight(c5 + Vector3.up * 9f, new Color(1f, 0.62f, 0.32f), 30f, 1.6f, false);
            PlaceMouth();
            BuildDoors();
            SpawnRocks();
            BuildEscapePortal();
            for (int i = 1; i <= 8; i++) if (marks.TryGetValue("Mark_Trap_" + i, out var tt)) { var g = new GameObject("SpikeTrap_" + i); g.transform.position = tt.position; g.AddComponent<SpikeTrap>(); }
        }
        void Start() { SpawnBear(); }

        /// <summary>숲속 입구 자리: SpawnPoints nature 중 정한 순서대로 첫 번째로 땅에 닿는 곳(나무 많은 낮은 숲). 광장 쪽을 바라봄.</summary>
        static readonly Vector2[] Forest = { new(-104.22f, 78.03f), new(-62.42f, -5.45f), new(18.08f, 65.58f), new(-11.32f, 36.26f) };
        void PlaceMouth()
        {
            var prefab = Resources.Load<GameObject>("World/BearCaveMouth"); if (prefab == null) { Debug.Log("[곰 동굴] BearCaveMouth.fbx 없음"); return; }
            Vector3 at = Vector3.zero; bool ok = false;
            foreach (var f in Forest)
            {
                var p = MapPlaces.BlenderToWorld(f.x, f.y);
                if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out var hit, 400f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.75f && !Inside(hit.point)) { at = hit.point; ok = true; break; }
            }
            if (!ok) at = MapPlaces.BlenderToWorld(Forest[0].x, Forest[0].y);
            Vector3 plaza = MapPlaces.TryWorldPosition("plaza", out var pw) ? pw : at + Vector3.back * 30f, dir = plaza - at; dir.y = 0; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            mouth = Instantiate(prefab, at + Vector3.down * 0.25f, Quaternion.LookRotation(dir)); mouth.name = "BearCaveMouth";
            CastleTextures.Apply(mouth, CastleTextures.Real, "World/Real/");
            foreach (var mf in mouth.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.Contains("_Collision")) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; var r = mf.GetComponent<MeshRenderer>(); if (r) r.enabled = false;
            }
            Transform enter = null; foreach (var t in mouth.GetComponentsInChildren<Transform>(true)) if (t.name == "Mark_CaveEnter") enter = t;
            MouthFront = enter != null ? enter.position + Vector3.up * 0.25f : at + dir * 1.5f;
            if (NavMesh.SamplePosition(MouthFront, out var nh, 4f, NavMesh.AllAreas)) MouthFront = nh.position;
            Physics.SyncTransforms();
        }

        void BuildDoors()
        {
            if (mouth == null) return;
            Vector3 dir = mouth.transform.forward, outFront = MouthFront + dir * 1.4f, outLook = outFront + dir * 5f;
            Vector3 inArrive = Mark("Mark_CaveArrive", inside.center), inLook = Mark("Mark_CaveArriveLook", inArrive + Vector3.right), inExit = Mark("Mark_CaveExit", inArrive);
            var a = mouth.AddComponent<SeaGate>(); a.signHeight = 6.4f;
            a.Configure(MouthFront, inArrive, inLook, "F   동굴로 들어가기", "곰곰이의 동굴", false);
            a.arriveText = "곰곰이의 동굴 — 어디선가 코 고는 소리가 울린다…";
            var b = new GameObject("BearCaveExit").AddComponent<SeaGate>(); b.transform.SetParent(transform, true); b.signHeight = 4.2f;
            b.Configure(inExit, outFront, outLook, "F   숲으로 나가기", "출구", false);
        }

        /// <summary>구래성 지하 광산 노역장 구석의 숨은 포탈(탈옥 루트) → 동굴 채석장. CastleInterior 가 먼저 Ensure 되어 있어야 함.</summary>
        void BuildEscapePortal()
        {
            var ci = CastleInterior.Instance; if (ci == null) return;
            Vector3 dc = ci.Mark("Mark_DungeonCenter", Vector3.zero); if (dc == Vector3.zero) return;
            Vector3 rock = ci.Mark("Mark_Rock_16", dc), away = rock - dc; away.y = 0; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            Vector3 at = rock + away * 1.7f;
            var go = new GameObject("EscapePortal"); go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-away));
            var gate = go.AddComponent<SeaGate>(); gate.signHeight = 0f;
            Vector3 dest = Mark("Mark_CaveCenter_2", inside.center), look = dest + Vector3.right * 4f;
            gate.Configure(at - away * 0.9f, dest, look, "F   수상한 바위 틈으로 들어가기 (탈옥 루트?)", "", false);
            gate.arriveText = "…바위 틈을 빠져나오니 낯선 채석장이다. 어디선가 코 고는 소리가…";
            gate.onArrive = () => { if (CastleInterior.Instance != null) CastleInterior.Instance.Escape(); };
            go.AddComponent<EscapePortal>();
        }

        /// <summary>채석장 · 종간 구역 · 보스의 방 가장자리의 광석 바위(맨손 · 광석 2번 굴림 · 40초 뒤 다시).</summary>
        void SpawnRocks()
        {
            var prefab = Resources.Load<GameObject>("World/OreRock"); if (prefab == null) { Debug.Log("[곰 동굴] OreRock.fbx 없음"); return; }
            foreach (var kv in marks)
            {
                if (!kv.Key.StartsWith("Mark_CaveRock_")) continue;
                var r = MakeOreRock(prefab, kv.Value.position, transform); r.oreRolls = 2; r.respawnSeconds = 40f;
            }
        }
        /// <summary>광석 바위 하나(OreRock.fbx + 충돌 + MineRock: 노역장 아님).</summary>
        public static MineRock MakeOreRock(GameObject prefab, Vector3 at, Transform parent)
        {
            var go = Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent); go.name = "OreRock"; CastleTextures.Apply(go, CastleTextures.Real, "World/Real/");
            go.transform.localScale *= Random.Range(0.9f, 1.25f);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; c.convex = true; }
            Seaside.GlowLamps(go);
            var m = go.AddComponent<MineRock>(); m.prison = false; m.hitsNeeded = 3; return m;
        }

        void SpawnBear()
        {
            if (bearPrefab == null) { Debug.Log("[곰 동굴] SleepyBear 프리팹이 GameManager.enemyPrefabs 에 없음"); return; }
            Vector3 at = Mark("Mark_BearBoss", inside.center), look = Mark("Mark_BearLook", at + Vector3.left) - at; look.y = 0;
            if (NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas)) at = h.position;
            var go = Instantiate(bearPrefab, at, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); go.name = "Gomgomi";
            go.AddComponent<BearSleeper>().Setup(this, at, go.transform.rotation); current = go;
        }
        /// <summary>곰곰이 다시 나오는 간격(초) — 10분.</summary>
        public const float RespawnSeconds = 600f;
        float tiredAt = -1f; GameObject current;
        GameObject blanketOn, blanketOff;
        /// <summary>침대 이불: 덮음(잘 때) ↔ 발치에 둘둘(깼을 때 · 비었을 때).</summary>
        public void SetBlanket(bool covered) { if (blanketOn) blanketOn.SetActive(covered); if (blanketOff) blanketOff.SetActive(!covered); }
        public void BearDefeated() { respawnAt = Time.time + RespawnSeconds; tiredAt = Time.time + 4.5f; }
        /// <summary>쓰러진 뒤: 지친 곰곰이(싸우지 않음 · 쓰다듬기만)가 침대에 뻗어 있음 — 다음 곰곰이가 나올 때까지.</summary>
        void SpawnTired()
        {
            if (bearPrefab == null) return;
            Vector3 at = Mark("Mark_BearBoss", inside.center), look = Mark("Mark_BearLook", at + Vector3.left) - at; look.y = 0;
            if (NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas)) at = h.position;
            var go = Instantiate(bearPrefab, at, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); go.name = "Gomgomi_Tired";
            go.AddComponent<BearSleeper>().Setup(this, at, go.transform.rotation, true); current = go;
        }

        void Update()
        {
            if (tiredAt >= 0f && !UIState.Paused && Time.time >= tiredAt) { tiredAt = -1f; SpawnTired(); }
            if (respawnAt >= 0f && !UIState.Paused && Time.time >= respawnAt) { respawnAt = -1f; if (current != null) Destroy(current); SpawnBear(); }
            float t = Time.time; foreach (var (l, bi, ph) in flicker) if (l != null) l.intensity = bi * (0.85f + 0.15f * Mathf.PerlinNoise(t * 3f + ph, ph));
        }
        void AddLight(Vector3 at, Color c, float range, float intensity, bool fl)
        {
            var l = new GameObject("CaveLight").AddComponent<Light>(); l.transform.SetParent(transform, true); l.transform.position = at;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            if (fl) flicker.Add((l, intensity, Random.Range(0f, 10f)));
        }
    }

    /// <summary>숨은 포탈의 모습: 바위벽의 보랏빛 소용돌이 — 6m 안으로 와야 서서히 보임(숨겨진 탈옥 루트).</summary>
    public class EscapePortal : MonoBehaviour
    {
        Transform disc, ring; Light glow; Transform player; float vis; Material mat;
        void Start()
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Color");
            mat = new Material(sh) { color = new Color(0.55f, 0.3f, 1f) };
            disc = Make(PrimitiveType.Cylinder, new Vector3(1.5f, 0.02f, 2.1f)); ring = Make(PrimitiveType.Cylinder, new Vector3(1.8f, 0.015f, 2.4f));
            ring.GetComponent<Renderer>().sharedMaterial = new Material(sh) { color = new Color(0.25f, 0.12f, 0.45f) };
            glow = new GameObject("PortalLight").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = new Vector3(0f, 1.2f, 0.6f);
            glow.type = LightType.Point; glow.color = new Color(0.6f, 0.35f, 1f); glow.range = 5f; glow.intensity = 0f; glow.shadows = LightShadows.None;
        }
        Transform Make(PrimitiveType t, Vector3 scale)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, 1.1f, 0.05f); g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat; return g.transform;
        }
        void Update()
        {
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            float d = Vector3.Distance(player.position, transform.position); vis = Mathf.MoveTowards(vis, d < 6f ? 1f : 0f, Time.deltaTime * 1.5f);
            float k = vis * (1f + 0.06f * Mathf.Sin(Time.time * 3f));
            disc.localScale = new Vector3(1.5f * k, 0.02f, 2.1f * k); ring.localScale = new Vector3(1.8f * k, 0.015f, 2.4f * k);
            disc.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self); glow.intensity = 1.8f * vis;
            if (vis > 0.5f && Random.value < 0.1f) SparkBurst.Spawn(disc.position, transform.forward, 3, 1.2f, new Color(0.7f, 0.5f, 1f));
        }
    }

    /// <summary>
    /// 종간 구역의 가시 함정(Mark_Trap_*: 바닥 철판). 3.2초마다 덜컹(0.45초 예고: 흔들림 · 돌가루) → 가시가 솟음(0.8초). 그때 위에 있으면 최대 체력 8% 피해.
    /// </summary>
    public class SpikeTrap : MonoBehaviour
    {
        readonly List<Transform> spikes = new(); float t0; bool hitThis; Transform player; CharacterStats ps;
        const float Cycle = 3.2f, Warn = 0.45f, Up = 0.8f;
        void Start()
        {
            t0 = Random.Range(0f, Cycle);
            var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard");
            var mat = new Material(sh) { color = new Color(0.55f, 0.55f, 0.6f) };
            for (int k = 0; k < 9; k++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(s.GetComponent<Collider>()); s.name = "Spike";
                s.transform.SetParent(transform, false); s.transform.position = transform.position + new Vector3(-0.45f + 0.45f * (k % 3), -0.5f, -0.45f + 0.45f * (k / 3));
                s.transform.rotation = Quaternion.Euler(45f, 45f, 0f); s.transform.localScale = Vector3.one * 0.2f; s.GetComponent<Renderer>().sharedMaterial = mat; spikes.Add(s.transform);
            }
        }
        void Update()
        {
            if (UIState.Paused) return;
            float ph = (Time.time + t0) % Cycle; float h = ph < Cycle - Up ? 0f : Mathf.Sin((ph - (Cycle - Up)) / Up * Mathf.PI);
            bool warn = ph > Cycle - Up - Warn && ph < Cycle - Up;
            for (int i = 0; i < spikes.Count; i++)
            {
                var p = transform.position + new Vector3(-0.45f + 0.45f * (i % 3), -0.45f + 0.75f * h, -0.45f + 0.45f * (i / 3));
                if (warn) p += new Vector3(Mathf.Sin(Time.time * 80f + i) * 0.03f, 0f, 0f);
                spikes[i].position = p; spikes[i].localScale = new Vector3(0.2f, 0.2f + 0.5f * h, 0.2f);
            }
            if (warn && Random.value < 0.15f) SparkBurst.Spawn(transform.position + Vector3.up * 0.1f, Vector3.up, 3, 1.5f, new Color(0.6f, 0.5f, 0.4f));
            if (h <= 0.3f) { hitThis = false; return; }
            if (hitThis) return;
            if (player == null) { var g = GameObject.FindGameObjectWithTag("Player"); if (g == null) return; player = g.transform; g.TryGetComponent(out ps); }
            Vector3 d = player.position - transform.position; if (ps == null || Mathf.Abs(d.x) > 0.95f || Mathf.Abs(d.z) > 0.95f || Mathf.Abs(d.y) > 1.2f) return;
            hitThis = true; ps.LoseHealth(ps.maxHealth * 0.08f, "가시 함정"); ThirdPersonCamera.Shake(0.15f, 0.2f); Toast.Show("앗, 가시 함정!");
            SparkBurst.Spawn(player.position + Vector3.up * 0.4f, Vector3.up, 14, 4f, new Color(1f, 0.35f, 0.3f));
        }
    }
}
