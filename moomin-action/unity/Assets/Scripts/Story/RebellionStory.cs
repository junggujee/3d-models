namespace MoominAction
{
    /// <summary>
    /// 「서릿발의 반란」 대사 — 여왕의 승전 대화(열쇠를 바침 → 고래 석방) · 간수의 패배 대화(다시 싸우기 / 물러나기).
    /// 반란 하프 병사의 초상화 rebel_* 는 병사 외침(Toast)용으로 남겨 둠.
    /// </summary>
    public static class RebellionStory
    {
        public static Dialogue Victory(Npc queen, RebellionBattle b)
        {
            var d = new Dialogue { title = "구래성 알현실", speaker = "하프물범 여왕", portrait = "queen", npc = queen };
            var fk = Quests.Get(Quests.FrostKey);
            d.Say("surprised", "Surprised", "서릿발… 짐의 가장 오래된 대신이 창을 들고 이 알현실에 들어오다니.");
            d.Say("sad", "Sad", "끼룩 전쟁의 상처가 그만큼 깊었던 게지. 짐이 그 마음을 너무 오래 모른 척했구나.");
            d.Say("normal", "Talk", "민미. 그대와 고래들이, 그리고 간수와 근위병들이 이 성을 지켰다. 그 서릿발 열쇠를 짐에게 주겠느냐?"
                  + (fk != null ? $"\n<color=#8A5A1E>보상 — {fk.RewardLine}</color>" : ""))
             .Choose(new DialogueChoice { text = "서릿발 열쇠를 바친다", next = "done", primary = true, act = () => b != null ? b.Finish() : RebellionBattle.Conclude() });
            Ending(d);
            return d;
        }
        /// <summary>난전 없이(이전 저장에서 열쇠를 이미 가진 채) 여왕에게 바칠 때 — QueenStory 의 "frostkey" 이후 대사.</summary>
        public static void Ending(Dialogue d)
        {
            d.Say("happy", "Laugh", "하프프의 여왕 하프리나의 이름으로 명하노라 — 구래성에 붙잡힌 고래족은 모두 자유다! 정문을 열어라!").Label("done");
            d.Say("happy", "Yes", "고래들아, 바다로 돌아가거라. …그리고 언젠가는, 친구로서 다시 오너라.");
            d.Say("normal", "QuestAccept", "서릿발에게는 벌로 노역장 감독을 계속 맡기겠다. 이제 돌덩이 대신 꽃을 키우는 노역장이지만. 후후.");
            d.Say("normal", "Talk", "민미, 구름 위의 황제에게 이 소식을 전해 주겠느냐? 세 나라가 다시 한 바다의 친구가 될 수 있도록.").End();
        }
        public static Dialogue Retry(RebellionBattle b, int act)
        {
            var d = new Dialogue { title = act == 0 ? "지하 광산 노역장" : "구래성 알현실", speaker = "간수 하프", portrait = "jailer" };
            d.Say("sad", "Sad", act == 0 ? "흠흠… 고래들이 다시 감방으로 끌려갔다. 반란군이 너무 많았다." : "정문이 뚫렸다… 고래들이 다시 붙잡혀 간다!");
            d.Say("troubled", "No", "하지만 아직 끝난 게 아니다. 반란군이 방심한 틈에 다시 감방을 열 수 있다. 흠흠.")
             .Choose(new DialogueChoice { text = "다시 싸운다! 민미", next = "go", primary = true, act = () => { b.RequestRetry(); return true; } },
                     new DialogueChoice { text = "물러난다…", next = "quit", act = () => { b.RequestQuit(); return true; } });
            d.Say("normal", "Talk", "좋다! 고래들을 한데 모아라. 흩어지면 하나씩 붙잡힌다. 민미는 반란군을 먼저 쓰러뜨려라!").Label("go").End();
            d.Say("sad", "Sad", "…그래. 숨을 고르고 오너라. 나는 노역장에서 기다리겠다.").Label("quit").End();
            return d;
        }
    }
}
