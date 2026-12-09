using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static MoominAction.UI.UIFactory;

namespace MoominAction.UI
{
    /// <summary>
    /// 베타 테스트 완결 엔딩(사용자 요청): 고래들을 바다로 돌려보낸 뒤 배웅 대화가 닫히면 한 번(Quests.Log "beta_clear").
    ///  ① 장면 5 — 화면 가득한 그림(천천히 다가가며 옆으로 흐름 · 교차) + 아래 어두운 띠 위에 머리글(금빛) · 글 줄이 하나씩(BetaEndingText.Story)
    ///  ② 제목 카드 "민미의 모험 — 베타 테스트 완결 —"
    ///  ③ 흑막 — 어두운 바다 밑 그림 · 떨어지는 검은 깃털 · 붉은 대사 → "??? — 정체를 알 수 없는 그림자" → "다음 이야기 — 세 친구가 처음 만난 바다"
    ///  ④ 크레딧(아래에서 위로 흐름: 게임 디렉터 이선우 · 그 밖의 모든 역할 클로드 · 영감을 준 게임 · 글꼴 · 고마운 분) → THANK YOU FOR PLAYING
    ///  ⑤ 베타 클리어 보상 카드(민미 날개 아이콘 · 쓰는 법) → 닫으면 날개 지급 · 게임 계속
    /// 조작: 클릭 · Space · E · F = 다음 줄(크레딧은 빨리 감기), Esc = 보상 카드로 건너뛰기. 열린 동안 UIState.Paused(실제 시간).
    /// 그림 Resources/UI/Ending/&lt;키&gt;(tools/ending_art.py — 사용자 그림으로 바꿔 넣어도 됨) · mural_N 은 천상국 벽화.
    /// </summary>
    public class BetaEnding : MonoBehaviour
    {
        static BetaEnding inst;
        public static bool Showing => inst != null;
        public static bool Cleared => Quests.Log.IsDone(BetaEndingText.ClearId);

        /// <summary>처음 한 번만(이미 봤으면 아무것도 안 함).</summary>
        public static void PlayIfFirst() { if (!Cleared) Play(); }
        public static void Play(Action done = null)
        {
            if (inst != null) return;
            var go = new GameObject("BetaEnding"); inst = go.AddComponent<BetaEnding>(); inst.waiting = true; inst.onDone = done;   // 대화·메뉴가 닫힌 뒤 시작
        }
        bool waiting; Action onDone;
        void OnDestroy() { if (inst == this) inst = null; }

        static readonly Color Cream = new Color(1f, 0.96f, 0.88f), Blood = new Color(1f, 0.32f, 0.3f), GoldTop = new Color(0.98f, 0.84f, 0.46f), GoldBottom = new Color(0.7f, 0.46f, 0.14f);

        Canvas canvas; CanvasGroup all; RectTransform root; Image black, band, night; RawImage[] pics = new RawImage[2]; int front; Text heading, bigTitle, subTitle, hint;
        readonly List<Text> lines = new(); RectTransform credits, feathers; bool advance, skip, wasPaused, fast; float panT; Vector2 panDir = new Vector2(1, 0.3f);

        void Build()
        {
            wasPaused = UIState.Paused; UIState.SetPaused(true);
            canvas = MakeCanvas(transform, "EndingCanvas", 990); all = canvas.gameObject.AddComponent<CanvasGroup>(); all.alpha = 0; root = (RectTransform)canvas.transform;
            black = Box(root, "Black", Color.black); Stretch(black.rectTransform);
            for (int i = 0; i < 2; i++)
            {
                var r = NewRect("Scene" + i, root); At(r, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
                pics[i] = r.gameObject.AddComponent<RawImage>(); pics[i].raycastTarget = false; pics[i].color = new Color(1, 1, 1, 0);
            }
            band = Img(root, "Band", null, new Color(1, 1, 1, 0f), false); Set(band.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(.5f, 0), Vector2.zero, new Vector2(0, 640));
            band.sprite = BandSprite();
            feathers = NewRect("Feathers", root); Stretch(feathers);
            heading = Gold(StyleDisplay(Txt(root, "", 54, Color.white, TextAnchor.MiddleCenter), true)); At(heading.rectTransform, new Vector2(.5f, 0), new Vector2(0, 372), new Vector2(1600, 80));
            for (int i = 0; i < 6; i++)
            {
                var t = Txt(root, "", 31, Cream, TextAnchor.MiddleCenter, FontStyle.Normal, "Line" + i); t.font = UITheme.BodyFont; t.horizontalOverflow = HorizontalWrapMode.Wrap;
                At(t.rectTransform, new Vector2(.5f, 0), new Vector2(0, 300 - i * 52), new Vector2(1500, 50)); t.color = new Color(Cream.r, Cream.g, Cream.b, 0); lines.Add(t);
            }
            night = Box(root, "Night", Color.black); Stretch(night.rectTransform); night.color = new Color(0, 0, 0, 0);
            bigTitle = Gold(StyleDisplay(Txt(root, BetaEndingText.GameTitle, 120, Color.white, TextAnchor.MiddleCenter), true)); At(bigTitle.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 40), new Vector2(1600, 170)); Alpha(bigTitle, 0);
            subTitle = StyleHeading(Txt(root, BetaEndingText.BetaTitle, 40, Cream, TextAnchor.MiddleCenter)); At(subTitle.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -90), new Vector2(1600, 60)); Alpha(subTitle, 0);
            credits = NewRect("Credits", root); Set(credits, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 1f), new Vector2(0, -40), new Vector2(1400, 10));
            hint = Txt(root, "클릭 · Space  다음      Esc  건너뛰기", 18, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleRight); At(hint.rectTransform, new Vector2(1, 0), new Vector2(-180, 26), new Vector2(520, 30));
        }

        /// <summary>아래가 짙고 위로 갈수록 투명해지는 띠(글 읽기 쉽게).</summary>
        static Sprite BandSprite()
        {
            var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++) { float a = Mathf.Pow(1f - y / 127f, 0.8f) * 0.9f; for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(0, 0, 0, a)); }
            tex.Apply(); return Sprite.Create(tex, new Rect(0, 0, 4, 128), new Vector2(.5f, .5f));
        }
        static Text Gold(Text t)
        {
            var g = t.GetComponent<UIGradient>(); if (g == null) g = t.gameObject.AddComponent<UIGradient>(); g.top = GoldTop; g.bottom = GoldBottom;
            var gl = t.GetComponent<TextGlow>(); if (gl == null) gl = t.gameObject.AddComponent<TextGlow>(); gl.color = new Color(1f, 0.8f, 0.35f, 0.35f); gl.radius = 4f;
            return t;
        }
        static void Alpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

        void Update()
        {
            if (waiting)
            {
                if (UIState.Paused || LegendScroll.Showing || SceneFader.Busy) return;
                waiting = false; Build(); StartCoroutine(Run(onDone)); return;
            }
            if (InputAdapter.CancelPressed()) skip = true;
            else if (InputAdapter.AdvancePressed()) advance = true;
            panT += Time.unscaledDeltaTime;
            var p = pics[front]; if (p.texture != null)                                                    // 천천히 다가가며 옆으로 흐름
            {
                float k = Mathf.Clamp01(panT / 14f), s = 1.04f + 0.07f * k;
                p.rectTransform.localScale = new Vector3(s, s, 1); p.rectTransform.anchoredPosition = panDir * (k * 40f - 20f);
            }
        }

        static Texture2D Load(string key) => Resources.Load<Texture2D>(key.StartsWith("mural_") ? "World/Murals/" + key : "UI/Ending/" + key);

        IEnumerator Show(string key, float seconds)
        {
            var tex = Load(key); int back = 1 - front; var b = pics[back]; b.texture = tex; b.transform.SetSiblingIndex(pics[front].transform.GetSiblingIndex());
            if (tex == null) b.color = new Color(1, 1, 1, 0);
            b.rectTransform.localScale = Vector3.one * 1.04f; b.rectTransform.anchoredPosition = Vector2.zero;
            panDir = new Vector2(UnityEngine.Random.value < 0.5f ? -1f : 1f, UnityEngine.Random.Range(-0.4f, 0.4f));
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                if (tex != null) Alpha(b, t); Alpha(pics[front], 1f - t); yield return null;
            }
            if (tex != null) Alpha(b, 1f); Alpha(pics[front], 0f);
            pics[front].texture = null; front = back; panT = 0f;
        }

        /// <summary>기다리기(실제 시간) — 클릭하면 바로 넘어감. 건너뛰기면 즉시.</summary>
        IEnumerator Hold(float seconds)
        {
            advance = false;
            for (float t = 0; t < seconds && !advance && !skip; t += Time.unscaledDeltaTime) yield return null;
            advance = false;
        }
        static IEnumerator Fade(Graphic g, float to, float seconds)
        {
            float from = g.color.a;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / seconds) { Alpha(g, Mathf.Lerp(from, to, t * t * (3 - 2 * t))); yield return null; }
            Alpha(g, to);
        }

        IEnumerator Run(Action done)
        {
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.2f) { all.alpha = t; yield return null; }
            all.alpha = 1;
            yield return Fade(band, 1f, 0.01f);
            foreach (var page in BetaEndingText.Story) { if (skip) break; yield return Page(page, false); }
            if (!skip) yield return TitleCard();
            if (!skip) yield return Page(BetaEndingText.Shadow, true);
            if (!skip) yield return Next();
            if (!skip) yield return Credits();
            skip = false;
            yield return Reward();
            Grant();
            for (float t = 1f; t > 0; t -= Time.unscaledDeltaTime / 0.8f) { all.alpha = t; yield return null; }
            if (!wasPaused) UIState.SetPaused(false);
            Destroy(gameObject);
            Toast.Show(BetaEndingText.AfterLine);
            done?.Invoke();
        }

        IEnumerator Page(BetaEndingText.Page page, bool dark)
        {
            foreach (var l in lines) Alpha(l, 0);
            yield return Fade(heading, 0f, 0.4f);
            if (dark) { SynthSfx.Play(SynthSfx.Kind.Rumble, 0.6f, 0.6f); StartCoroutine(Feathers()); }
            yield return Show(page.image, 1.6f);
            heading.text = page.heading; yield return Fade(heading, 1f, 0.8f);
            int max = Mathf.Min(page.lines.Length, lines.Count);
            for (int i = 0; i < max && !skip; i++)
            {
                var l = lines[i];
                l.text = page.lines[i];
                bool quote = page.lines[i].StartsWith("\"");
                var c = dark && quote ? Blood : Cream; l.color = new Color(c.r, c.g, c.b, 0);
                l.rectTransform.anchoredPosition = new Vector2(0, 300 - i * 52);
                yield return Fade(l, 1f, 0.7f);
                yield return Hold(Mathf.Clamp(page.lines[i].Length * 0.075f, 2.4f, 5f));
            }
            if (dark && !skip)
            {
                heading.text = BetaEndingText.ShadowName; heading.color = Blood; yield return Hold(2.5f);
            }
            yield return Hold(0.8f);
            foreach (var l in lines) StartCoroutine(Fade(l, 0f, 0.6f));
            yield return Fade(heading, 0f, 0.6f); heading.color = Color.white;
        }

        IEnumerator TitleCard()
        {
            yield return Fade(night, 1f, 1.4f);
            SynthSfx.Play(SynthSfx.Kind.Shine, 0.7f, 1f);
            StartCoroutine(Fade(bigTitle, 1f, 1.6f)); yield return Hold(1.0f); yield return Fade(subTitle, 1f, 1.2f);
            yield return Hold(3.6f);
            StartCoroutine(Fade(subTitle, 0f, 1f)); yield return Fade(bigTitle, 0f, 1.2f);
            yield return Fade(night, 0f, 0.8f);
        }

        IEnumerator Feathers()
        {
            var list = new List<(RectTransform r, float vx, float vy, float spin)>();
            for (int i = 0; i < 22; i++)
            {
                var img = Box(feathers, "Feather", new Color(0.03f, 0.03f, 0.06f, 0.9f)); var r = img.rectTransform;
                At(r, new Vector2(.5f, .5f), new Vector2(UnityEngine.Random.Range(-960f, 960f), UnityEngine.Random.Range(560f, 1400f)), new Vector2(UnityEngine.Random.Range(8f, 14f), UnityEngine.Random.Range(50f, 90f)));
                r.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-60f, 60f)); var o = img.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.35f, 0.38f, 0.7f, 0.5f);
                list.Add((r, UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(40f, 90f), UnityEngine.Random.Range(-40f, 40f)));
            }
            float life = 0f;
            while (life < 26f && this != null)
            {
                float dt = Time.unscaledDeltaTime; life += dt;
                foreach (var (r, vx, vy, spin) in list)
                {
                    if (r == null) continue; var p = r.anchoredPosition; p += new Vector2(vx + Mathf.Sin(life * 1.3f + p.y * 0.01f) * 40f, -vy) * dt;
                    if (p.y < -620f) p.y = 620f; r.anchoredPosition = p; r.Rotate(0, 0, spin * dt);
                }
                if (life > 22f) foreach (var (r, _, _, _) in list) if (r != null) { var g = r.GetComponent<Image>(); Alpha(g, Mathf.Max(0, g.color.a - dt * 0.4f)); }
                yield return null;
            }
            foreach (var (r, _, _, _) in list) if (r != null) Destroy(r.gameObject);
        }

        IEnumerator Next()
        {
            yield return Fade(night, 1f, 1.2f);
            subTitle.text = BetaEndingText.NextTitle; bigTitle.text = "To be continued…"; bigTitle.fontSize = 84;
            StartCoroutine(Fade(bigTitle, 1f, 1.2f)); yield return Hold(0.8f); yield return Fade(subTitle, 1f, 1f);
            yield return Hold(3.2f);
            StartCoroutine(Fade(subTitle, 0f, 0.8f)); yield return Fade(bigTitle, 0f, 0.8f);
        }

        // ── 크레딧
        float cy;
        void AddCredit(string text, int size, Color color, float gapAfter, bool gold = false, bool display = false)
        {
            var t = Txt(credits, text, size, color, TextAnchor.MiddleCenter); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (display) StyleDisplay(t, true); else if (gold) StyleHeading(t); else t.font = UITheme.BodyFont;
            if (gold || display) Gold(t);
            Set(t.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0, -cy), new Vector2(1400, size * 1.5f));
            cy += size * 1.5f + gapAfter;
        }
        IEnumerator Credits()
        {
            var tex = Load("mural_1"); if (tex != null) { yield return Show("mural_1", 0.01f); Alpha(pics[front], 0.25f); }
            yield return Fade(night, 0.55f, 1f);
            band.color = new Color(1, 1, 1, 0);
            cy = 0f;
            AddCredit(BetaEndingText.GameTitle, 72, Color.white, 6, display: true);
            AddCredit("베타 테스트", 30, Cream, 110);
            foreach (var (role, names) in BetaEndingText.Staff)
            {
                AddCredit(role, 28, Color.white, 4, gold: true);
                foreach (var n in names) AddCredit(n, n == BetaEndingText.Director ? 46 : 38, Cream, 6);
                cy += 54f;
            }
            cy += 40f; AddCredit("영감을 준 게임", 28, Color.white, 10, gold: true);
            foreach (var g in BetaEndingText.Inspirations) AddCredit(g, 34, Cream, 4);
            cy += 70f; AddCredit("사용한 글꼴", 24, Color.white, 8, gold: true);
            AddCredit(string.Join(" · ", BetaEndingText.Fonts), 28, Cream, 70);
            AddCredit("그리고 특별히 고마운", 28, Color.white, 8, gold: true);
            AddCredit(BetaEndingText.Thanks, 40, Cream, 260);
            AddCredit("THANK YOU FOR PLAYING", 64, Color.white, 0, display: true);
            float total = cy; credits.sizeDelta = new Vector2(1400, total);
            float y = -40f, end = 540f + total - 560f;                                                      // 마지막 줄이 화면 가운데에 올 때까지
            advance = false;
            while (y < end && !skip)
            {
                if (advance) { fast = !fast; advance = false; }
                y += Time.unscaledDeltaTime * (fast ? 360f : 72f); credits.anchoredPosition = new Vector2(0, y); yield return null;
            }
            fast = false;
            yield return Hold(3.5f);
            yield return Fade(night, 1f, 1.2f);
            foreach (Transform c in credits) Destroy(c.gameObject);
            Alpha(pics[front], 0f);
        }

        IEnumerator Reward()
        {
            Alpha(night, 1f); foreach (var l in lines) Alpha(l, 0); Alpha(heading, 0); Alpha(bigTitle, 0); Alpha(subTitle, 0);
            foreach (Transform c in credits) Destroy(c.gameObject);
            var card = NewRect("RewardCard", root); At(card, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 620)); var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0;
            var frame = Img(card, "Frame", UITheme.Art("Legend", "ImageFrame", new Vector4(30, 30, 30, 30)), new Color(1, 1, 1, 0.95f)); Stretch(frame.rectTransform);
            var fill = Box(card, "Fill", new Color(0.06f, 0.07f, 0.12f, 0.92f)); Stretch(fill.rectTransform, 18);
            var t1 = Gold(StyleDisplay(Txt(card, "— " + BetaEndingText.RewardTitle + " —", 46, Color.white, TextAnchor.MiddleCenter), true)); At(t1.rectTransform, new Vector2(.5f, 1), new Vector2(0, -70), new Vector2(900, 70));
            var iconSp = Resources.Load<Texture2D>("ItemIcons/" + BetaEndingText.RewardItem);
            var ic = NewRect("Icon", card); At(ic, new Vector2(.5f, .5f), new Vector2(0, 50), new Vector2(300, 300)); var ri = ic.gameObject.AddComponent<RawImage>(); ri.texture = iconSp; ri.raycastTarget = false; if (iconSp == null) ri.color = new Color(0.86f, 0.93f, 1f);
            var d = ItemDatabase.Get(BetaEndingText.RewardItem);
            var t2 = StyleHeading(Txt(card, d != null ? d.name : "민미 날개", 40, Cream, TextAnchor.MiddleCenter)); At(t2.rectTransform, new Vector2(.5f, 0), new Vector2(0, 175), new Vector2(900, 56));
            var t3 = Txt(card, BetaEndingText.RewardLine, 22, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleCenter); t3.font = UITheme.BodyFont; t3.horizontalOverflow = HorizontalWrapMode.Wrap; At(t3.rectTransform, new Vector2(.5f, 0), new Vector2(0, 112), new Vector2(880, 64));
            var t4 = Txt(card, "클릭하면 모험으로 돌아갑니다", 20, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter); At(t4.rectTransform, new Vector2(.5f, 0), new Vector2(0, 46), new Vector2(880, 30));
            SynthSfx.Play(SynthSfx.Kind.Shine, 0.8f, 1.25f);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.8f) { cg.alpha = t; card.localScale = Vector3.one * (0.92f + 0.08f * t); yield return null; }
            cg.alpha = 1; card.localScale = Vector3.one;
            float spin = 0f; advance = false; skip = false;
            while (!advance && !skip)                                                                      // 아이콘이 둥실 + 반짝
            {
                spin += Time.unscaledDeltaTime; ic.anchoredPosition = new Vector2(0, 50 + Mathf.Sin(spin * 2f) * 8f); ic.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(spin * 1.3f) * 4f);
                yield return null;
            }
        }

        /// <summary>베타 클리어 기록 + 민미 날개(이미 있으면 다시 주지 않음).</summary>
        static void Grant()
        {
            EmperorDuck.Mark(BetaEndingText.ClearId);
            if (!EmperorDuck.Owns(BetaEndingText.RewardItem)) EmperorDuck.Give(BetaEndingText.RewardItem);
        }
    }
}
