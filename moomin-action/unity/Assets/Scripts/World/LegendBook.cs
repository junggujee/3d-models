using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 왕궁 도서관에 흩어진 「레인보우 딸기의 전설」 한 권(사용자 지정: 사서 퀘스트를 받으면 5권이 높은 층 · 사다리 위 · 숨은 구석에서 은은히 빛남, 순서 상관없음).
    /// 퀘스트(Quests.LegendBooks)가 진행 중이고 아직 안 찾았을 때만 보이고 빛남 → F = 그 권을 양피지 금빛 글자로 읽기(UI/LegendScroll.PlayChapter)
    /// → 다 읽으면 가방에 「전설의 책」 1권 + 기록(Quests.Log "legend_book_N" — 저장에 포함, 다시 나오지 않음).
    /// 도서관 런타임이 자리(Mark_Book_1..5)에 Spawn. 모양은 기본 도형(책 + 무지개빛 금박 띠 + 빛 + 빛 가루).
    /// </summary>
    public class LegendBook : MonoBehaviour
    {
        public int chapter;   // 0..4 = 제1권..제5권
        public const float Reach = 2.4f;
        public static string FoundId(int chapter) => "legend_book_" + (chapter + 1);
        public static bool Found(int chapter) => Quests.Log.IsDone(FoundId(chapter));
        public static int FoundCount() { int n = 0; for (int i = 0; i < RainbowLegend.Chapters.Length; i++) if (Found(i)) n++; return n; }

        Transform player, visual; Light glow; float t, nextSpark;

        public static LegendBook Spawn(int chapter, Vector3 at, Quaternion rot, Transform parent = null)
        {
            var go = new GameObject("LegendBook_" + (chapter + 1)); if (parent != null) go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(at, rot);
            var b = go.AddComponent<LegendBook>(); b.chapter = chapter; b.Make(); return b;
        }

        static Material cover, page, band;
        void Make()
        {
            if (cover == null)
            {
                var sh = Shader.Find("Sprites/Default");
                cover = new Material(sh) { color = new Color(0.36f, 0.16f, 0.42f) }; page = new Material(sh) { color = new Color(0.96f, 0.9f, 0.76f) }; band = new Material(sh) { color = new Color(1f, 0.82f, 0.4f) };
            }
            visual = new GameObject("Visual").transform; visual.SetParent(transform, false);
            void Part(Vector3 p, Vector3 s, Material m)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(visual, false); c.transform.localPosition = p; c.transform.localScale = s; c.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            Part(new Vector3(0, 0.025f, 0), new Vector3(0.34f, 0.05f, 0.46f), cover);
            Part(new Vector3(0.012f, 0.025f, 0), new Vector3(0.31f, 0.056f, 0.43f), page);
            Part(new Vector3(0, 0.054f, 0.12f), new Vector3(0.345f, 0.006f, 0.05f), band);
            Part(new Vector3(-0.17f, 0.025f, 0), new Vector3(0.012f, 0.056f, 0.47f), band);
            glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 0.4f;
            glow.type = LightType.Point; glow.range = 3.2f; glow.color = new Color(1f, 0.8f, 0.95f); glow.intensity = 0f; glow.shadows = LightShadows.None;
            Refresh();
        }

        bool Visible => Quests.Log.IsActive(Quests.LegendBooks) && !Found(chapter);
        void Refresh() { bool v = Visible; if (visual.gameObject.activeSelf != v) visual.gameObject.SetActive(v); glow.enabled = v; }

        void Update()
        {
            Refresh();
            if (!visual.gameObject.activeSelf) return;
            t += Time.unscaledDeltaTime;
            visual.localPosition = Vector3.up * (0.08f + Mathf.Sin(t * 1.6f + chapter) * 0.04f);
            visual.localRotation = Quaternion.Euler(0, t * 20f, 0);
            glow.intensity = 1.6f + Mathf.Sin(t * 2.2f) * 0.5f;
            glow.color = Color.HSVToRGB(Mathf.Repeat(t * 0.08f + chapter * 0.2f, 1f), 0.35f, 1f);   // 무지개빛으로 천천히
            if (UIState.Paused || UI.LegendScroll.Showing) return;
            if (Time.time > nextSpark) { nextSpark = Time.time + 0.7f; SparkBurst.Spawn(transform.position + Vector3.up * 0.2f, Vector3.up, 3, 0.6f, glow.color); }
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            float d = Vector3.Distance(player.position + Vector3.up * 0.6f, transform.position);
            if (d < Reach) Interaction.Offer(this, d, $"F   빛나는 책 읽기 — 「{RainbowLegend.Chapters[chapter].title}」", Read);
        }

        void Read()
        {
            if (!Visible) return;
            int ch = chapter;
            UI.LegendScroll.PlayChapter(ch, () =>
            {
                if (Found(ch)) return;
                Quests.Log.Accept(FoundId(ch)); Quests.Log.Complete(FoundId(ch));
                var bag = Quests.Bag; if (bag != null) { int left = bag.Add("legend_book", 1); if (left > 0) ItemPickup.Spawn("legend_book", left, transform.position + Vector3.up * 0.3f, 1f); }
                int n = FoundCount();
                Toast.Show(n >= RainbowLegend.Chapters.Length ? "전설의 책 5권을 모두 찾았다! 사서에게 돌려주자." : $"전설의 책을 찾았다 ({n}/{RainbowLegend.Chapters.Length})");
                Quests.Refresh();
            });
        }
    }
}
