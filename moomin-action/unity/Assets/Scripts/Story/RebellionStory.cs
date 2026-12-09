namespace MoominAction
{
    /// <summary>
    /// 「서릿발의 반란」 대사 — 여왕의 승전 대화(열쇠를 바침 → 고래 석방) · 간수의 패배 대화(다시 싸우기 / 물러나기).
    /// 선봉 대화(전투 개시) · 장군의 패배 → 여왕의 승전 대화 · 간수의 패배 대화 · 선착장 배웅 대화(WhaleSeaRelease 끝).
    /// 여럿이 번갈아 말하는 줄은 DialogueExt.By(말하는 이, 초상화).
    /// </summary>
    public static class RebellionStory
    {
        public static Dialogue Victory(Npc queen, RebellionBattle b)
        {
            var d = new Dialogue { title = "구래성 알현실", speaker = "하프물범 여왕", portrait = "queen", npc = queen };
            var fk = Quests.Get(Quests.FrostKey);
            d.Say("angry", "", "…여왕님. 이 서릿발, 끝내 고래를 믿을 수 없었습니다. 끼룩 전쟁 때 얼어붙은 바다를 아직도 꿈에 봅니다.").By("서릿발 장군", "frost");
            d.Say("sad", "", "벌은 달게 받겠습니다. 다만… 저 꼬마와 고래들이 함께 싸우는 걸 보니, 얼음이 조금 녹는 것 같기도 하군요. 흥.").By("서릿발 장군", "frost");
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
        /// <summary>1막 선봉이 다 내려온 뒤(전투 개시 전) — 대화가 닫히면 RebellionBattle.Battle.</summary>
        public static Dialogue Vanguard()
        {
            var d = new Dialogue { title = "지하 광산 노역장 — 서릿발의 반란", speaker = "반란 하프 병사", portrait = "rebel" };
            d.Say("angry", "", "멈춰라! 고래를 풀어 주다니, 여왕님은 끼룩 전쟁을 벌써 잊으셨나!");
            d.Say("angry", "", "서릿발 장군님의 명령이다 — 고래는 한 마리도 이 노역장을 못 나간다!");
            d.Say("angry", "", "흠흠! 여왕님의 명령이 먼저다! 쇠창살은 내가 올렸다. 고래들아, 한데 뭉쳐라!").By("간수 하프", "jailer");
            d.Say("happy", "", "끼룩! 끼룩끼룩! 우린 이제 안 숨어! 민미, 같이 싸워 줘!").By("돌고래 1번", "dolphin");
            d.Say("angry", "", "덤벼라, 털복숭이! 창 맛을 보여 주마!").End();
            d.onEnd = RebellionBattle.Battle;
            return d;
        }
        /// <summary>바다로 돌려보낸 뒤 선착장(WhaleSeaRelease 끝) — 돌고래 1번 · 간수 · 철썩이.</summary>
        public static Dialogue Farewell()
        {
            var d = new Dialogue { title = "남쪽 선착장", speaker = "돌고래 1번", portrait = "dolphin" };
            d.Say("happy", "", "끼룩! 짠물이다, 진짜 바다다! 민미, 고마워! 우리 다 같이 돌아왔어!");
            d.Say("normal", "", "고래바다왕국에 가면 다들한테 말할게. 하프 꼬마… 아니, 하프프의 민미가 우릴 구해 줬다고!");
            d.Say("normal", "", "흠흠. 배웅은 여기까지다. 곡괭이는 결국 아무도 안 돌려줬군… 뭐, 바다에서 쓸 데가 있겠지.").By("간수 하프", "jailer");
            d.Say("happy", "", "세상에, 고래가 저렇게 많이 튀어 들어가는 건 평생 처음 봐! 오늘 잡은 물고기는 다 놓아줘야겠다. 헤헤.").By("철썩이", "fisher");
            d.Say("normal", "", "끼룩, 그리고 구름 위 황제님께 꼭 전해 줘. 고래들은 약속을 지켰다고! 언젠가 바다에서 또 만나!").End();
            return d;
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
