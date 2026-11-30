using System.Collections;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 풍선고래 열기구(Resources/World/WhaleBalloon.fbx — blender/build_whale_balloon.py)로 마을 ↔ 천상국 오가기(사용자 지정).
    ///  · 열기구 두 대: 마을 대장간 마당(Smithy Mark_Yard 앞) · 천상국 착륙장(Mark_SkyBalloon). 둘 다 바구니 앞에서 F, 또는 풍선고래 대장장이 대화 "천상국에 데려다줘"
    ///  · 연출: 화면 어둡게 → 민미가 바구니에 탐 → 버너 불꽃이 커지며 둥실 떠오름(입력 잠금 · 옆에서 비추는 연출 카메라) → 화면 어둡게 →
    ///          도착지 위 하늘에서 열기구가 천천히 내려앉음 → 내려서 착륙장 옆(Mark_Step)에 섬 · 입력 풀림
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
