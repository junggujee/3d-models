using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using static MoominAction.UI.UIFactory;

namespace MoominAction.UI
{
    /// <summary>
    /// 퀘스트 판 v2(2026-12 그래픽 개선 — 귀족풍 금박 판, 펫 카드 아래 · 펫이 없으면 그 자리로 올라감):
    ///   머리 "임무" + 금 장식줄 → 전투 목표 줄(웨이브 · 남은 적 · 점수) → 퀘스트 줄: ◆ 제목(강조) / 진행 글 / "a/b" 가 있으면 얇은 진행 막대.
    ///   진행 중 = 금 마름모 · 완료 가능 = 초록 ✔ + "보고하러 가자". 평소엔 3개만 간단히, L 키로 전부(최대 6개) 자세히.
    /// 가방이 바뀌거나 퀘스트가 바뀌면 다시 씀(토벌 방향·거리 글자는 0.5초마다). 확인은 클라우드 Unity 캡처(tools/cloud_unity).
    /// </summary>
    public class QuestTracker
    {
        class Row { public RectTransform root, barFill, bar; public Text title, prog; public Image mark; }
        RectTransform root; readonly List<Row> rows = new(); Inventory inv; bool dirty = true, detail; Text header, more, objective, score; Image divider;
        const int Max = 6, Compact = 3; const float W = 520, RowH = 62, Top = 62, ObjH = 50; float nextTick, height;
        static readonly Regex Frac = new Regex(@"(\d+)\s*/\s*(\d+)");

        public void Build(Transform core, Inventory inventory)
        {
            inv = inventory; var tl = new Vector2(0, 1);
            root = HudArt.MakePanel(core, "QuestTracker", 0.05f); Set(root, tl, tl, tl, new Vector2(18, -312), new Vector2(W, 200));
            header = StyleHeading(Txt(root, "임무", 24, UITheme.GoldBright, TextAnchor.MiddleLeft)); Set(header.rectTransform, tl, tl, new Vector2(0, .5f), new Vector2(58, -30), new Vector2(200, 30)); Sh(header);
            var key = Txt(root, "L  자세히", 15, UITheme.Muted, TextAnchor.MiddleRight); Set(key.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, .5f), new Vector2(-58, -30), new Vector2(160, 22)); Sh(key);
            var dsp = HudArt.Divider; if (dsp != null) { divider = Img(root, "Divider", dsp, new Color(1, 1, 1, .9f), false); Set(divider.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(0, -52), new Vector2(W - 120, 18)); }
            // 전투 목표(웨이브)
            objective = Txt(root, "", 20, UITheme.Cream, TextAnchor.MiddleLeft, FontStyle.Bold); Set(objective.rectTransform, tl, new Vector2(1, 1), new Vector2(0, .5f), new Vector2(40, -Top - 14), new Vector2(-80, 24)); Sh(objective);
            score = Txt(root, "", 16, UITheme.Muted, TextAnchor.MiddleLeft); Set(score.rectTransform, tl, new Vector2(1, 1), new Vector2(0, .5f), new Vector2(40, -Top - 36), new Vector2(-80, 20)); Sh(score);
            for (int i = 0; i < Max; i++)
            {
                var r = new Row(); r.root = NewRect("Quest" + i, root); Set(r.root, tl, new Vector2(1, 1), tl, new Vector2(0, -Top - ObjH - i * RowH), new Vector2(0, RowH));
                r.mark = Img(r.root, "Mark", UITheme.Slot, Color.white, true); Set(r.mark.rectTransform, tl, tl, new Vector2(.5f, .5f), new Vector2(40, -16), new Vector2(14, 14)); r.mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                r.title = StyleHeading(Txt(r.root, "", 21, UITheme.GoldBright, TextAnchor.MiddleLeft)); Set(r.title.rectTransform, tl, new Vector2(1, 1), tl, new Vector2(58, -2), new Vector2(-88, 28)); Sh(r.title);
                r.prog = Txt(r.root, "", 17, UITheme.Cream, TextAnchor.MiddleLeft); Set(r.prog.rectTransform, tl, new Vector2(1, 1), tl, new Vector2(58, -30), new Vector2(-88, 22)); Sh(r.prog);
                var bar = Img(r.root, "Bar", HudArt.Back, Color.white, true); r.bar = bar.rectTransform; Set(r.bar, tl, new Vector2(1, 1), tl, new Vector2(58, -54), new Vector2(-88, 5));
                r.barFill = Box(bar.transform, "Fill", new Color(.95f, .78f, .38f)).rectTransform; r.barFill.anchorMin = Vector2.zero; r.barFill.anchorMax = new Vector2(0, 1); r.barFill.offsetMin = r.barFill.offsetMax = Vector2.zero;
                rows.Add(r);
            }
            more = Txt(root, "", 16, UITheme.Muted, TextAnchor.MiddleLeft); Set(more.rectTransform, tl, new Vector2(1, 1), tl, Vector2.zero, new Vector2(-60, 20)); Sh(more);
            Quests.Updated += MarkDirty; if (inv != null) inv.Changed += MarkDirty;
        }
        static void Sh(Text t) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .9f); o.effectDistance = new Vector2(1.5f, -1.5f); }
        void MarkDirty() => dirty = true;
        public void Dispose() { Quests.Updated -= MarkDirty; if (inv != null) inv.Changed -= MarkDirty; }

        /// <summary>전투 목표 줄(HUD 가 매 프레임 넣음 — 바뀔 때만 다시 그림).</summary>
        public void SetObjective(string obj, string sc) { if (objective.text != obj) objective.text = obj; if (score.text != sc) score.text = sc; }

        public void Update(bool petCardShown)
        {
            if (InputAdapter.QuestDetailPressed() && !UIState.Paused) { detail = !detail; dirty = true; }
            root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, new Vector2(18, petCardShown ? -428 : -322), 0.25f);
            root.sizeDelta = new Vector2(W, Mathf.Lerp(root.sizeDelta.y, height, 0.3f));
            if (Time.unscaledTime >= nextTick) { nextTick = Time.unscaledTime + 0.5f; if (Hunts.Log.Active().Count > 0) dirty = true; }
            if (!dirty) return; dirty = false;
            var list = Quests.Tracker(); int show = Mathf.Min(list.Count, detail ? Max : Compact);
            for (int i = 0; i < Max; i++)
            {
                var r = rows[i]; bool on = i < show; r.root.gameObject.SetActive(on); if (!on) continue;
                var (title, progress, ready) = list[i];
                r.title.text = title; r.prog.text = ready ? "✔ " + progress : progress;
                r.prog.color = ready ? new Color(.62f, .95f, .5f) : UITheme.Cream; r.mark.color = ready ? new Color(.55f, .95f, .45f) : UITheme.GoldBright;
                var m = Frac.Match(progress ?? ""); bool hasBar = m.Success && int.TryParse(m.Groups[2].Value, out int b) && b > 0;
                r.bar.gameObject.SetActive(hasBar);
                if (hasBar) { float f = Mathf.Clamp01(int.Parse(m.Groups[1].Value) / (float)int.Parse(m.Groups[2].Value)); r.barFill.anchorMax = new Vector2(f, 1); r.barFill.GetComponent<Image>().color = ready ? new Color(.55f, .9f, .4f) : new Color(.95f, .78f, .38f); }
            }
            int hidden = list.Count - show; more.gameObject.SetActive(hidden > 0 || (detail && list.Count > Compact));
            more.text = hidden > 0 ? $"+ {hidden}개 더  (L 로 펼치기)" : "L 로 접기";
            float y = Top + ObjH + show * RowH; more.rectTransform.anchoredPosition = new Vector2(58, -y - 4);
            height = y + (more.gameObject.activeSelf ? 30 : 8) + 30;
            if (list.Count == 0) { height = Top + ObjH + 30; }
        }
    }
}
