using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MoominAction
{
    /// <summary>
    /// 남쪽 선착장 낚시터 자리(다리 왼쪽 난간 3곳 + 다리 끝 넓은 판 1곳). Seaside.Start 가 Build.
    /// 철썩이의 낚싯대(fishing_rod)가 있으면 F 로 낚시 시작(World/Fishing). 자리마다 작은 팻말 "~ 낚시터 ~" + 양동이.
    /// </summary>
    public class FishingSpot : MonoBehaviour
    {
        public Vector3 Stand => transform.position; public Vector3 Look { get; private set; }
        Transform player;

        /// <summary>선착장 좌표(a: 바다 쪽, b: 옆 — build_seaside.py 의 H)를 Mark_Harbor · Mark_HarborSea · Mark_Dock 으로 되살려 자리를 만듦.</summary>
        public static void Build(Seaside s)
        {
            Vector3 h = s.Harbor, u = s.HarborSea - h; u.y = 0; if (u.sqrMagnitude < 0.01f) return; u.Normalize();
            Vector3 dock = s.Mark("Mark_Dock", h + Vector3.Cross(Vector3.up, u) * 1.1f + u * 36.5f), v = dock - h - u * 36.5f; v.y = 0;
            v = v.sqrMagnitude > 0.01f ? v.normalized : Vector3.Cross(Vector3.up, u);            // +v = 통통배 쪽 → 낚시는 반대쪽(-v)
            var root = new GameObject("FishingSpots").transform; root.SetParent(s.transform, true);
            void One(float a, float b, Vector3 look)
            {
                Vector3 p = h + u * a + v * b;
                if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point; else p.y = h.y + 0.45f;
                var go = new GameObject("FishingSpot"); go.transform.SetParent(root, true); go.transform.position = p;
                var f = go.AddComponent<FishingSpot>(); f.Look = look; f.Decor();
            }
            foreach (float a in new[] { 12f, 22f, 31f }) One(a, -1.15f, -v);
            One(46.3f, -4f, u);
        }
        void Decor()
        {
            transform.rotation = Quaternion.LookRotation(Look);
            var wood = new Color(0.5f, 0.33f, 0.18f);
            var post = Prim(PrimitiveType.Cube, new Vector3(-0.9f, 0.55f, -0.3f), new Vector3(0.1f, 1.1f, 0.1f), wood);
            Prim(PrimitiveType.Cube, new Vector3(-0.9f, 1.15f, -0.3f), new Vector3(0.7f, 0.35f, 0.05f), new Color(0.75f, 0.58f, 0.36f));
            Prim(PrimitiveType.Cylinder, new Vector3(0.75f, 0.17f, -0.35f), new Vector3(0.36f, 0.17f, 0.36f), new Color(0.35f, 0.55f, 0.75f));   // 양동이
            var lab = new GameObject("Label"); lab.transform.SetParent(transform, false); lab.transform.localPosition = new Vector3(-0.9f, 1.15f, -0.33f); lab.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = lab.AddComponent<TextMesh>(); tm.text = "낚시터"; tm.fontSize = 48; tm.characterSize = 0.045f; tm.anchor = TextAnchor.MiddleCenter; tm.color = new Color(0.25f, 0.13f, 0.05f);
            var font = UI.UITheme.HeadingFont; if (font != null) { tm.font = font; lab.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        }
        Transform Prim(PrimitiveType t, Vector3 local, Vector3 scale, Color c)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); g.transform.localPosition = local; g.transform.localScale = scale;
            g.GetComponent<Renderer>().material.color = c; return g.transform;
        }
        void Update()
        {
            if (UIState.Paused || Fishing.Active) return;
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            Vector3 d = player.position - transform.position; d.y = 0; float dist = d.magnitude;
            if (dist < 1.8f && Mathf.Abs(player.position.y - transform.position.y) < 1.5f) Interaction.Offer(this, dist, "F   낚시하기", () => Fishing.Begin(this, player));
        }
    }

    /// <summary>
    /// 낚시 한 판(플레이어에 붙음). 상태: 던지기 → 기다리기(찌가 가만히 출렁) → 입질(찌가 쏙 + 짧은 느낌표 — FishMath.BiteWindow 안에 클릭) → 줄다리기(클릭 연타로 게이지, 손 떼면 빠짐, FishMath.ReelSeconds)
    /// → 잡힘(가방 · 등급 알림, 오징어 = 월척!!) / 고래 10%(실수로 걸린 고래가 물 위로 튀어 올랐다가 바다로 돌아감) / 놓침.
    /// 기다리는 동안 움직이면 낚싯대를 거둠. Active 동안 PlayerController · CombatManager 는 멈춤. 판이 끝나면 같은 자리에서 다시 던짐(움직이면 끝).
    /// </summary>
    public class Fishing : MonoBehaviour
    {
        enum S { None, Cast, Wait, Bite, Reel, Show }
        static Fishing inst;
        public static bool Active => inst != null && inst.state != S.None;
        S state; float t, wait, gauge; string fish; FishingSpot spot; Transform player, hand, rod, bobber; LineRenderer line; Animator anim; Inventory inv; Vector3 bobAt;
        // 화면
        Canvas canvas; Text bang, hint; RectTransform fill, barRoot; float bangPop;

        public static void Begin(FishingSpot s, Transform p)
        {
            if (p == null) return;
            var inv = p.GetComponent<Inventory>();
            if (inv == null || inv.Count(FishMath.Rod) <= 0) { Toast.Show("낚싯대가 없어요… 선착장 어부 철썩이에게 빌려 보자"); return; }
            var gm = GameManager.Instance; if (gm != null && gm.InWave) { Toast.Show("전투 중에는 낚시를 할 수 없어요"); return; }
            if (!p.TryGetComponent<Fishing>(out var f)) f = p.gameObject.AddComponent<Fishing>();
            f.Start_(s, inv);
        }

        void Start_(FishingSpot s, Inventory inventory)
        {
            inst = this; spot = s; inv = inventory; player = transform; anim = GetComponentInChildren<Animator>();
            if (hand == null) foreach (var tr in GetComponentsInChildren<Transform>(true)) if (tr.name == "hand.R" || tr.name.EndsWith("hand.R")) { hand = tr; break; }
            var cc = GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(s.Stand + Vector3.up * 0.05f, Quaternion.LookRotation(s.Look));
            if (cc != null) cc.enabled = true; Physics.SyncTransforms();
            BuildRod(); BuildUi(); Cast();
        }
        void Cast()
        {
            state = S.Cast; t = 0f; gauge = 0f; fish = null;
            bobAt = spot.Stand + spot.Look * Random.Range(6f, 9f) + Vector3.Cross(Vector3.up, spot.Look) * Random.Range(-1.5f, 1.5f);
            if (anim != null && anim.HasState(0, Animator.StringToHash("Attack1"))) anim.CrossFadeInFixedTime("Attack1", 0.05f);
            rod.gameObject.SetActive(true); bobber.gameObject.SetActive(true); line.enabled = true;
            Hint("휙—!  (움직이면 낚싯대를 거둬요)"); barRoot.gameObject.SetActive(false);
        }
        public void Stop(string msg = null)
        {
            state = S.None; if (inst == this) inst = null;
            if (rod) rod.gameObject.SetActive(false); if (bobber) bobber.gameObject.SetActive(false); if (line) line.enabled = false;
            if (canvas) canvas.gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(msg)) Toast.Show(msg);
        }

        float Sea(Vector3 p) { float y = Ocean.SurfaceAt(p); return float.IsInfinity(y) ? spot.Stand.y - 1.2f : y; }

        void Update()
        {
            if (state == S.None || UIState.Paused) return;
            float dt = Time.deltaTime; t += dt;
            bool click = InputAdapter.AttackPressed();
            Vector3 tip = RodTip(), water = new Vector3(bobAt.x, Sea(bobAt), bobAt.z);
            switch (state)
            {
                case S.Cast:
                {
                    float k = Mathf.Clamp01(t / 0.7f); bobber.position = Vector3.Lerp(tip, water, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                    if (k >= 1f) { state = S.Wait; t = 0f; wait = FishMath.Wait(Random.value); SparkBurst.Spawn(water, Vector3.up, 8, 2f, new Color(0.8f, 0.95f, 1f)); Hint("찌가 쏙 들어가면… 느낌표가 뜨는 순간 클릭!"); }
                    break;
                }
                case S.Wait:
                    bobber.position = water + Vector3.up * (0.05f + 0.04f * Mathf.Sin(Time.time * 2.4f));
                    if (InputAdapter.Move().sqrMagnitude > 0.3f) { Stop("낚싯대를 거뒀다"); return; }
                    if (click) { t = 0f; wait = FishMath.Wait(Random.value); Hint("헛챔질! 찌가 가라앉을 때까지 기다리자…"); }
                    if (t >= wait) { state = S.Bite; t = 0f; fish = FishMath.Roll(Random.value); bangPop = 1f; bang.gameObject.SetActive(true); SparkBurst.Spawn(water, Vector3.up, 10, 2.5f, Color.white); ThirdPersonCamera.Shake(0.05f, 0.15f); }
                    break;
                case S.Bite:
                    bobber.position = water + Vector3.down * (0.18f + 0.06f * Mathf.Sin(Time.time * 30f));
                    if (click && FishMath.Hooked(t)) { bang.gameObject.SetActive(false); state = S.Reel; t = 0f; gauge = 0.15f; barRoot.gameObject.SetActive(true); Hint("걸렸다!!  클릭 연타!!"); if (anim != null && anim.HasState(0, Animator.StringToHash("Attack2"))) anim.CrossFadeInFixedTime("Attack2", 0.05f); }
                    else if (t > FishMath.BiteWindow) { bang.gameObject.SetActive(false); Hint("놓쳤다… 다시 기다려 보자"); state = S.Wait; t = 0f; wait = FishMath.Wait(Random.value); }
                    break;
                case S.Reel:
                {
                    gauge = FishMath.Reel(gauge, click ? 1 : 0, dt, fish);
                    float jerk = Mathf.Sin(Time.time * 25f) * 0.25f; bobber.position = water + new Vector3(jerk, -0.1f, jerk * 0.5f);
                    if (click) { SparkBurst.Spawn(water, Vector3.up, 4, 2f, new Color(0.85f, 0.95f, 1f)); ThirdPersonCamera.Shake(0.03f, 0.06f); }
                    fill.anchorMax = new Vector2(gauge, 1f);
                    hint.text = $"클릭 연타!!   {Mathf.Max(0f, FishMath.ReelSeconds - t):0.0}초";
                    if (FishMath.Caught(gauge)) { Land(water); return; }
                    if (t >= FishMath.ReelSeconds) { barRoot.gameObject.SetActive(false); Hint("툭… 줄이 풀려 버렸다. 다시 던진다!"); state = S.Show; t = 0f; }
                    break;
                }
                case S.Show:
                    if (t > 1.6f) Cast();
                    break;
            }
            if (bang.gameObject.activeSelf) { bangPop = Mathf.MoveTowards(bangPop, 0f, dt * 4f); bang.rectTransform.localScale = Vector3.one * (1f + bangPop * 0.8f); }
        }

        void Land(Vector3 water)
        {
            barRoot.gameObject.SetActive(false); state = S.Show; t = 0f;
            SparkBurst.Spawn(water, Vector3.up, 30, 5f, new Color(0.8f, 0.95f, 1f)); ThirdPersonCamera.Shake(0.15f, 0.25f);
            if (fish == FishMath.Whale) { WhaleSplash.Spawn(water, spot.Look); Hint("끼루룩?! …고래가 잘못 걸렸다!"); return; }
            var d = ItemDatabase.Get(fish); string g = FishMath.Grade(fish);
            int left = inv.Add(fish, 1, silent: true); if (left > 0) ItemPickup.Spawn(fish, left, transform.position + Vector3.up * 0.5f);
            if (fish == FishMath.Best) { Quests.AnnounceNow("월척!!  [SS]", "오징어를 낚았다!"); SparkBurst.Spawn(transform.position + Vector3.up * 1.5f, Vector3.up, 60, 6f, new Color(1f, 0.8f, 0.9f)); }
            else if (g == "S") Quests.AnnounceNow("대어!  [S]", d != null ? d.name : fish);
            Hint($"낚았다!  {(d != null ? d.name : fish)}  [{g}]"); string nm = d != null ? d.name : fish; Toast.Show($"{nm} [{g}]{PetSeal.Josa(nm, "을", "를")} 낚았다!");
        }

        // ── 낚싯대 · 찌 · 줄(기본 도형) ──
        void BuildRod()
        {
            if (rod != null) return;
            rod = new GameObject("FishingRod").transform;
            var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(stick.GetComponent<Collider>()); stick.transform.SetParent(rod, false);
            stick.transform.localPosition = new Vector3(0f, 0f, 1.1f); stick.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); stick.transform.localScale = new Vector3(0.04f, 1.1f, 0.04f);
            stick.GetComponent<Renderer>().material.color = new Color(0.62f, 0.45f, 0.22f);
            var grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(grip.GetComponent<Collider>()); grip.transform.SetParent(rod, false);
            grip.transform.localPosition = new Vector3(0f, 0f, 0.15f); grip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); grip.transform.localScale = new Vector3(0.07f, 0.2f, 0.07f);
            grip.GetComponent<Renderer>().material.color = new Color(0.25f, 0.15f, 0.08f);
            bobber = new GameObject("Bobber").transform;
            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(top.GetComponent<Collider>()); top.transform.SetParent(bobber, false); top.transform.localScale = Vector3.one * 0.2f; top.transform.localPosition = Vector3.up * 0.05f;
            top.GetComponent<Renderer>().material.color = new Color(0.95f, 0.2f, 0.18f);
            var bot = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bot.GetComponent<Collider>()); bot.transform.SetParent(bobber, false); bot.transform.localScale = Vector3.one * 0.18f; bot.transform.localPosition = Vector3.down * 0.04f;
            bot.GetComponent<Renderer>().material.color = Color.white;
            line = rod.gameObject.AddComponent<LineRenderer>(); line.positionCount = 8; line.widthMultiplier = 0.012f; line.useWorldSpace = true;
            var sh = Shader.Find("Sprites/Default"); if (sh != null) line.material = new Material(sh); line.startColor = line.endColor = new Color(0.95f, 0.95f, 0.95f, 0.85f);
        }
        Vector3 RodTip() => rod.position + rod.forward * 2.2f;
        void LateUpdate()
        {
            if (state == S.None || rod == null) return;
            Vector3 b = hand != null ? hand.position : transform.position + transform.up * 0.8f + transform.right * 0.35f;
            float bend = state == S.Reel ? 18f + Mathf.Sin(Time.time * 20f) * 6f : state == S.Bite ? 14f : 0f;
            rod.position = b; rod.rotation = Quaternion.LookRotation(transform.forward) * Quaternion.Euler(-35f + bend, 0f, 0f);
            Vector3 tip = RodTip(), bp = bobber.position;
            for (int i = 0; i < line.positionCount; i++) { float k = i / (line.positionCount - 1f); line.SetPosition(i, Vector3.Lerp(tip, bp, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * (state == S.Reel ? 0.05f : 0.6f)); }
        }

        // ── 화면: 느낌표 · 줄다리기 게이지 · 안내 ──
        void BuildUi()
        {
            if (canvas != null) { canvas.gameObject.SetActive(true); bang.gameObject.SetActive(false); return; }
            var go = new GameObject("FishingHUD"); canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            bang = MakeText(go.transform, "!", UI.UITheme.DisplayFont, 220, new Color(1f, 0.85f, 0.2f), new Vector2(0.5f, 0.62f), new Vector2(300, 300));
            bang.gameObject.AddComponent<Outline>().effectColor = new Color(0.4f, 0.1f, 0.02f, 1f); bang.GetComponent<Outline>().effectDistance = new Vector2(6, -6); bang.gameObject.SetActive(false);
            hint = MakeText(go.transform, "", UI.UITheme.HeadingFont, 40, UI.UITheme.GoldBright, new Vector2(0.5f, 0.24f), new Vector2(1200, 70));
            hint.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.05f, 0.02f, 0.9f);
            barRoot = new GameObject("Reel", typeof(RectTransform)).GetComponent<RectTransform>(); barRoot.SetParent(go.transform, false);
            barRoot.anchorMin = barRoot.anchorMax = new Vector2(0.5f, 0.31f); barRoot.sizeDelta = new Vector2(620, 34);
            var bg = barRoot.gameObject.AddComponent<Image>(); bg.color = new Color(0.08f, 0.06f, 0.05f, 0.85f);
            var f = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>(); f.SetParent(barRoot, false); f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(0f, 1f);
            f.offsetMin = new Vector2(4, 4); f.offsetMax = new Vector2(-4, -4); f.gameObject.AddComponent<Image>().color = new Color(0.35f, 0.75f, 1f); fill = f;
            barRoot.gameObject.SetActive(false);
        }
        static Text MakeText(Transform parent, string s, Font font, int size, Color c, Vector2 anchor, Vector2 sizeDelta)
        {
            var g = new GameObject("Text", typeof(RectTransform)); g.transform.SetParent(parent, false); var rt = (RectTransform)g.transform; rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = sizeDelta;
            var tx = g.AddComponent<Text>(); tx.font = font; tx.fontSize = size; tx.color = c; tx.alignment = TextAnchor.MiddleCenter; tx.text = s; tx.raycastTarget = false;
            tx.horizontalOverflow = HorizontalWrapMode.Overflow; tx.verticalOverflow = VerticalWrapMode.Overflow; return tx;
        }
        void Hint(string s) { if (hint != null) hint.text = s; }
        void OnDestroy() { if (inst == this) inst = null; if (canvas) Destroy(canvas.gameObject); if (rod) Destroy(rod.gameObject); if (bobber) Destroy(bobber.gameObject); }
    }

    /// <summary>실수로 낚인 고래(10%): 고래 모델(GameManager.dolphinPrefab = 고래고래 × 0.4)이 물 위로 퐁 튀어 올라 한 바퀴 돌고 꼬리를 흔들며 바다로 돌아감.</summary>
    public class WhaleSplash : MonoBehaviour
    {
        Vector3 from, dir; float t; static readonly string[] Lines =
        {
            "끼루룩?! (실수로 걸린 고래가 물 위로 퐁 튀어 올랐다) …고래는 고맙다는 듯 꼬리를 흔들며 바다로 돌아갔다",
            "끼룩! 끼룩! (고래가 바늘을 퉤 뱉고 첨벙 바다로 돌아갔다) …하프프 사람들한테는 비밀로 하자",
            "끼루룩~ (낚싯줄에 걸렸던 고래가 물보라를 뿜으며 먼바다로 헤엄쳐 갔다) 잘 가, 고래야!",
        };
        public static void Spawn(Vector3 at, Vector3 look)
        {
            Toast.Show(Lines[Random.Range(0, Lines.Length)]);
            var gm = GameManager.Instance; if (gm == null || gm.dolphinPrefab == null) { SparkBurst.Spawn(at, Vector3.up, 60, 7f, new Color(0.6f, 0.85f, 1f)); return; }
            var go = Instantiate(gm.dolphinPrefab, at, Quaternion.LookRotation(look)); go.name = "CaughtWhale";
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) if (!(mb is WhaleSplash)) mb.enabled = false;
            go.transform.localScale *= 1.6f; var w = go.AddComponent<WhaleSplash>(); w.from = at; w.dir = look;
        }
        void Update()
        {
            t += Time.deltaTime; float k = Mathf.Clamp01(t / 1.8f);
            transform.position = from + dir * (k * 5f) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 3.2f - 1.2f * k);
            transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Lerp(-55f, 70f, k), 0f, Mathf.Sin(t * 10f) * 12f);
            if (k >= 1f) { SparkBurst.Spawn(transform.position, Vector3.up, 50, 6f, new Color(0.7f, 0.9f, 1f)); ThirdPersonCamera.Shake(0.1f, 0.3f); Destroy(gameObject); }
        }
    }
}
