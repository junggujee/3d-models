using System.Collections;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 풍선고래 열기구(Resources/World/WhaleBalloon.fbx — blender/build_whale_balloon.py)로 마을 ↔ 천상국 오가기(사용자 지정).
    ///  · 열기구 두 대: 마을 대장간 마당(Smithy Mark_Yard 앞) · 천상국 착륙장(Mark_SkyBalloon). 둘 다 바구니 앞에서 F, 또는 풍선고래 대장장이 대화 "천상국에 데려다줘"
    ///  · 연출: 화면 어둡게 → 민미가 바구니에 탐 → 버너 불꽃이 커지며 둥실 떠오름(입력 잠금 · 옆에서 비추는 연출 카메라) → 화면 어둡게 →
    ///          도착지 위 하늘에서 열기구가 천천히 내려앉음 → 내려서 착륙장 옆(Mark_Step)에 섬 · 입력 풀림
    ///  · 열기구 습격(사용자 지정 — 천상국은 하프프와 적대국): 올라갈 때는 늘, 내려올 때는 반쯤 — 중간 구름 쉼터(SkyWaypoint)에 내려앉고
    ///    날파리 고래 · 미니 오리 정찰대(GameManager.enemyPrefabs 의 FlyWhale · MiniDuck) 웨이브(올라갈 때 3번 · 내려올 때 2번)를 다 물리치면 다시 타고 출발
    /// </summary>
    public class WhaleBalloonRide : MonoBehaviour
    {
        public static bool Busy { get; private set; }
        static WhaleBalloonRide town, sky; static bool pending, pendingToSky; static SkyKingdom host;
        public bool isSky; Vector3 home; Quaternion homeRot; Transform basket, burnerT, step; Light burner; Transform player;
        public Vector3 Step => step != null ? step.position : transform.position + transform.forward * -2.5f;

        public static void Setup(SkyKingdom k)
        {
            host = k; var pf = Resources.Load<GameObject>("World/WhaleBalloon"); if (pf == null) { Debug.Log("[열기구] Resources/World/WhaleBalloon.fbx 없음 — blender/build_whale_balloon.py"); return; }
            Vector3 skyAt = k.Mark("Mark_SkyBalloon", k.transform.position), skyLook = k.Mark("Mark_IslandCenter", skyAt + Vector3.forward) - skyAt; skyLook.y = 0;
            sky = Make(pf, skyAt, Quaternion.LookRotation(skyLook.sqrMagnitude > 0.01f ? -skyLook.normalized : Vector3.forward), true);
            var sm = Smithy.Instance;
            if (sm != null)
            {
                Vector3 yard = sm.Mark("Mark_Yard", sm.transform.position), door = sm.Mark("Mark_Door", yard - Vector3.forward), out_ = yard - door; out_.y = 0; out_ = out_.sqrMagnitude > 0.01f ? out_.normalized : Vector3.forward;
                Vector3 at = yard + out_ * 6f; if (Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) at = hit.point;
                town = Make(pf, at, Quaternion.LookRotation(-out_), false);
            }
        }
        static WhaleBalloonRide Make(GameObject pf, Vector3 at, Quaternion rot, bool isSky)
        {
            var go = Instantiate(pf, at, rot); go.name = isSky ? "WhaleBalloon_Sky" : "WhaleBalloon_Town";
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.name.Contains("_Collision")) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; var r = mf.GetComponent<MeshRenderer>(); if (r) r.enabled = false; }
            Seaside.GlowLamps(go);
            var w = go.AddComponent<WhaleBalloonRide>(); w.isSky = isSky; w.home = at; w.homeRot = rot;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) { if (t.name == "Mark_Basket") w.basket = t; else if (t.name == "Mark_Burner") w.burnerT = t; else if (t.name == "Mark_Step") w.step = t; }
            w.burner = new GameObject("Burner").AddComponent<Light>(); w.burner.transform.SetParent(go.transform, false); w.burner.transform.position = w.burnerT != null ? w.burnerT.position : at + Vector3.up * 3.2f;
            w.burner.type = LightType.Point; w.burner.color = new Color(1f, 0.6f, 0.25f); w.burner.range = 8f; w.burner.intensity = 0.8f;
            return w;
        }

        /// <summary>대화 선택지 등에서: 대화창이 닫히면 출발.</summary>
        public static void Request(bool toSky) { pending = true; pendingToSky = toSky; }
        public static void Tick()
        {
            if (!pending || Busy || UIState.Paused || SceneFader.Busy || host == null) return;
            pending = false; var from = pendingToSky ? town : sky; var to = pendingToSky ? sky : town;
            if (from == null || to == null) { Toast.Show("열기구가 아직 준비되지 않았어요"); return; }
            host.StartCoroutine(Fly(from, to, pendingToSky));
        }

        void Update()
        {
            if (UIState.Paused) return;
            if (!Busy) transform.position = home + Vector3.up * (0.12f * Mathf.Sin(Time.time * 1.3f + (isSky ? 1f : 0f)));   // 매어 둔 채 둥실
            if (Busy) return;
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            Vector3 d = player.position - Step; d.y = 0; float dist = d.magnitude;
            if (dist < 2.6f && Mathf.Abs(player.position.y - Step.y) < 2.5f)
                Interaction.Offer(this, dist, isSky ? "F   풍선고래 열기구 타고 마을로 내려가기" : "F   풍선고래 열기구 타고 천상국으로", () => Request(!isSky));
        }

        static IEnumerator Fly(WhaleBalloonRide from, WhaleBalloonRide to, bool toSky)
        {
            Busy = true; InputAdapter.Locked = true;
            var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) { Busy = false; InputAdapter.Locked = false; yield break; }
            var t = p.transform; var cc = t.GetComponent<CharacterController>(); var swim = t.GetComponent<PlayerSwim>();
            bool done = false;
            SceneFader.Cover(() => { Board(t, cc, from); done = true; }); while (!done) yield return null;
            Toast.Show(toSky ? "풍선고래: 꽉 잡아~ 구름 위까지 둥실둥실 올라간다!" : "풍선고래: 내려간다~ 바람 타고 마을까지!");
            // 떠오르기(옆에서 비추는 연출 카메라)
            float T = 4.5f, k = 0f; Vector3 start = from.home, side = Vector3.Cross(Vector3.up, from.transform.forward).normalized;
            while (k < T)
            {
                if (!UIState.Paused) k += Time.deltaTime; float u = k / T, e = u * u * (3 - 2 * u);
                from.transform.position = start + Vector3.up * (32f * e) + from.transform.forward * (6f * e) + Vector3.right * Mathf.Sin(k * 1.4f) * 0.4f;
                from.transform.rotation = from.homeRot * Quaternion.Euler(Mathf.Sin(k * 1.7f) * 3f, 0f, Mathf.Sin(k * 1.2f) * 4f);
                from.burner.intensity = 2.5f + Mathf.PerlinNoise(k * 6f, 0f) * 2.5f;
                ThirdPersonCamera.Cinematic(from.transform.position + side * 16f + Vector3.up * 4f - from.transform.forward * 6f, from.transform.position + Vector3.up * 5f, 3f);
                yield return null;
            }
            // ── 열기구 습격: 구름 쉼터에 내려앉아 싸우기
            // 황제오리의 시련을 이긴 뒤(하늘 길이 열림): 소식을 못 들은 정찰대만 가끔(20%)
            bool peace = EmperorDuck.TrialWon;
            if (host != null && (peace ? Random.value < 0.2f : (toSky || Random.value < 0.5f)))
            {
                bool ok = true; yield return Ambush(t, cc, from, toSky, r => ok = r);
                if (!ok) { from.transform.SetPositionAndRotation(from.home, from.homeRot); from.burner.intensity = 0.8f; ThirdPersonCamera.EndCinematic(); InputAdapter.Locked = false; Busy = false; yield break; }
            }
            done = false;
            SceneFader.Cover(() => { Alight(t, from); from.transform.SetPositionAndRotation(from.home, from.homeRot); from.burner.intensity = 0.8f; Board(t, cc, to); to.transform.position = to.home + Vector3.up * 26f; done = true; });
            while (!done) yield return null;
            // 내려앉기
            T = 3.8f; k = 0f; side = Vector3.Cross(Vector3.up, to.transform.forward).normalized;
            while (k < T)
            {
                if (!UIState.Paused) k += Time.deltaTime; float u = k / T, e = 1f - (1f - u) * (1f - u);
                to.transform.position = to.home + Vector3.up * (26f * (1f - e)) + Vector3.right * Mathf.Sin(k * 1.4f) * 0.3f * (1f - u);
                to.transform.rotation = to.homeRot * Quaternion.Euler(Mathf.Sin(k * 1.7f) * 3f * (1f - u), 0f, Mathf.Sin(k * 1.2f) * 4f * (1f - u));
                to.burner.intensity = 1.2f + 1.5f * (1f - u);
                ThirdPersonCamera.Cinematic(to.home + side * 18f + Vector3.up * 7f, to.transform.position + Vector3.up * 3f, 3f);
                yield return null;
            }
            to.transform.SetPositionAndRotation(to.home, to.homeRot); to.burner.intensity = 0.8f;
            Alight(t, to);
            ThirdPersonCamera.EndCinematic(); var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) tpc.SnapBehind();
            InputAdapter.Locked = false; Busy = false;
            if (toSky) Quests.AnnounceNow("천상국", "구름 위에 뜬 번개오리의 왕국");
            else Toast.Show("마을 대장간 마당 — 풍선고래: 또 타고 싶으면 언제든 말해~");
        }
        static readonly string[] AmbushLines = { "미니 오리: 하프프 놈이다꽥! 천상국 하늘 길은 못 지나간다꽥!", "미니 오리: 정찰대 출동꽥! 열기구를 터뜨려라꽥!", "윙윙윙… 날파리 고래 떼가 몰려온다!", "미니 오리: 고래국의 원수는 못 지나간다꽥!" };
        /// <summary>구름 쉼터 습격 전투. 끝나면 열기구에 다시 탄 상태(true) · 민미가 쓰러지면 false.</summary>
        static IEnumerator Ambush(Transform t, CharacterController cc, WhaleBalloonRide b, bool toSky, System.Action<bool> result)
        {
            Vector3 dock = host.Mark("Mark_WPDock", t.position), arrive = host.Mark("Mark_WPArrive", dock), center = host.Mark("Mark_WPCenter", arrive);
            bool done = false;
            SceneFader.Cover(() =>
            {
                Alight(t, b); b.transform.position = dock; b.burner.intensity = 1.2f;
                t.SetPositionAndRotation(arrive + Vector3.up * 0.1f, Quaternion.LookRotation((center - arrive).sqrMagnitude > 0.01f ? (center - arrive).normalized : Vector3.forward));
                Physics.SyncTransforms();
                ThirdPersonCamera.EndCinematic(); var cam = Camera.main; if (cam != null && cam.TryGetComponent<ThirdPersonCamera>(out var tpc)) tpc.SnapBehind();
                done = true;
            });
            while (!done) yield return null;
            InputAdapter.Locked = false;
            if (EmperorDuck.TrialWon) { Quests.AnnounceNow("열기구 습격!", "아직 소식을 못 들은 정찰대"); Toast.Show("풍선고래: 어라, 황제님 명령을 못 들은 정찰대인가 봐! 잠깐 내릴게!"); }
            else { Quests.AnnounceNow("열기구 습격!", "천상국 정찰대 — 날파리 고래 · 미니 오리"); Toast.Show("풍선고래: 으앗, 정찰대야! 구름 쉼터에 잠깐 내릴게, 쫓아 줘!"); }
            var gm = GameManager.Instance; GameObject fly = null, duck = null;
            if (gm != null) foreach (var e in gm.enemyPrefabs) { if (e == null) continue; if (e.name == "FlyWhale") fly = e; else if (e.name == "MiniDuck") duck = e; }
            var stats = t.GetComponent<CharacterStats>();
            int[][] waves = EmperorDuck.TrialWon ? new[] { new[] { 1, 2 } } : toSky ? new[] { new[] { 3, 0 }, new[] { 2, 2 }, new[] { 2, 3 } } : new[] { new[] { 2, 1 }, new[] { 1, 3 } };
            if (fly == null && duck == null) { Debug.Log("[열기구] FlyWhale/MiniDuck 프리팹이 GameManager.enemyPrefabs 에 없음 — 습격 건너뜀"); waves = new int[0][]; }
            var alive = new System.Collections.Generic.List<CharacterStats>(); int lv = Experience.Instance != null ? Experience.Instance.level : 1;
            var home = new GameObject("WaypointHome").transform; home.position = center;
            for (int w = 0; w < waves.Length; w++)
            {
                Toast.Show($"웨이브 {w + 1}/{waves.Length} — {AmbushLines[Random.Range(0, AmbushLines.Length)]}");
                int slot = Random.Range(0, 8);
                for (int kind = 0; kind < 2; kind++)
                {
                    var pf = kind == 0 ? fly : duck; if (pf == null) continue;
                    for (int n = 0; n < waves[w][kind]; n++)
                    {
                        Vector3 at = host.Mark("Mark_WPSpawn_" + (1 + (slot++ % 8)), center); if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas)) at = h.position;
                        var go = Object.Instantiate(pf, at, Quaternion.LookRotation((center - at).sqrMagnitude > 0.01f ? (center - at).normalized : Vector3.forward));
                        SparkBurst.Spawn(at + Vector3.up * 1.3f, Vector3.up, 16, 3f, kind == 0 ? new Color(0.5f, 0.8f, 1f) : new Color(1f, 0.85f, 0.3f));
                        if (go.TryGetComponent<EnemyCombatController>(out var ec)) ec.SetLevel(Mathf.Max(1, lv + (w == waves.Length - 1 ? 1 : 0)));
                        if (go.TryGetComponent<EnemyBrain>(out var br)) { br.aggroRange = 40f; br.home = home; br.leash = 22f; }
                        if (go.TryGetComponent<CharacterStats>(out var cs)) alive.Add(cs);
                    }
                }
                while (true)
                {
                    alive.RemoveAll(c => c == null || !c.IsAlive);
                    if (stats != null && !stats.IsAlive) { Object.Destroy(home.gameObject); result(false); yield break; }
                    if (alive.Count == 0) break;
                    yield return null;
                }
                if (w < waves.Length - 1) { Toast.Show("한 무리를 쫓아냈다! …또 온다!"); float wt = 2.5f; while (wt > 0f) { if (!UIState.Paused) wt -= Time.deltaTime; yield return null; } }
            }
            Object.Destroy(home.gameObject);
            if (waves.Length > 0) { Quests.AnnounceNow("구름 쉼터 사수!", "정찰대가 꽥꽥거리며 도망갔다"); Toast.Show("풍선고래: 대단해! 다 쫓아냈어~ 다시 타자! (열기구 앞에서 F)"); }
            bool board = false;
            while (!board)
            {
                if (!UIState.Paused && stats != null && stats.IsAlive)
                {
                    Vector3 d = t.position - b.Step; d.y = 0; float dist = d.magnitude;
                    if (dist < 3f) Interaction.Offer(b, dist, "F   다시 열기구에 타기", () => board = true);
                }
                if (stats != null && !stats.IsAlive) { result(false); yield break; }
                yield return null;
            }
            InputAdapter.Locked = true; done = false;
            SceneFader.Cover(() => { Board(t, cc, b); done = true; }); while (!done) yield return null;
            float T = 2.5f, k = 0f; Vector3 start = b.transform.position, side = Vector3.Cross(Vector3.up, b.transform.forward).normalized;
            while (k < T)
            {
                if (!UIState.Paused) k += Time.deltaTime; float u = k / T;
                b.transform.position = start + Vector3.up * (20f * u * u); b.burner.intensity = 3f + Mathf.PerlinNoise(k * 6f, 1f) * 2f;
                ThirdPersonCamera.Cinematic(b.transform.position + side * 15f + Vector3.up * 3f, b.transform.position + Vector3.up * 5f, 3f);
                yield return null;
            }
            result(true);
        }
        static void Board(Transform t, CharacterController cc, WhaleBalloonRide b)
        {
            if (Boat.Current != null && Boat.Current.Driving) Boat.Current.Leave();
            if (cc != null) cc.enabled = false;
            t.SetParent(b.basket != null ? b.basket : b.transform, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity;
        }
        static void Alight(Transform t, WhaleBalloonRide b)
        {
            t.SetParent(null, true); Vector3 at = b.Step; Vector3 f = b.home - at; f.y = 0;
            t.SetPositionAndRotation(at + Vector3.up * 0.1f, f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-f.normalized) : t.rotation);
            var cc = t.GetComponent<CharacterController>(); if (cc != null) cc.enabled = true; Physics.SyncTransforms();
            if (t.TryGetComponent<PlayerController>(out var pc)) pc.ResetFall();
        }
    }
}
