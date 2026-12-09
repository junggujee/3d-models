using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MoominAction
{
    /// <summary>
    /// 천상국(구름 위에 뜬 섬 + 금빛 아르데코/바로크 성 — 사용자 참고 그림 docs/refs/sky_kingdom, 영주 = 천둥번개 오리 콰르릉 대공).
    /// Resources/World/SkyKingdom.fbx(blender/build_sky_kingdom.py — 맵 좌표 하늘: 섬 z 700 · 실내 z 900 따로)를 GameManager 가 NavMesh 전에 Ensure.
    ///  · 충돌(*_Collision) · 빛나는 재질(Glow) · 점광원(Mark_Light_chandelier/sky/fountain/fire) · 섬 · 실내 NavMesh(Extra)
    ///  · 성 대문(Mark_GateFront) ↔ 메인홀 정문(Mark_InArrive/InExit) = SeaGate
    ///  · Start: 황제오리 콰과광(enemyPrefabs EmperorDuck → World/EmperorDuck)을 메인홀 대계단 아래(Mark_Emperor — 옥좌는 층계참)에,
    ///           영주(GameManager.thunderDuckPrefab → World/ThunderDuckLord)를 영주의 거처에, 풍선고래 열기구 두 대(마을 대장간 마당 · 섬 착륙장 — World/WhaleBalloonRide)
    ///  · 구름 쉼터(SkyWaypoint — 열기구 길 중간): 날파리 고래 · 미니 오리 정찰대 습격 전투 자리(World/WhaleBalloonRide)
    ///  · 메인홀 벽화 4점(World/SkyMural — 레인보우 딸기 전설, F = 전설 두루마리)
    ///  · 천상국 안 = 웨이브 멈춤(Inside)
    /// </summary>
    public class SkyKingdom : MonoBehaviour
    {
        public static SkyKingdom Instance { get; private set; }
        readonly Dictionary<string, Transform> marks = new();
        readonly List<(Light l, float baseI, float ph)> flicker = new();
        Bounds islandB, innerB, wayB; bool inited, hasIsland, hasInner, hasWay;
        public Vector3 Mark(string n, Vector3 fb) => marks.TryGetValue(n, out var t) && t != null ? t.position : fb;
        public static bool Inside(Vector3 p) => Instance != null && Instance.inited && ((Instance.hasIsland && Instance.islandB.Contains(p)) || (Instance.hasInner && Instance.innerB.Contains(p)) || (Instance.hasWay && Instance.wayB.Contains(p)));
        public static bool InCastle(Vector3 p) => Instance != null && Instance.hasInner && Instance.innerB.Contains(p);

        public static SkyKingdom Ensure()
        {
            if (Instance != null) return Instance;
            var prefab = Resources.Load<GameObject>("World/SkyKingdom");
            if (prefab == null) { Debug.Log("[천상국] Resources/World/SkyKingdom.fbx 없음 — blender/build_sky_kingdom.py"); return null; }
            var go = Instantiate(prefab); go.name = "SkyKingdom";
            CastleTextures.Apply(go, CastleTextures.Sky, "World/Sky/");                                // 솜구름 · 금빛 번개 장식(tools/sky_texture_art.py)
            var world = GameObject.Find("World"); if (world != null) go.transform.SetParent(world.transform, false);
            var k = go.AddComponent<SkyKingdom>(); k.Init(); return k;
        }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Init()
        {
            if (inited) return; inited = true; Instance = this;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Mark_") && !marks.ContainsKey(t.name)) marks[t.name] = t;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); bool col = mf.name.Contains("_Collision");
                if (col)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; if (r) r.enabled = false;
                    var b = r != null ? r.bounds : new Bounds(mf.transform.position, Vector3.one);
                    if (mf.name.StartsWith("SkyIsland")) { islandB = b; hasIsland = true; } else if (mf.name.StartsWith("SkyWaypoint")) { wayB = b; hasWay = true; } else { innerB = b; hasInner = true; }
                }
                else if (r != null && mf.name.StartsWith("SkyCastle")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (hasIsland) { islandB.Expand(new Vector3(30f, 60f, 30f)); NavMeshBaker.Extra.Add(new Bounds(islandB.center, islandB.size)); }
            if (hasWay) { wayB.Expand(new Vector3(10f, 30f, 10f)); NavMeshBaker.Extra.Add(new Bounds(wayB.center, wayB.size)); }
            if (hasInner) { innerB.Expand(new Vector3(4f, 8f, 4f)); NavMeshBaker.Extra.Add(new Bounds(innerB.center, innerB.size)); }
            Seaside.GlowLamps(gameObject); Physics.SyncTransforms();
            foreach (var kv in marks)
            {
                if (!kv.Key.StartsWith("Mark_Light_")) continue;
                string kind = kv.Key.Substring(11); kind = kind.Substring(0, kind.LastIndexOf('_'));
                switch (kind)
                {
                    case "chandelier": AddLight(kv.Value.position, new Color(1f, 0.88f, 0.7f), 18f, 2.2f, true); break;
                    case "sky": AddLight(kv.Value.position, new Color(0.75f, 0.88f, 1f), 12f, 1.6f, false); break;
                    case "fountain": AddLight(kv.Value.position, new Color(0.6f, 0.85f, 1f), 12f, 1.8f, false); break;
                    case "fire": AddLight(kv.Value.position, new Color(1f, 0.55f, 0.25f), 9f, 2.0f, true); break;
                }
            }
            BuildDoors();
        }
        void AddLight(Vector3 at, Color c, float range, float intensity, bool fl)
        {
            var l = new GameObject("SkyLight").AddComponent<Light>(); l.transform.SetParent(transform, true); l.transform.position = at;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            if (fl) flicker.Add((l, intensity, Random.Range(0f, 10f)));
        }
        void BuildDoors()
        {
            Vector3 gate = Mark("Mark_GateFront", islandB.center), gateLook = Mark("Mark_GateLook", gate + Vector3.back);
            Vector3 inA = Mark("Mark_InArrive", innerB.center), inLook = Mark("Mark_InArriveLook", inA + Vector3.forward), inExit = Mark("Mark_InExit", inA);
            var a = new GameObject("SkyGate_Out").AddComponent<SeaGate>(); a.transform.SetParent(transform, true); a.signHeight = 7f;
            a.Configure(gate, inA, inLook, "F   천상국 성으로 들어가기", "천상국 성", false); a.arriveText = "천상국 성 메인홀 — 크리스털 샹들리에가 반짝인다";
            var b = new GameObject("SkyGate_In").AddComponent<SeaGate>(); b.transform.SetParent(transform, true); b.signHeight = 5f;
            b.Configure(inExit, gate + (gateLook - gate).normalized * 1.5f, gateLook, "F   성 밖으로 나가기", "정문", false); b.arriveText = "구름 위 천상국 — 발밑으로 구름이 흘러간다";
        }

        void Start()
        {
            SpawnLord(); SpawnEmperor();
            SkyMural.Build(this);
            WhaleBalloonRide.Setup(this);
        }
        void SpawnLord()
        {
            var gm = GameManager.Instance; var pf = gm != null ? gm.thunderDuckPrefab : null;
            if (pf == null) { Debug.Log("[천상국] 영주 프리팹 없음 — blender/build_thunder_duck.py + Moomin 메뉴"); return; }
            Vector3 at = Mark("Mark_Lord", innerB.center), look = Mark("Mark_LordLook", at + Vector3.right) - at; look.y = 0;
            if (NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas)) at = h.position;
            var go = Instantiate(pf, at, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward)); go.name = "콰르릉 대공";
            go.AddComponent<ThunderDuckLord>().Setup(this);
        }

        /// <summary>황제오리 콰과광(GameManager.enemyPrefabs 의 EmperorDuck)을 메인홀 대계단 아래에 세움 — 평소 평화(World/EmperorDuck).</summary>
        public void SpawnEmperor()
        {
            var gm = GameManager.Instance; GameObject pf = null;
            if (gm != null) foreach (var e in gm.enemyPrefabs) if (e != null && e.name == "EmperorDuck") { pf = e; break; }
            if (pf == null) { Debug.Log("[천상국] 황제오리 프리팹 없음 — blender/build_emperor_duck.py + Moomin 메뉴"); return; }
            Vector3 at = Mark("Mark_Emperor", innerB.center), look = Mark("Mark_EmperorLook", at + Vector3.back) - at; look.y = 0;
            if (NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas)) at = h.position;
            if (emperorHome == null) { emperorHome = new GameObject("EmperorArena").transform; emperorHome.SetParent(transform, true); emperorHome.position = Mark("Mark_EmperorArena", at); }
            var go = Instantiate(pf, at, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look.normalized : Vector3.back)); go.name = "황제오리 콰과광";
            go.AddComponent<EmperorDuck>().Setup(this, emperorHome);
        }
        Transform emperorHome;
        /// <summary>시련에서 진 황제가 털썩 쓰러진 뒤 seconds 초 뒤에 다시 섬(승리 대화가 바로 열림).</summary>
        public void RespawnEmperor(float seconds) => StartCoroutine(RespawnLater(seconds));
        System.Collections.IEnumerator RespawnLater(float seconds)
        {
            float t = 0f; while (t < seconds) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            if (EmperorDuck.Current != null && EmperorDuck.Current.Fighting) yield break;
            if (EmperorDuck.Current != null) Destroy(EmperorDuck.Current.gameObject);
            SpawnEmperor(); var at = Mark("Mark_Emperor", innerB.center); LightningFx.Strike(at, 16f, 0.5f);
        }

        void Update()
        {
            if (UIState.Paused) return;
            float t = Time.time; foreach (var (l, bi, ph) in flicker) if (l != null) l.intensity = bi * (0.9f + 0.1f * Mathf.PerlinNoise(t * 3f + ph, ph));
            WhaleBalloonRide.Tick();
        }
    }
}
