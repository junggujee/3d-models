namespace MoominAction
{
    /// <summary>
    /// 지하 노역장 간수 하프(초상화 jailer_*). 무뚝뚝하지만 속은 여린 말투 — "~다" · "흠흠".
    /// 갇힌 동안: 할당량 안내 → 다 채웠으면 "돌덩이를 낸다" → 곡괭이를 돌려받고 출구 쇠창살을 올려 줌.
    /// 풀려난 뒤: 다시 고래 말을 하면 또 온다고 잔소리.
    /// 석방 사슬: 고래 석방 명령서(WhaleRelease) → 감방이 열리자 서릿발의 반란(FrostKey · World/RebellionBattle 난전 2막) → 장군의 서릿발 열쇠를 여왕에게 → 고래 석방 · 「세 나라의 약속」.
    /// </summary>
    public static class JailerStory
    {
        public static Dialogue Build(Npc npc)
        {
            var d = new Dialogue { title = "지하 광산 노역장", speaker = "간수 하프", portrait = "jailer", npc = npc };
            var ci = CastleInterior.Instance; var gm = GameManager.Instance; Inventory inv = null; if (gm != null && gm.player != null) gm.player.TryGetComponent(out inv);
            int have = inv != null ? inv.Count(MineMath.Rubble) : 0;
            if (ci == null || !ci.Imprisoned)
            {
                var wr = Quests.Get(Quests.WhaleRelease); var fk = Quests.Get(Quests.FrostKey);
                if (Quests.CanTurnIn(wr))
                {   // 「바다로 돌아가는 길」 — 여왕의 석방 명령서 → 감방이 열리자 서릿발 장군의 반란(World/RebellionBattle)
                    d.Say("surprised", "Surprised", "이건… 여왕님의 옥새?! \"구래성 지하에 붙잡힌 고래족을 모두 바다로 돌려보내라\"…");
                    d.Say("happy", "Laugh", "흠흠… 흠흠흠! 이 날이 올 줄 알았다. 사실 나도 저 녀석들 곡괭이 소리가 너무 슬펐다.")
                     .Choose(new DialogueChoice { text = "감방을 열어 주세요!", next = "open", primary = true,
                                                  act = () => { if (!Quests.TurnIn(wr)) return false; Quests.Accept(fk); return true; } });
                    d.Say("happy", "QuestComplete", "철컹! 철컹! 철컹! 감방 문이 열린다 — 들리냐, 저 끼룩 소리가!").Label("open");
                    d.Say("surprised", "Surprised", "…잠깐. 계단 위에서 저 발소리는? 붉은 띠를 맨 하프들… 서릿발 장군의 부하들이다!");
                    d.Say("troubled", "No", "장군이 석방에 반대해 반란을 일으켰다! 고래들과 함께 반란군을 막아라. 고래가 셋만 남으면 다시 붙잡히고 끝장이다!")
                     .OnShow(() => RebellionBattle.PendingStart = true);
                    d.Say("normal", "Talk", "나도 곡괭이 자루로 거들겠다. 흠흠… 간수 인생 처음으로 죄수 편이다.").End();
                    return d;
                }
                if (Quests.Log.IsActive(Quests.FrostKey))
                {
                    if (RebellionBattle.Running)
                    {
                        d.Say("troubled", "No", "말할 틈 없다! 고래들을 지켜라! 흠흠!").End();
                        return d;
                    }
                    if (Quests.CanTurnIn(fk))
                    {
                        d.Say("surprised", "Surprised", "서릿발 열쇠! 장군을 정말로 꺾었단 말이냐…!");
                        d.Say("normal", "Talk", "그 열쇠는 여왕님께 바쳐라. 고래들을 내보내는 건 여왕님의 명이어야 한다. 알현실로 가라.").End();
                        return d;
                    }
                    d.Say("troubled", "No", "흠흠… 반란군이 노역장을 차지하고 고래들을 다시 가둬 버렸다.");
                    d.Say("normal", "Talk", "다시 감방을 열고 반란군을 막겠느냐? 이번엔 고래들을 한데 모아 싸워라.")
                     .Choose(new DialogueChoice { text = "다시 막자! 민미", next = "again", primary = true, act = () => { RebellionBattle.PendingStart = true; return true; } },
                             new DialogueChoice { text = "조금 쉬었다 올게요", next = "rest" });
                    d.Say("happy", "QuestComplete", "철컹! 간다, 고래들아!").Label("again").End();
                    d.Say("normal", "Talk", "그래. 준비되면 말해라. 흠흠.").Label("rest").End();
                    return d;
                }
                if (Quests.Log.IsDone(Quests.WhalesFreed))
                {
                    d.Say("happy", "Laugh", "흠흠. 노역장이 이렇게 넓었던가. 돌덩이 대신 꽃이라도 심어 볼까 한다.");
                    d.Say("normal", "Wave", "선착장에서 고래들이 첨벙첨벙 뛰어드는 걸 보니… 이상하게 코끝이 찡하더군. 흠흠, 바닷바람 탓이다.");
                    d.Say("normal", "Talk", "…장군은 요즘 구석에서 얼음만 얼리고 있다. 가끔 말이라도 걸어 줘라.").End();
                    return d;
                }
                d.Say("normal", "Talk", "흠흠. 이제 넌 자유의 몸이다. 출구 쇠창살은 올려 뒀다.");
                d.Say("troubled", "No", "…여왕님 앞에서 또 끼룩거리면 다시 여기로 온다. 알았지?").End();
                return d;
            }
            if (inv != null && inv.Count(MineMath.Pickaxe) <= 0)
            {
                d.Say("normal", "Talk", "신입이군. 여왕님 앞에서 고래 말을 했다고? 흠흠… 대담한 녀석이다.");
                d.Say("normal", "QuestAccept", $"규칙은 간단하다. 이 곡괭이로 노역장 바위를 캐서 돌덩이 {MineMath.Quota}개를 가져와라. 그럼 내보내 주지.")
                 .OnShow(() => { if (inv != null && inv.Count(MineMath.Pickaxe) <= 0) inv.Add(MineMath.Pickaxe, 1, silent: true); Quests.AnnounceNow("노역 시작", $"돌덩이 {MineMath.Quota}개 모으기"); });
                d.Say("happy", "Yes", "운이 좋으면 바위 속에서 광석도 나온다. 구리 · 철 · 은 · 금… 하프 사파이어 원석은 나도 딱 한 번 봤다. 광석은 네가 가져도 된다.");
                d.Say("normal", "Talk", "바위 앞에서 F 로 곡괭이질. 세 번이면 부서진다. 부서진 바위는 시간이 지나면 다시 솟는다.").End();
                return d;
            }
            if (!MineMath.QuotaMet(have))
            {
                d.Say("troubled", "No", $"아직 멀었다. {MineMath.Progress(have)}. 손을 놀려라.");
                d.Say("normal", "Talk", "…힘들면 잠깐 쉬어도 된다. 흠흠. 아무한테도 말하지 마라.").End();
                return d;
            }
            d.Say("surprised", "Surprised", $"벌써 다 캤나? {MineMath.Progress(have)}… 제법이군.")
             .Choose(new DialogueChoice { text = "할당량 채웠어요 민미!", next = "free", primary = true, act = () => ci.Release() }, new DialogueChoice { text = "조금 더 캘게요 민미", next = "more" });
            d.Say("happy", "Laugh", "좋다. 곡괭이는 돌려받는다. 출구 쇠창살을 올려 주지. 광석은 챙겨 가라.").Label("free");
            d.Say("normal", "Yes", "출구 계단으로 올라가면 알현실이다. 이번엔 사람 말로 인사해라. 흠흠.").End();
            d.Say("happy", "Yes", "광석이 탐나는 거군. 마음대로 캐라. 다 캐면 다시 말해라.").Label("more").End();
            return d;
        }
    }
}
