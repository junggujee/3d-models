using UnityEngine;
using UnityEngine.UI;
using static MoominAction.UI.UIFactory;

namespace MoominAction.UI
{
    /// <summary>
    /// 왼쪽 위 플레이어 정보 판 v2(2026-12 그래픽 개선 — 귀족풍 금박 판 하나에 모음, 글자는 판 위라 배경에 묻히지 않음):
    ///   레벨 원판(월계관) · 체력(녹색, 굵은 게이지) · 스태미나(연두) · 정신력(가운데 기준 ± — 파랑/금) · 에너지(청록) · 경험치(골드, 판 아래 가는 줄)
    ///   줄마다 [이름 …… 수치] 글자 + 그 아래 얇은 게이지. 체력은 줄었을 때만 붉은 [72%] 꼬리표, 맞으면 빨간 조각(DamageChunk) → 줄며 사라짐, 25% 아래면 붉게 깜빡.
    /// 수치·조각 계산은 순수 로직(Core/VitalsMath.cs). 스태미나는 HUD, 정신력·에너지는 CombatHUD 가 Set* 로 넣음(데이터 연결은 그대로).
    /// 확인은 클라우드 Unity 캡처(tools/cloud_unity).
    /// </summary>
    public class VitalBars
    {
        public static readonly Color HpColor = new Color(.36f, .86f, .22f), ChunkColor = new Color(.95f, .12f, .1f), ExpColor = new Color(1f, .8f, .2f),
            StaminaColor = new Color(.78f, .9f, .38f), EnergyColor = new Color(.28f, .86f, .92f), SanityPos = new Color(.98f, .8f, .35f), SanityNeg = new Color(.38f, .55f, .98f);
        public const float PanelW = 600, PanelH = 262;
        CharacterStats hp; Experience xp;
        RectTransform hpFill, hpChunk, expFill, expGain, barrierFill, stFill, enFill, sanPos, sanNeg; Image hpChunkImg, hpFillImg, expGainImg;
        Text hpValue, hpPct, expLabel, lvText, stValue, sanLabel, enValue; RectTransform hpTag;
        public RectTransform Root { get; private set; }
        readonly DamageChunk chunk = new(); float expShown, expGainT; int shownLevel;

        public void Build(Transform parent, CharacterStats stats, Experience exp)
        {
            hp = stats; xp = exp; var tl = new Vector2(0, 1);
            Root = HudArt.MakePanel(parent, "Vitals"); Set(Root, tl, tl, tl, new Vector2(18, -14), new Vector2(PanelW, PanelH));
            // 레벨 원판
            var medal = Img(Root, "Medal", HudArt.Medal, Color.white, false); Set(medal.rectTransform, tl, tl, new Vector2(.5f, .5f), new Vector2(64, -66), new Vector2(84, 84));
            lvText = StyleDisplay(Txt(medal.transform, "", 34, UITheme.GoldBright, TextAnchor.MiddleCenter), false); Stretch(lvText.rectTransform); Shadowed(lvText);
            var lvCap = Txt(Root, "LEVEL", 14, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold); Set(lvCap.rectTransform, tl, tl, new Vector2(.5f, .5f), new Vector2(64, -118), new Vector2(84, 18)); Shadowed(lvCap);
            float x0 = 120, w = PanelW - x0 - 28;
            // 체력(굵게)
            Label(Root, "체력", new Vector2(x0, -26), 22, out hpValue, w);
            var hpRoot = Gauge(Root, "HP", HudArt.BarFrame, new Vector2(x0 - 10, -40), new Vector2(w + 20, 34), 9f, HpColor, out hpFill, out hpFillImg, out hpChunk, out hpChunkImg);
            var bar = Box(hpFill.parent, "Barrier", new Color(1f, 0.99f, 0.95f, 0.55f)); barrierFill = bar.rectTransform; barrierFill.anchorMin = Vector2.zero; barrierFill.anchorMax = new Vector2(0, 1); barrierFill.offsetMin = barrierFill.offsetMax = Vector2.zero;   // 보호막(하얀 솜털 막)
            var fluff = Img(bar.transform, "Fluff", UITheme.SoftCircle, new Color(1, 1, 1, .5f), false); Stretch(fluff.rectTransform, -4);
            var tag = Img(Root, "Tag", BarArt.Tag, Color.white, true); hpTag = tag.rectTransform; Set(hpTag, tl, tl, new Vector2(1, .5f), new Vector2(x0 + w, -26), new Vector2(64, 26));
            hpPct = Txt(tag.transform, "", 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); Stretch(hpPct.rectTransform); Shadowed(hpPct);
            // 스태미나 · 정신력 · 에너지(가늘게)
            Label(Root, "스태미나", new Vector2(x0, -88), 18, out stValue, w);
            Gauge(Root, "ST", HudArt.BarFrameThin, new Vector2(x0 - 8, -98), new Vector2(w + 16, 22), 6f, StaminaColor, out stFill, out _, out _, out _);
            sanLabel = Txt(Root, "", 18, UITheme.Cream, TextAnchor.MiddleLeft, FontStyle.Bold); Set(sanLabel.rectTransform, tl, tl, new Vector2(0, .5f), new Vector2(x0, -132), new Vector2(w, 22)); Shadowed(sanLabel);
            var sg = Gauge(Root, "Sanity", HudArt.BarFrameThin, new Vector2(x0 - 8, -142), new Vector2(w + 16, 22), 6f, Color.clear, out var sanBase, out _, out _, out _);
            sanNeg = Box(sanBase.parent, "Neg", SanityNeg).rectTransform; sanPos = Box(sanBase.parent, "Pos", SanityPos).rectTransform;
            foreach (var r in new[] { sanNeg, sanPos }) { r.offsetMin = r.offsetMax = Vector2.zero; r.anchorMin = new Vector2(.5f, 0); r.anchorMax = new Vector2(.5f, 1); }
            var mid = Box(sanBase.parent, "Mid", UITheme.Cream); Set(mid.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(2, 4));
            Label(Root, "에너지", new Vector2(x0, -176), 18, out enValue, w);
            Gauge(Root, "Energy", HudArt.BarFrameThin, new Vector2(x0 - 8, -186), new Vector2(w + 16, 22), 6f, EnergyColor, out enFill, out _, out _, out _);
            // 경험치(판 아래 전체 폭)
            var expRoot = Gauge(Root, "EXP", HudArt.BarFrameThin, new Vector2(40, -214), new Vector2(PanelW - 80, 22), 6f, ExpColor, out expFill, out _, out expGain, out expGainImg);
            expGainImg.color = new Color(1f, .98f, .8f, 0f);
            expLabel = Txt(Root, "", 15, new Color(1f, .9f, .62f), TextAnchor.MiddleRight, FontStyle.Bold); Set(expLabel.rectTransform, tl, tl, new Vector2(1, .5f), new Vector2(PanelW - 52, -240), new Vector2(360, 18)); Shadowed(expLabel);
            var expCap = Txt(Root, "경험치", 15, UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold); Set(expCap.rectTransform, tl, tl, new Vector2(0, .5f), new Vector2(52, -240), new Vector2(120, 18)); Shadowed(expCap);
            chunk.Set(hp.HealthRatio); chunk.Advance(10f); expShown = xp != null ? xp.Ratio : 0f; shownLevel = xp != null ? xp.level : 1;
            if (xp != null) xp.Gained += _ => expGainT = 0.6f;
        }

        static void Shadowed(Text t) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .9f); o.effectDistance = new Vector2(1.5f, -1.5f); }
        /// <summary>줄 머리: 왼쪽 이름(금) + 오른쪽 수치(크림).</summary>
        static void Label(RectTransform root, string name, Vector2 pos, int size, out Text value, float w)
        {
            var tl = new Vector2(0, 1);
            var n = StyleHeading(Txt(root, name, size, UITheme.GoldBright, TextAnchor.MiddleLeft)); Set(n.rectTransform, tl, tl, new Vector2(0, .5f), pos, new Vector2(200, size + 6)); Shadowed(n);
            value = Txt(root, "", size, UITheme.Cream, TextAnchor.MiddleRight, FontStyle.Bold); Set(value.rectTransform, tl, tl, new Vector2(1, .5f), pos + new Vector2(w, 0), new Vector2(w - 120, size + 6)); Shadowed(value);
        }
        /// <summary>게이지: 홈 → (조각) → 채움 → 금 틀. inset = 틀 안 여백(1배 px, 위아래).</summary>
        static RectTransform Gauge(RectTransform parent, string name, Sprite frameSprite, Vector2 pos, Vector2 size, float inset, Color fillColor, out RectTransform fill, out Image fillImg, out RectTransform chunk, out Image chunkImg)
        {
            var tl = new Vector2(0, 1); var root = NewRect(name, parent); Set(root, tl, tl, tl, pos, size);
            float side = size.y * .75f;
            var back = Img(root, "Back", HudArt.Back, Color.white, true); Set(back.rectTransform, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero); back.rectTransform.offsetMin = new Vector2(side, inset); back.rectTransform.offsetMax = new Vector2(-side, -inset);
            var inner = NewRect("Inner", root); Stretch(inner); inner.offsetMin = new Vector2(side, inset); inner.offsetMax = new Vector2(-side, -inset);
            chunkImg = Img(inner, "Chunk", HudArt.Fill, ChunkColor, false); chunk = chunkImg.rectTransform; chunk.anchorMin = Vector2.zero; chunk.anchorMax = new Vector2(0, 1); chunk.offsetMin = chunk.offsetMax = Vector2.zero;
            fillImg = Img(inner, "Fill", HudArt.Fill, fillColor, false); fill = fillImg.rectTransform; fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            var frame = Img(root, "Frame", frameSprite, Color.white, true); Stretch(frame.rectTransform);
            return root;
        }

        public void SetStamina(float cur, float max) { float r = max > 0 ? Mathf.Clamp01(cur / max) : 0; stFill.anchorMax = new Vector2(r, 1); stValue.text = $"{Mathf.CeilToInt(cur)}/{Mathf.CeilToInt(max)}"; }
        public void SetEnergy(int cur, int max, float ratio) { enFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1); enValue.text = $"{cur}/{max}"; }
        /// <summary>정신력(-45~+45): 가운데에서 양쪽으로. text = "정신력 +12 · 안정 · 앞면 62%".</summary>
        public void SetSanity(float v01, string text, Color color) { sanPos.anchorMax = new Vector2(.5f + Mathf.Max(0, v01) * .5f, 1); sanNeg.anchorMin = new Vector2(.5f + Mathf.Min(0, v01) * .5f, 0); sanLabel.text = text; sanLabel.color = color; }

        public void Update(float dt)
        {
            // 체력: 비율 → 조각
            float r = hp.HealthRatio; chunk.Set(r); chunk.Advance(dt);
            hpFill.anchorMax = new Vector2(r, 1);
            hpChunk.anchorMin = new Vector2(r, 0); hpChunk.anchorMax = new Vector2(Mathf.Max(r, chunk.Top), 1);
            var cc = Color.Lerp(ChunkColor, Color.white, chunk.Flash * .6f); cc.a = chunk.Alpha; hpChunkImg.color = cc;
            hpFillImg.color = Color.Lerp(HpColor, new Color(.95f, .3f, .2f), r < .25f ? (.5f + .5f * Mathf.Sin(Time.unscaledTime * 8f)) * .5f : 0f);   // 위험하면 붉게 깜빡
            long cur = (long)Mathf.Ceil(hp.currentHealth), max = (long)Mathf.Ceil(hp.maxHealth);
            bool hurt = cur < max; hpTag.gameObject.SetActive(hurt);
            hpValue.text = $"{NumberFormat.Comma(cur)} / {NumberFormat.Comma(max)}" + (hp.barrier > 0.5f ? $"  <color=#FFF6DA>+보호막 {Mathf.CeilToInt(hp.barrier)}</color>" : "");
            hpValue.rectTransform.anchoredPosition = new Vector2(hpTag.anchoredPosition.x - (hurt ? 70 : 0), hpValue.rectTransform.anchoredPosition.y);
            if (hurt) hpPct.text = Mathf.FloorToInt(r * 100f) + "%";
            barrierFill.anchorMax = new Vector2(Mathf.Clamp01(hp.maxHealth > 0 ? hp.barrier / hp.maxHealth : 0f), 1);
            // 경험치: 부드럽게 차오름, 레벨 업이면 끝까지 → 0 → 새 값
            if (xp == null) return;
            float want = xp.Ratio;
            if (xp.level != shownLevel) { expShown = Mathf.MoveTowards(expShown, 1f, dt * 2.5f); if (expShown >= 1f) { expShown = 0f; shownLevel = xp.level; } }
            else expShown = Mathf.MoveTowards(expShown, want, dt * Mathf.Max(.6f, Mathf.Abs(want - expShown) * 4f));
            float gainTop = xp.level != shownLevel ? 1f : want;
            expFill.anchorMax = new Vector2(expShown, 1); expGain.anchorMin = new Vector2(expShown, 0); expGain.anchorMax = new Vector2(Mathf.Max(expShown, gainTop), 1);
            if (expGainT > 0) expGainT -= dt; expGainImg.color = new Color(1f, .98f, .8f, Mathf.Clamp01(expGainT / .6f) * .9f + (gainTop > expShown ? .35f : 0f));
            expLabel.text = $"{NumberFormat.Short(xp.exp)} / {NumberFormat.Short(xp.ToNext)}  ({Mathf.FloorToInt(xp.Ratio * 100)}%)"; lvText.text = xp.level.ToString();
        }
    }
}
