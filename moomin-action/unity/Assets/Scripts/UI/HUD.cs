using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static MoominAction.UI.UIFactory;

namespace MoominAction.UI
{
    /// <summary>
    /// 전투 화면 HUD: 좌상단 체력(잔상)·스태미나 게이지, 목표 문구, 우하단 다이아몬드 퀵슬롯(1~4), 좌하단 금화·조작 안내,
    /// 우상단 획득·저장 알림, 중앙 배너(웨이브/처치/퀘스트 — 빛의 계승자 + 장식선), 퀘스트 추적(QuestTracker), 피격 붉은 번쩍임, 쓰러짐 → 결과 화면(GameOverScreen).
    /// </summary>
    public class HUD
    {
        UIRoot ui; GameObject hudRoot, coreRoot; CombatHUD combat; CharacterStats hp; Stamina st; Inventory inv;
        VitalBars vitals; Text goldText, weaponText, hint; float hintT = 45f;
        Image[] qIcon = new Image[4]; Text[] qCount = new Text[4]; CooldownView[] qCd = new CooldownView[4]; Image flash;
        Text banner, bannerSub; Image bannerLine; float bannerT, bannerDur; Color bannerCol; GameOverScreen gameOver; PetHUD pet; QuestTracker quests; LevelUpPopup levelUp; BreathMeter breath;
        class Toast { public RectTransform rt; public Text text; public Image icon; public CanvasGroup cg; public float t; }
        readonly List<Toast> toasts = new(); readonly List<Toast> pool = new(); Transform toastParent;

        public void Build(UIRoot ui, Transform canvas)
        {
            this.ui = ui; hp = ui.player; st = ui.player.GetComponent<Stamina>(); inv = ui.player.GetComponent<Inventory>();
            hudRoot = NewRect("HUD", canvas).gameObject; Stretch((RectTransform)hudRoot.transform);
            var core = NewRect("Core", hudRoot.transform); Stretch(core); coreRoot = core.gameObject;
            var tl = new Vector2(0, 1);
            vitals = new VitalBars(); vitals.Build(core.transform, hp, ui.player.GetComponent<Experience>());   // 왼쪽 위 정보 판(체력 · 스태미나 · 정신력 · 에너지 · 경험치)
            // 퀵슬롯(우하단): 금박 칸 · 단축키 방패 · 수량 · 재사용 대기(CooldownView — 스킬 칸과 같은 표시)
            var br = new Vector2(1, 0);
            for (int i = 0; i < 4; i++)
            {
                var slot = Img(core.transform, "Quick" + i, HudArt.ItemSlot, Color.white, false); Set(slot.rectTransform, br, br, new Vector2(.5f, .5f), new Vector2(-374 + i * 108, 74), new Vector2(98, 98));
                var win = NewRect("Window", slot.transform); Stretch(win, 13);
                qIcon[i] = Img(win, "Icon", null, Color.white, false); Stretch(qIcon[i].rectTransform, 4); qIcon[i].preserveAspect = true;
                qCd[i] = new CooldownView(win, 26);
                var kb = Img(slot.transform, "Key", HudArt.KeyBadge, Color.white, false); Set(kb.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(.5f, .5f), new Vector2(12, -12), new Vector2(30, 30));
                var key = Txt(kb.transform, (i + 1).ToString(), 18, UITheme.GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold); Set(key.rectTransform, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), new Vector2(0, 2), Vector2.zero);
                qCount[i] = Txt(slot.transform, "", 20, UITheme.Cream, TextAnchor.LowerRight, FontStyle.Bold); Set(qCount[i].rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 10), new Vector2(50, 26));
                var oc = qCount[i].gameObject.AddComponent<Outline>(); oc.effectColor = new Color(0, 0, 0, .95f); oc.effectDistance = new Vector2(1.5f, -1.5f);
            }
            weaponText = StyleHeading(Txt(core.transform, "", 20, UITheme.GoldBright, TextAnchor.MiddleRight)); Set(weaponText.rectTransform, br, br, br, new Vector2(-34, 160), new Vector2(560, 28)); Outlined(weaponText);
            goldText = Txt(core.transform, "", 20, UITheme.GoldBright, TextAnchor.MiddleRight, FontStyle.Bold); Set(goldText.rectTransform, br, br, br, new Vector2(-34, 186), new Vector2(400, 26)); Outlined(goldText);
            // 조작 안내(좌하단): 처음 45초만 보이고 사라짐(Esc → 조작법에서 언제든)
            var bl = new Vector2(0, 0);
            hint = Txt(core.transform, "Space 회피   좌클릭 공격   우클릭 방어   Q·E·R 스킬   Tab 조준\nI·C 캐릭터   K 도감   F 상호작용   G 펫   M 지도   L 퀘스트   1~4 아이템   Esc 휴식", 17, UITheme.Cream, TextAnchor.LowerLeft); Set(hint.rectTransform, bl, bl, bl, new Vector2(24, 14), new Vector2(560, 50)); Outlined(hint);
            // 획득 알림(우상단)
            var tp = NewRect("Toasts", hudRoot.transform); Stretch(tp); toastParent = tp;
            // 중앙 배너·피격 번쩍임·쓰러짐
            flash = Box(hudRoot.transform, "Flash", new Color(.6f, 0, 0, 0)); Stretch(flash.rectTransform);
            banner = StyleDisplay(Txt(hudRoot.transform, "", 72, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Normal, "Banner"), true); At(banner.rectTransform, new Vector2(.5f, .62f), Vector2.zero, new Vector2(1600, 120));
            bannerSub = StyleHeading(Txt(hudRoot.transform, "", 30, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Normal, "BannerSub")); At(bannerSub.rectTransform, new Vector2(.5f, .62f), new Vector2(0, 74), new Vector2(1000, 44));
            bannerLine = Divider(hudRoot.transform, "BannerLine", 640); At(bannerLine.rectTransform, new Vector2(.5f, .62f), new Vector2(0, -62), bannerLine.rectTransform.sizeDelta);   // 스타 세일러풍 장식선

            hp.Damaged += (a, p, k) => flash.color = new Color(.6f, 0, 0, .38f);
            if (inv != null) { inv.Picked += OnPicked; inv.Message += m => Toast_Text(m); }
            var gm = GameManager.Instance; if (gm != null) { gm.WaveStarted += w => Banner("웨이브 " + w, UITheme.Gold, 2.4f); gm.WaveCleared += w => Banner("적을 쓰러뜨렸다", new Color(1f, .86f, .5f), 2.6f); }
            var xp = ui.player.GetComponent<Experience>(); levelUp = new LevelUpPopup(); levelUp.Build(hudRoot.transform, xp);   // 레벨업: LEVEL UP + 오른 능력치(월드 연출은 Effects/LevelUpFx)
            combat = new CombatHUD { Vitals = vitals }; combat.Build(ui, hudRoot.transform, core);
            gameOver = new GameOverScreen(); gameOver.Build(hudRoot.transform, hp);   // 쓰러짐 띠 → 결과 화면(맨 위에 그려지게 마지막에)
            hp.Died += gameOver.Show;
            SaveSystem.Saved += OnSaved;
            pet = new PetHUD(); pet.Build(core.transform, hudRoot.transform); PetSeal.Notice += OnPetNotice; MoominAction.Toast.Shown += Toast_Text; breath = new BreathMeter(); breath.Build(core.transform, ui.player);
            quests = new QuestTracker(); quests.Build(core.transform, inv); Quests.Announce += OnQuestAnnounce; Hunts.Progressed += OnHuntProgress;
            var pex = ui.player.GetComponent<SkillExecutor>(); if (pex != null) pex.SkillStarted += sk => { if (sk != null && sk.requiresDuelHeat) Banner(sk.skillName, new Color(1f, .55f, .5f), 2.2f, "결투 고조 해방"); };   // 궁극 컷인
        }

        static void Outlined(Text t) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .9f); o.effectDistance = new Vector2(1.5f, -1.5f); }
        void OnPicked(ItemDef d, int n) { if (d == null) Toast_Item(null, "금화  +" + n); else Toast_Item(d, d.name + (n > 1 ? "  ×" + n : "")); }
        void Toast_Text(string m) => Toast_Item(null, m);
        void Banner(string t, Color c, float dur, string sub = "") { banner.text = t; bannerSub.text = sub; bannerCol = c; bannerT = bannerDur = dur; }
        /// <summary>퀘스트 수락·완료: 위 작은 글 "퀘스트 수락" + 큰 제목(크림→베이지) + 장식선.</summary>
        void OnQuestAnnounce(string kind, string title) => Banner(title, Color.white, 3.2f, kind);

        void Toast_Item(ItemDef d, string msg)
        {
            Toast t = pool.Count > 0 ? pool[pool.Count - 1] : null; if (t != null) pool.RemoveAt(pool.Count - 1);
            if (t == null)
            {
                t = new Toast(); var panel = Img(toastParent, "Toast", UITheme.Slot, Color.white, true); t.rt = panel.rectTransform; Set(t.rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(460, 64)); t.cg = panel.gameObject.AddComponent<CanvasGroup>();
                t.icon = Img(panel.transform, "Icon", null, Color.white, false); Set(t.icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, 0), new Vector2(48, 48));
                t.text = Txt(panel.transform, "", 25, UITheme.Cream, TextAnchor.MiddleLeft); Set(t.text.rectTransform, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), new Vector2(34, 0), new Vector2(-84, 0));
            }
            t.t = 3.2f; t.text.text = msg; t.icon.enabled = d != null; t.icon.sprite = d != null ? ItemIcons.Get(d) : null; t.rt.gameObject.SetActive(true); toasts.Insert(0, t); if (toasts.Count > 5) { var old = toasts[toasts.Count - 1]; toasts.RemoveAt(toasts.Count - 1); old.rt.gameObject.SetActive(false); pool.Add(old); }
        }

        void OnSaved(int slot) => Toast_Text(slot == SaveFormat.AutoSlot ? "자동 저장했다" : SaveFormat.SlotName(slot) + "에 저장했다");
        void OnPetNotice(string m) => Toast_Text(m);
        void OnHuntProgress(HuntDef h, int n) { if (n < h.need) Toast_Text($"{h.monsterName} 토벌  {n}/{h.need}"); }   // 다 잡으면 큰 알림(Hunts)
        public void Dispose() { combat?.Dispose(); quests?.Dispose(); SaveSystem.Saved -= OnSaved; PetSeal.Notice -= OnPetNotice; MoominAction.Toast.Shown -= Toast_Text; Quests.Announce -= OnQuestAnnounce; Hunts.Progressed -= OnHuntProgress; }

        public void Update()
        {
            float dt = Time.unscaledDeltaTime;
            coreRoot.SetActive(GameSettings.ShowHud); combat?.Update(dt);
            vitals.Update(dt);
            vitals.SetStamina(st.Current, st.max);
            var gm = GameManager.Instance; if (gm != null) quests.SetObjective(gm.Wave == 0 ? "⚔  그림자들이 몰려온다" : "⚔  웨이브 " + gm.Wave + "  ·  남은 그림자 " + gm.EnemiesAlive + "마리", "처치 점수  " + gm.Score);
            if (hintT > 0f) { hintT -= dt; hint.color = new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, Mathf.Clamp01(hintT / 3f) * .85f); hint.gameObject.SetActive(hintT > 0f); }
            if (inv != null)
            {
                goldText.text = "금화  " + inv.gold.ToString("N0"); var w = ItemDatabase.Get(inv.equippedWeapon); weaponText.text = w != null ? w.name : "";
                for (int i = 0; i < 4; i++) { var d = ItemDatabase.Get(inv.quick[i]); int c = d != null ? inv.Count(d.id) : 0; qIcon[i].enabled = d != null; qIcon[i].sprite = d != null ? ItemIcons.Get(d) : null; qIcon[i].color = c > 0 ? Color.white : new Color(.5f, .5f, .5f, .45f); qCount[i].text = d != null ? c.ToString() : "";
                    float left = d != null ? inv.Cooldowns.Left(d.id, Time.time) : 0f, rk = d != null ? inv.Cooldowns.Ratio(d.id, Time.time) : 0f; qCd[i].Set(left, rk > 0f ? left / rk : 0f, d != null && c <= 0, dt); }   // 재사용 대기: 어둡게 → 시계 방향으로 밝게
            }
            // 알림 위치·페이드
            for (int i = toasts.Count - 1; i >= 0; i--) { var t = toasts[i]; t.t -= dt; if (t.t <= 0) { t.rt.gameObject.SetActive(false); toasts.RemoveAt(i); pool.Add(t); continue; } t.cg.alpha = Mathf.Clamp01(t.t / 0.6f); }
            for (int i = 0; i < toasts.Count; i++) toasts[i].rt.anchoredPosition = Vector2.Lerp(toasts[i].rt.anchoredPosition, new Vector2(-40, -40 - i * 72), 12f * dt);
            // 배너
            if (bannerT > 0) { bannerT -= dt; float k = bannerT / bannerDur, a = Mathf.Clamp01(Mathf.Min(k * 3f, (1f - k) * 5f)); banner.color = new Color(bannerCol.r, bannerCol.g, bannerCol.b, a); bannerSub.color = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, a); bannerLine.color = new Color(1, 1, 1, a); }
            else { banner.color = new Color(0, 0, 0, 0); bannerSub.color = banner.color; bannerLine.color = banner.color; }
            flash.color = new Color(.6f, 0, 0, Mathf.MoveTowards(flash.color.a, 0, 0.9f * dt));
            gameOver.Update(dt); pet.Update(dt); quests.Update(PetSeal.Current != null); levelUp.Update(dt); breath?.Update(dt);
        }
    }
}
