using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static MoominAction.UI.UIFactory;

namespace MoominAction.UI
{
    /// <summary>
    /// 「레인보우 딸기의 전설」 두루마리 연출(사용자 추천): 오래된 양피지 위에 금빛 글자가 한 줄씩 나타나고, 바다·대지·하늘의 세 왕국 그림이 차례로 비침.
    /// 마지막 질문이 나타난 뒤 화면이 어두워지고 맺음말 → 닫힘. 글은 Story/RainbowLegend(순수 C#).
    ///   PlayAll   — 전문(게임 시작 프롤로그 · 도서관 책 5권을 모두 읽었을 때)
    ///   PlayChapter(i) — 책 한 권(도서관 전설 책 — 5권째면 끝에 암전)
    ///   PlayMural(m)   — 천상국 메인홀 벽화 한 점(벽화 이름 · 설명 + 그 장)
    /// 조작: 클릭 · Space · E · F = 다음 줄(글이 나타나는 중이면 바로 다 보이기), Esc = 건너뛰기. 열린 동안 UIState.Paused(실제 시간으로 움직임).
    /// 그림 Resources/UI/Legend/Scroll·ImageFrame(tools/legend_art.py) + 왕국 sea/land/sky · 벽화 Resources/World/Murals/mural_N.
    /// 배치 숫자는 tools/legend_mock.py 와 같게.
    /// </summary>
    public class LegendScroll : MonoBehaviour
    {
        // 배치(UI 단위, 1920×1080 화면 가운데 기준) — tools/legend_mock.py 와 같게
        // 2단: 왼쪽 = 큰 그림(가로 그림 940×529 · 세로 그림 497×700) · 오른쪽 = 글 줄(세로로 쌓이고 넘치면 오래된 줄부터 사라짐)
        public const float ScrollW = 1860f, ScrollH = 1064f, TitleY = 418f, HeadY = 368f, ImageX = -310f, ImageY = -40f, ImageW = 940f, ImageH = 700f, FramePad = 16f,
                           TextX = 505f, TextTop = 320f, TextH = 700f, TextW = 560f, LineGap = 18f, HintX = 505f, HintY = -438f;
        public const int TitleSize = 50, HeadSize = 28, LineSize = 29, HintSize = 18;
        public static readonly Color GoldTop = new Color(0.98f, 0.82f, 0.42f), GoldBottom = new Color(0.66f, 0.42f, 0.10f),
                                     InkShadow = new Color(0.20f, 0.10f, 0.03f, 0.85f), GlowColor = new Color(1f, 0.80f, 0.35f, 0.30f), HintColor = new Color(0.35f, 0.22f, 0.10f, 0.85f);

        static LegendScroll inst;
        public static bool Showing => inst != null;

        public static void PlayAll(Action done = null) => Begin(s => s.StartCoroutine(s.All(done)));
        public static void PlayChapter(int chapter, Action done = null) => Begin(s => s.StartCoroutine(s.One(Mathf.Clamp(chapter, 0, RainbowLegend.Chapters.Length - 1), done)));
        public static void PlayMural(int mural, Action done = null) => Begin(s => s.StartCoroutine(s.Mural(Mathf.Clamp(mural, 0, RainbowLegend.Murals.Length - 1), done)));

        static void Begin(Action<LegendScroll> run)
        {
            if (inst != null) return;
            var go = new GameObject("LegendScroll"); inst = go.AddComponent<LegendScroll>(); inst.Build(); run(inst);
        }

        class Row { public Text text; public CanvasGroup group; public float height, y; public bool dying; }

        Canvas canvas; CanvasGroup all; Image backdrop, night, scroll, frame; Text title, head, hint, epilogue; RawImage[] pics = new RawImage[2]; int front;
        RectTransform textArea; readonly List<Row> rows = new(); Vector2 frameTarget = new Vector2(ImageW, ImageH); bool advance, skip, wasPaused;

        void Build()
        {
            wasPaused = UIState.Paused; UIState.SetPaused(true);
            canvas = MakeCanvas(transform, "LegendCanvas", 950); all = canvas.gameObject.AddComponent<CanvasGroup>(); all.alpha = 0;
            var root = (RectTransform)canvas.transform;
            backdrop = Box(root, "Backdrop", new Color(0.02f, 0.015f, 0.01f, 0.88f)); Stretch(backdrop.rectTransform);
            scroll = Img(root, "Scroll", UITheme.Art("Legend", "Scroll"), Color.white, false); At(scroll.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(ScrollW, ScrollH));
            if (scroll.sprite == null) scroll.color = new Color(0.84f, 0.74f, 0.55f);
            title = Gold(StyleDisplay(Txt(root, RainbowLegend.Title, TitleSize, Color.white, TextAnchor.MiddleCenter), true)); At(title.rectTransform, new Vector2(.5f, .5f), new Vector2(0, TitleY), new Vector2(1300, 70));
            head = Gold(StyleHeading(Txt(root, "", HeadSize, Color.white, TextAnchor.MiddleCenter))); At(head.rectTransform, new Vector2(.5f, .5f), new Vector2(0, HeadY), new Vector2(1300, 40));

            frame = Img(root, "Frame", UITheme.Art("Legend", "ImageFrame", new Vector4(30, 30, 30, 30)), Color.white); At(frame.rectTransform, new Vector2(.5f, .5f), new Vector2(ImageX, ImageY), frameTarget + Vector2.one * FramePad * 2);
            frame.color = new Color(1, 1, 1, 0);
            for (int i = 0; i < 2; i++)
            {
                var r = NewRect("Picture" + i, root); At(r, new Vector2(.5f, .5f), new Vector2(ImageX, ImageY), frameTarget);
                pics[i] = r.gameObject.AddComponent<RawImage>(); pics[i].raycastTarget = false; pics[i].color = new Color(1f, .95f, .86f, 0f);
            }

            textArea = NewRect("Lines", root); Set(textArea, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, 1f), new Vector2(TextX, TextTop), new Vector2(TextW, TextH));
            hint = Txt(root, "클릭 · Space  다음      Esc  건너뛰기", HintSize, HintColor, TextAnchor.MiddleCenter); At(hint.rectTransform, new Vector2(.5f, .5f), new Vector2(HintX, HintY), new Vector2(TextW, 30));
            if (hint.TryGetComponent<Shadow>(out var hs)) hs.enabled = false;

            night = Box(root, "Night", Color.black); Stretch(night.rectTransform); night.color = new Color(0, 0, 0, 0);
            epilogue = Gold(StyleDisplay(Txt(root, RainbowLegend.Epilogue, 40, Color.white, TextAnchor.MiddleCenter), true)); At(epilogue.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 80));
            epilogue.color = new Color(1, 1, 1, 0);
        }

        /// <summary>금빛 글자: 위 밝은 금 → 아래 짙은 금, 짙은 갈색 그림자, 은은한 빛.</summary>
        static Text Gold(Text t)
        {
            var g = t.GetComponent<UIGradient>(); if (g == null) g = t.gameObject.AddComponent<UIGradient>();
            g.top = GoldTop; g.bottom = GoldBottom;
            if (t.TryGetComponent<Shadow>(out var sh)) { sh.effectColor = InkShadow; sh.effectDistance = new Vector2(1.5f, -2f); }
            var gl = t.GetComponent<TextGlow>(); if (gl == null) gl = t.gameObject.AddComponent<TextGlow>();
            gl.color = GlowColor; gl.radius = 3f;
            return t;
        }

        void Update()
        {
            if (InputAdapter.CancelPressed()) skip = true;
            else if (InputAdapter.AdvancePressed()) advance = true;
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 9f);
            foreach (var r in rows) { var p = r.text.rectTransform.anchoredPosition; r.text.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(p.y, r.y, k)); }
            var fr = frame.rectTransform; fr.sizeDelta = Vector2.Lerp(fr.sizeDelta, frameTarget + Vector2.one * FramePad * 2, k);
            foreach (var p in pics) p.rectTransform.sizeDelta = Vector2.Lerp(p.rectTransform.sizeDelta, FitSize(p.texture), k);
        }

        void OnDestroy() { if (inst == this) inst = null; }

        // ── 순서 ──
        IEnumerator All(Action done)
        {
            head.text = RainbowLegend.Subtitle; SetImage("mural_1", true);
            yield return Open();
            yield return Hold(2.6f);
            for (int c = 0; c < RainbowLegend.Chapters.Length && !skip; c++) yield return Chapter(c, c == 0);
            if (!skip) yield return Darken();
            yield return Close(done);
        }

        IEnumerator One(int c, Action done)
        {
            head.text = RainbowLegend.Chapters[c].title; SetImage(FirstImage(c), true);
            yield return Open();
            yield return Chapter(c, true);
            if (!skip && c == RainbowLegend.Chapters.Length - 1) yield return Darken();
            else if (!skip) yield return Hold(1.2f);
            yield return Close(done);
        }

        IEnumerator Mural(int m, Action done)
        {
            var mu = RainbowLegend.Murals[m];
            title.text = mu.title; head.text = "천상국 메인홀 벽화 · " + RainbowLegend.Chapters[mu.chapter].title; SetImage(mu.id, true);
            yield return Open();
            yield return ShowLine(new RainbowLegend.Line(mu.caption));
            if (!skip) yield return Chapter(mu.chapter, true, mu.id);
            if (!skip) yield return Hold(1.2f);
            yield return Close(done);
        }

        /// <summary>장 하나: 제목을 바꾸고(처음이 아니면) 줄을 한 줄씩. keepImage = 벽화 모드에서 벽화 그림 유지.</summary>
        IEnumerator Chapter(int c, bool first, string keepImage = null)
        {
            var ch = RainbowLegend.Chapters[c];
            if (!first)
            {
                yield return ClearRows();
                yield return FadeText(head, 0f, .35f); head.text = ch.title; yield return FadeText(head, 1f, .5f);
            }
            foreach (var l in ch.lines)
            {
                if (skip) yield break;
                yield return ShowLine(keepImage != null ? new RainbowLegend.Line(l.text) : l);
            }
        }

        IEnumerator ShowLine(RainbowLegend.Line l)
        {
            if (!string.IsNullOrEmpty(l.image)) SetImage(l.image, false);
            var t = Gold(Txt(textArea, l.text, LineSize, Color.white, TextAnchor.UpperCenter, FontStyle.Normal, "Line"));
            t.font = UITheme.BodyFont; t.lineSpacing = 1.15f;
            Set(t.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(.5f, 1f), Vector2.zero, new Vector2(TextW, 40));
            float h = Mathf.Max(LineSize * 1.4f, t.preferredHeight); t.rectTransform.sizeDelta = new Vector2(TextW, h);
            var row = new Row { text = t, group = t.gameObject.AddComponent<CanvasGroup>(), height = h }; row.group.alpha = 0;
            // 넘치면 오래된 줄부터 사라짐
            while (Total() + h > TextH && rows.Exists(r => !r.dying)) StartCoroutine(Kill(rows.Find(r => !r.dying)));
            row.y = -Total(); t.rectTransform.anchoredPosition = new Vector2(0, row.y - 14f); rows.Add(row);
            advance = false;
            for (float a = 0; a < 1f && !skip; a += Time.unscaledDeltaTime / .9f)
            {
                if (advance) { advance = false; break; }
                row.group.alpha = a; yield return null;
            }
            row.group.alpha = 1f;
            yield return Hold(Mathf.Min(6f, 1.4f + l.text.Length * 0.05f));
        }

        float Total() { float s = 0; foreach (var r in rows) if (!r.dying) s += r.height + LineGap; return s; }

        void Relayout() { float y = 0; foreach (var r in rows) { if (r.dying) continue; r.y = -y; y += r.height + LineGap; } }

        IEnumerator Kill(Row r)
        {
            r.dying = true; Relayout();
            for (float a = r.group.alpha; a > 0; a -= Time.unscaledDeltaTime / .3f) { r.group.alpha = a; yield return null; }
            rows.Remove(r); Destroy(r.text.gameObject);
        }

        IEnumerator ClearRows()
        {
            foreach (var r in rows.ToArray()) if (!r.dying) StartCoroutine(Kill(r));
            float t = 0; while (rows.Count > 0 && t < 1f) { t += Time.unscaledDeltaTime; yield return null; }
        }

        /// <summary>기다리기(입력이 오면 바로 넘어감).</summary>
        IEnumerator Hold(float seconds)
        {
            advance = false;
            for (float t = 0; t < seconds && !skip; t += Time.unscaledDeltaTime) { if (advance) { advance = false; yield break; } yield return null; }
        }

        IEnumerator Open()
        {
            var sr = scroll.rectTransform;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / .7f)
            {
                float e = 1f - (1f - t) * (1f - t); all.alpha = e; sr.localScale = new Vector3(1f, Mathf.Lerp(.35f, 1f, e), 1f); yield return null;
            }
            all.alpha = 1; sr.localScale = Vector3.one;
        }

        /// <summary>마지막 질문 뒤 암전 → 맺음말.</summary>
        IEnumerator Darken()
        {
            yield return Hold(1.6f);
            for (float t = 0; t < 1f && !skip; t += Time.unscaledDeltaTime / 2.4f) { night.color = new Color(0, 0, 0, t * t); yield return null; }
            night.color = Color.black;
            if (skip) yield break;
            yield return FadeText(epilogue, 1f, 1.2f);
            yield return Hold(3.2f);
            yield return FadeText(epilogue, 0f, .8f);
        }

        IEnumerator Close(Action done)
        {
            for (float t = 1f; t > 0; t -= Time.unscaledDeltaTime / .6f) { all.alpha = t; yield return null; }
            if (!wasPaused) UIState.SetPaused(false);
            Destroy(gameObject);
            done?.Invoke();
        }

        static IEnumerator FadeText(Text t, float to, float seconds)
        {
            float from = t.color.a;
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / seconds) { var c = t.color; c.a = Mathf.Lerp(from, to, k); t.color = c; yield return null; }
            var e = t.color; e.a = to; t.color = e;
        }

        // ── 그림 ──
        static string FirstImage(int c) { foreach (var l in RainbowLegend.Chapters[c].lines) if (!string.IsNullOrEmpty(l.image)) return l.image; return "mural_1"; }

        static readonly Dictionary<string, Texture2D> cache = new();
        static Texture2D Load(string id)
        {
            if (cache.TryGetValue(id, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>(id.StartsWith("mural_") ? "World/Murals/" + id : "UI/Legend/" + id);
            cache[id] = t; return t;
        }

        /// <summary>그림 칸(ImageW×ImageH) 안에 비율을 지켜 맞춘 크기.</summary>
        static Vector2 FitSize(Texture t)
        {
            if (t == null) return new Vector2(ImageW, ImageH);
            float a = (float)t.width / Mathf.Max(1, t.height), s = Mathf.Min(ImageW / a, ImageH);
            return new Vector2(s * a, s);
        }

        void SetImage(string id, bool instant)
        {
            var tex = Load(id); if (tex == null || pics[front].texture == tex) return;
            int back = 1 - front; pics[back].texture = tex; pics[back].rectTransform.sizeDelta = FitSize(tex); frameTarget = FitSize(tex);
            if (instant) { pics[back].color = new Color(1f, .95f, .86f, 1f); pics[front].color = new Color(1f, .95f, .86f, 0f); frame.color = Color.white; front = back; return; }
            StartCoroutine(Cross(pics[front], pics[back])); front = back;
        }

        IEnumerator Cross(RawImage from, RawImage to)
        {
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / .8f)
            {
                to.color = new Color(1f, .95f, .86f, t); from.color = new Color(1f, .95f, .86f, 1f - t); frame.color = Color.white; yield return null;
            }
            to.color = new Color(1f, .95f, .86f, 1f); from.color = new Color(1f, .95f, .86f, 0f);
        }
    }
}
