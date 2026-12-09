using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 먼바다 경계 — 고래바다왕국 전투 함선 거북선(Resources/World/TurtleShip.fbx, blender/build_turtle_ship.py).
    /// 플레이어가 배·헤엄으로 섬(Ocean.islandCenter)에서 islandRadius + FarMargin 넘게 나가면:
    ///  ① 경고(북소리 · "영해") → 플레이어 근처 먼바다 쪽에 거북선 등장 → 플레이어보다 빠르게(ChargeSpeed) 쫓아와
    ///  ② 뱃머리 고래 머리로 쾅! 들이받음(통통배가 밀려 돌고 · 물보라 · 큰 흔들림 · 전투 알림) → 입력 잠금(InputAdapter.Locked)
    ///  ③ 카메라가 멀리 옆 위로 빠지고(ThirdPersonCamera.Cinematic) 등딱지 두 쪽이 경첩을 축으로 양옆으로 열림 · 갑판 횃불이 켜짐
    ///  ④ 화면이 어두워졌다가 민미가 갑판 가운데 격투장(Mark_PlayerArrive)에 섬 → ArenaReady(보스전은 다음 단계에서 이 사건에 붙임)
    /// 격투장 뒤쪽(고물 쪽 갑판)의 문 = 선착장으로 돌아가기(통통배도 선착장으로). 돌아가면 거북선은 사라지고 Cooldown 뒤 다시 나올 수 있음.
    /// GameManager 가 Seaside 다음에 Ensure. 연출 중·격투장에 있는 동안 웨이브 멈춤(Busy).
    /// </summary>
    public class TurtleShipEncounter : MonoBehaviour
    {
        public const float FarMargin = 280f, ChargeSpeed = 24f, SpawnDistance = 95f, OpenSeconds = 2.8f, OpenAngle = 115f, Cooldown = 90f;
        public static TurtleShipEncounter Instance { get; private set; }
        /// <summary>등장 연출 ~ 격투장에 있는 동안.</summary>
        public static bool Busy => Instance != null && Instance.phase != Phase.None;
        /// <summary>민미가 격투장에 섰을 때(보스 등장을 여기에 붙임).</summary>
        public static event System.Action<TurtleShipEncounter> ArenaReady;
        enum Phase { None, Charge, Impact, Open, Arena }
        Phase phase; float t, nextCheck, readyAt, speed;
        GameObject prefab, ship; Transform player; PlayerSwim swim;
        readonly Dictionary<string, Transform> marks = new();
        Transform shellL, shellR; Quaternion rotL, rotR; Vector3 axis; float signL = 1f, signR = 1f;
        readonly List<Light> torches = new();
        Vector3 camFar, camLook;
        GoSunsinBoss boss; UnityEngine.AI.NavMeshDataInstance deckNav; bool bossDown;

        public static void Ensure(GameManager gm)
        {
            if (Instance != null || gm == null) return;
            var pf = Resources.Load<GameObject>("World/TurtleShip"); if (pf == null) { Debug.Log("[거북선] Resources/World/TurtleShip.fbx 없음 — blender/build_turtle_ship.py"); return; }
            gm.gameObject.AddComponent<TurtleShipEncounter>().prefab = pf;
        }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) { Instance = null; InputAdapter.Locked = false; ThirdPersonCamera.EndCinematic(); } }
        public Vector3 Mark(string n, Vector3 fb) => marks.TryGetValue(n, out var tr) && tr != null ? tr.position : fb;

        void Update()
        {
            if (UIState.Paused) return;
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; swim = p.GetComponent<PlayerSwim>(); }
            float dt = Time.deltaTime; t += dt;
            switch (phase)
            {
                case Phase.None: if (Time.time >= nextCheck) { nextCheck = Time.time + 0.5f; if (TooFar()) Spawn(); } break;
                case Phase.Charge: Charge(dt); break;
                case Phase.Impact: if (t > 1.3f) BeginOpen(); Bob(); break;
                case Phase.Open: Open(); Bob(); break;
                case Phase.Arena:   // 격투장: 배는 멈춤(갑판 NavMesh 와 맞게)
                    if (ship == null || Vector3.Distance(player.position, ship.transform.position) > 150f) Leave();   // 되살아남 등으로 배를 떠났으면 정리(웨이브 멈춤이 남지 않게)
                    break;
            }
        }

        bool TooFar()
        {
            if (Time.time < readyAt || !Ocean.Exists || SceneFader.Busy) return false;
            bool atSea = (swim != null && swim.Active) || (Boat.Current != null && Boat.Current.Driving); if (!atSea) return false;
            if (AirDome.Inside(player.position)) return false;
            var o = Ocean.Instance; Vector3 d = player.position - o.islandCenter; d.y = 0;
            return d.magnitude > o.islandRadius + FarMargin;
        }

        // ── ① 등장 · 돌격 ──
        void Spawn()
        {
            var o = Ocean.Instance; Vector3 outDir = player.position - o.islandCenter; outDir.y = 0; outDir = outDir.sqrMagnitude > 0.01f ? outDir.normalized : Vector3.forward;
            Vector3 at = player.position + Quaternion.Euler(0f, Random.Range(-55f, 55f), 0f) * outDir * SpawnDistance; Vector3 face = player.position - at; face.y = 0;
            ship = Instantiate(prefab, new Vector3(at.x, Ocean.SurfaceAt(at), at.z), Quaternion.LookRotation(face.normalized)); ship.name = "TurtleShip";
            CastleTextures.Apply(ship, CastleTextures.Real, "World/Real/");                            // 낡은 널빤지 · 육각 철판 등딱지 · 돛 천
            marks.Clear(); torches.Clear();
            foreach (var tr in ship.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.StartsWith("Mark_")) marks[tr.name] = tr;
                if (tr.name.StartsWith("TurtleShip_ShellL")) shellL = tr; else if (tr.name.StartsWith("TurtleShip_ShellR")) shellR = tr;
            }
            foreach (var mf in ship.GetComponentsInChildren<MeshFilter>(true))
            {
                bool col = mf.name.Contains("_Collision"), deck = mf.name.Contains("_Deck");
                if (col || deck) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
                if (col) { var r = mf.GetComponent<MeshRenderer>(); if (r) r.enabled = false; }
            }
            Seaside.GlowLamps(ship);
            for (int i = 1; i <= 8; i++)
                if (marks.TryGetValue("Mark_ShipTorch_" + i, out var tm)) { var l = new GameObject("ShipTorch").AddComponent<Light>(); l.transform.SetParent(tm, false); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 9f; l.intensity = 0f; torches.Add(l); }
            phase = Phase.Charge; t = 0f; speed = 8f;
            Quests.AnnounceNow("경고 — 고래바다왕국 영해", "둥… 둥… 둥… 먼바다에서 전투 북소리가 울린다!");
            Toast.Show("끼루루룩!! 고래 머리를 단 거대한 거북선이 이쪽으로 돌진해 온다!"); ThirdPersonCamera.Shake(0.15f, 1.2f);
        }
        void Charge(float dt)
        {
            Vector3 to = player.position - ship.transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f) { var want = Quaternion.LookRotation(to.normalized); ship.transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0f, ship.transform.eulerAngles.y, 0f), want, 45f * dt); }
            speed = Mathf.MoveTowards(speed, ChargeSpeed, 10f * dt);
            Vector3 p = ship.transform.position + ship.transform.forward * speed * dt; p.y = Ocean.SurfaceAt(p) - 0.2f; ship.transform.position = p;
            Bob(1f + speed / ChargeSpeed);
            Vector3 bow = Mark("Mark_Bow", ship.transform.position + ship.transform.forward * 26f);
            if (Random.value < 0.6f) WaterFx.Foam(new Vector3(bow.x, Ocean.SurfaceAt(bow), bow.z), ship.transform.forward * 3f + Vector3.up, 3, 1.4f);
            if (Random.value < 0.15f) ThirdPersonCamera.Shake(0.05f, 0.3f);
            Vector3 hit = player.position - bow; hit.y = 0;
            if (hit.magnitude < 6.5f || t > 14f) Impact(bow);
        }

        // ── ② 쾅! ──
        void Impact(Vector3 bow)
        {
            phase = Phase.Impact; t = 0f; InputAdapter.Locked = true;
            Vector3 push = ship.transform.forward; push.y = 0;
            if (Boat.Current != null && Boat.Current.Driving) Boat.Current.Knock(push.normalized * 7f, Random.value < 0.5f ? 35f : -35f);
            WaterFx.Splash(new Vector3(bow.x, Ocean.SurfaceAt(bow), bow.z), 70, 7f, 4f); WaterFx.Splash(player.position, 40, 5f, 2.5f);
            SparkBurst.Spawn(bow + Vector3.up, Vector3.up, 50, 7f, new Color(1f, 0.85f, 0.5f));
            ThirdPersonCamera.Shake(0.75f, 1.4f);
            Quests.AnnounceNow("⚔  전투 함선 거북선  ⚔", "쾅!!! 고래바다왕국 함대가 길을 막았다!");
            Toast.Show("쾅!!! …뱃머리의 고래가 씨익 웃는다. 끼룩끼룩, 전투 북소리가 빨라진다!");
            Vector3 c = ship.transform.position, side = ship.transform.right * (Vector3.Dot(player.position - c, ship.transform.right) >= 0f ? 1f : -1f);
            ThirdPersonCamera.Cinematic(player.position + side * 9f + Vector3.up * 5f - ship.transform.forward * 4f, bow + Vector3.up * 2f, 4f);   // 부딪힌 자리 가까이
            camFar = c + side * 62f + Vector3.up * 34f + ship.transform.forward * 8f; camLook = c + Vector3.up * 4f;
        }

        // ── ③ 멀리서 등딱지가 열림 ──
        void BeginOpen()
        {
            phase = Phase.Open; t = 0f; ThirdPersonCamera.Cinematic(camFar, camLook, 1.8f);
            axis = ship.transform.forward; Vector3 c = ship.transform.position;
            if (shellL != null) { rotL = shellL.rotation; signL = OpenSign(shellL, c); }
            if (shellR != null) { rotR = shellR.rotation; signR = OpenSign(shellR, c); }
            Toast.Show("철컥… 철컥… 거북선의 등딱지가 갈라지기 시작한다!");
        }
        float OpenSign(Transform s, Vector3 shipCenter)
        {
            var r = s.GetComponentInChildren<Renderer>(); Vector3 hinge = s.position, top = r != null ? r.bounds.center : hinge + Vector3.up;
            Vector3 outward = hinge - shipCenter; outward.y = 0; Vector3 rel = top - hinge;
            return Vector3.Dot(Quaternion.AngleAxis(10f, axis) * rel, outward) > Vector3.Dot(rel, outward) ? 1f : -1f;
        }
        void Open()
        {
            float wait = 1.1f, k = Mathf.Clamp01((t - wait) / OpenSeconds); float e = k * k * (3f - 2f * k);
            if (shellL != null) shellL.rotation = Quaternion.AngleAxis(signL * OpenAngle * e, axis) * rotL;
            if (shellR != null) shellR.rotation = Quaternion.AngleAxis(signR * OpenAngle * e, axis) * rotR;
            foreach (var l in torches) if (l != null) l.intensity = 2.2f * e;
            if (k > 0f && k < 1f)
            {
                if (Random.value < 0.25f) ThirdPersonCamera.Shake(0.06f, 0.25f);
                if (Random.value < 0.5f) foreach (var s in new[] { shellL, shellR }) if (s != null) SparkBurst.Spawn(s.position + axis * Random.Range(-16f, 16f), Vector3.up, 4, 2.5f, new Color(0.75f, 0.65f, 0.5f));
            }
            if (t > wait + OpenSeconds + 1.2f) ToArena();
        }

        // ── ④ 격투장으로 ──
        void ToArena()
        {
            phase = Phase.Arena; t = 0f;
            SceneFader.Cover(() =>
            {
                if (Boat.Current != null && Boat.Current.Driving) Boat.Current.Leave();
                Vector3 at = Mark("Mark_PlayerArrive", ship.transform.position + Vector3.up * 3.2f), look = Mark("Mark_ArenaCenter", at + ship.transform.forward) - at; look.y = 0;
                var cc = player.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                player.SetPositionAndRotation(at + Vector3.up * 0.1f, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : player.rotation);
                if (cc != null) cc.enabled = true; Physics.SyncTransforms();
                if (swim != null) { swim.OnBoat = false; swim.ForceExit(); }
                if (player.TryGetComponent<PlayerController>(out var pc)) pc.ResetFall();
                ThirdPersonCamera.EndCinematic(); var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) { tpc.Restore(); tpc.SnapBehind(); }
                InputAdapter.Locked = false;
                BuildReturnGate();
                Quests.AnnounceNow("거북선 격투장", "고래바다왕국 전투 함선 — 갑판 한가운데");
                Toast.Show("횃불이 일렁이는 원형 격투장… 어디선가 끼룩끼룩, 장수의 발소리가 다가온다");
                BakeDeck(); SpawnBoss();
                ArenaReady?.Invoke(this);
            });
        }
        /// <summary>갑판 NavMesh(배가 실행 중에 생겨서 따로 굽기) — 보스가 걸어 다닐 길.</summary>
        void BakeDeck()
        {
            if (deckNav.valid) deckNav.Remove();
            Bounds b = new Bounds(ship.transform.position, Vector3.zero); bool any = false;
            foreach (var c in ship.GetComponentsInChildren<Collider>()) { if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
            if (!any) return; b.Expand(new Vector3(2f, 6f, 2f)); Physics.SyncTransforms(); deckNav = NavMeshBaker.BakeArea(b);
        }
        /// <summary>격투장 보스 고순신(GameManager.enemyPrefabs 의 GoSunsin) — Mark_BossSpawn 에서 플레이어를 바라봄.</summary>
        void SpawnBoss()
        {
            bossDown = false; var gm = GameManager.Instance; GameObject pf = null;
            if (gm != null) foreach (var e in gm.enemyPrefabs) if (e != null && e.name == "GoSunsin") { pf = e; break; }
            if (pf == null) { Debug.Log("[거북선] GoSunsin 프리팹이 GameManager.enemyPrefabs 에 없음 — blender/build_go_sunsin.py + Moomin 메뉴"); bossDown = true; return; }
            Vector3 at = Mark("Mark_BossSpawn", ship.transform.position + Vector3.up * 3.2f); if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = h.position;
            Vector3 look = player.position - at; look.y = 0;
            var go = Instantiate(pf, at, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look.normalized : ship.transform.forward)); go.name = "GoSunsin";
            marks.TryGetValue("Mark_BossSpawn", out var homeT);
            boss = go.AddComponent<GoSunsinBoss>(); boss.Setup(this, homeT != null ? homeT : go.transform);
        }
        /// <summary>고순신이 쓰러짐 → 돌아가는 문이 열림.</summary>
        public void BossDefeated() { bossDown = true; Toast.Show("고래바다왕국 수군이 물러간다… 뒤쪽 갑판의 작은 배로 돌아갈 수 있다"); }

        void BuildReturnGate()
        {
            Vector3 c = Mark("Mark_ArenaCenter", ship.transform.position), stern = Mark("Mark_Stern", c - ship.transform.forward * 20f);
            Vector3 front = Vector3.Lerp(c, stern, 0.62f); front.y = c.y;
            var sea = Seaside.Instance; Vector3 dock = sea != null ? sea.Dock : Vector3.zero, dockLook = sea != null ? sea.Harbor : dock + Vector3.forward;
            var g = new GameObject("TurtleShip_ReturnGate").AddComponent<SeaGate>(); g.transform.SetParent(ship.transform, true); g.signHeight = 3.2f;
            g.Configure(front, dock, dockLook, "F   작은 배를 타고 선착장으로 돌아가기", "돌아가는 길", false);
            g.arriveText = "남쪽 선착장 — 거북선의 북소리가 멀어진다…";
            g.onArrive = Leave;
            g.canUse = () => bossDown || boss == null || !boss.Fighting; g.blockedText = "고순신과 싸우는 중에는 돌아갈 수 없다! 끼룩!";
        }
        /// <summary>격투장을 떠남: 거북선 사라짐 · 통통배는 선착장으로 · Cooldown 뒤 다시 나올 수 있음.</summary>
        public void Leave()
        {
            if (Boat.Current != null) Boat.Current.ReturnHome();
            if (deckNav.valid) deckNav.Remove(); if (boss != null) Destroy(boss.gameObject); boss = null;
            if (ship != null) Destroy(ship); ship = null; shellL = shellR = null; torches.Clear();
            phase = Phase.None; readyAt = Time.time + Cooldown; InputAdapter.Locked = false; ThirdPersonCamera.EndCinematic();
        }

        void Bob(float amp = 1f)
        {
            if (ship == null) return; var tr = ship.transform; float tt = Time.time;
            Vector3 p = tr.position; p.y = Ocean.SurfaceAt(p) - 0.2f; tr.position = p;
            tr.rotation = Quaternion.Euler(Mathf.Sin(tt * 0.7f) * 1.2f * amp, tr.eulerAngles.y, Mathf.Sin(tt * 0.9f + 1f) * 1.6f * amp);
        }
    }
}
