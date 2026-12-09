namespace MoominAction
{
    /// <summary>
    /// 서릿발 장군(구래성 광산 감독관 · 고래 석방 반대파 하프물범)의 대사. 초상화 frost_*. 말투: 딱딱한 군인 "~다!" + 삐지면 "흥".
    /// 끼룩 전쟁 때 고래 꼬리에 부하들이 날아간 일을 아직도 마음에 품고 있음 — 꺾인 뒤엔 투덜대지만 조금씩 마음을 엶.
    /// </summary>
    public static class FrostGeneralStory
    {
        public static Dialogue Intro(FrostGeneral g)
        {
            var d = new Dialogue { title = "지하 광산 노역장", speaker = "서릿발 장군", portrait = "frost", playAnim = g.Play };
            d.Say("troubled", "Windup", "멈춰라! 거기 털복숭이, 그 손에 든 종잇조각은 뭐냐.");
            d.Say("surprised", "Surprised", "고래 석방 명령서…? 여왕님의 옥새가… 흥, 진짜로군.");
            d.Say("sad", "Sad", "끼룩 전쟁 때 내 부하들이 고래 꼬리에 맞아 바다 저편까지 날아갔다. 그날의 물보라를 나는 아직도 잊지 못한다.");
            d.Say("troubled", "No", "여왕님은 마음이 너무 여리시다. 고래들을 풀어 주면 그 녀석들이 다시 몰려올 거다!");
            d.Say("normal", "Guard", "나는 구래성 광산 감독관 서릿발. 감방을 여는 서릿발 열쇠는 내 목에 걸려 있다.");
            d.Say("troubled", "Windup", "열쇠가 갖고 싶으면 나를 꺾어 봐라. 고래는 한 마리도 못 내보낸다!")
             .Choose(new DialogueChoice { text = "덤벼라 민미!", next = "go", primary = true, act = () => { g.RequestFight(); return true; } }, new DialogueChoice { text = "끼룩 전쟁은 이제 끝났어요", next = "war" });
            d.Say("troubled", "Shout", "끝나? 끝난 건 여왕님 마음뿐이다! 덤벼라!").Label("war").OnShow(g.RequestFight).End();
            d.Say("normal", "Guard", "좋은 눈빛이다. 얼음 갑옷 세 겹을 다 깨 봐라!").Label("go").End();
            return d;
        }
        public static Dialogue Rechallenge(FrostGeneral g)
        {
            var d = new Dialogue { title = "지하 광산 노역장", speaker = "서릿발 장군", portrait = "frost", playAnim = g.Play };
            d.Say("troubled", "Windup", "또 왔나. 열쇠는 아직 내 목에 있다.")
             .Choose(new DialogueChoice { text = "다시 붙어요!", next = "go", primary = true, act = () => { g.RequestFight(); return true; } }, new DialogueChoice { text = "조금 쉬었다 올게요", next = "rest" });
            d.Say("normal", "Guard", "얼음 갑옷은 다시 세 겹이다. 각오해라!").Label("go").End();
            d.Say("normal", "Talk", "흥. 감기 걸리지 않게 털이나 잘 말려라.").Label("rest").End();
            return d;
        }
        public static Dialogue Defeat()
        {
            var d = new Dialogue { title = "지하 광산 노역장", speaker = "서릿발 장군", portrait = "frost" };
            d.Say("sad", "", "…크윽. 얼음 갑옷이… 한 겹도 안 남았다.");
            if (Quests.Log.IsActive(Quests.FrostKey))
                d.Say("troubled", "", "가져가라, 서릿발 열쇠. …여왕님 명령이니까. 내가 져서 주는 게 아니라 명령이라서 주는 거다! 흥.");
            d.Say("sad", "", "…털복숭이. 네 칼끝은 이상하게 따뜻하구나.").End();
            return d;
        }
        /// <summary>꺾인 뒤 노역장 구석에서 삐져 있는 장군(F 대화).</summary>
        public static Dialogue Sulk(FrostGeneral g)
        {
            var d = new Dialogue { title = "지하 광산 노역장", speaker = "서릿발 장군", portrait = "frost", playAnim = g.Play };
            bool freed = Quests.Log.IsDone(Quests.WhalesFreed);
            if (!freed && Quests.Log.IsActive(Quests.FrostKey))
                d.Say("troubled", "No", "흥. 열쇠는 이미 줬다. 간수한테나 가 봐라. …난 여기서 얼음이나 다시 얼리고 있겠다.");
            else if (freed)
            {
                d.Say("sad", "Sad", "…고래들이 바다로 돌아갔다지. 노역장이 너무 조용해서 귀가 시리다.");
                d.Say("normal", "Talk", "그 녀석들 곡괭이 소리가… 가끔은 그립다. 흥, 아무한테도 말하지 마라.");
            }
            else d.Say("troubled", "No", "흥. 할 말 없다.");
            d.Say("normal", "Guard", "그래도 내 얼음 창이 녹슨 건 아니다. 한 판 더 하겠나?")
             .Choose(new DialogueChoice { text = "재대결!", next = "go", primary = true, act = () => { g.RequestFight(); return true; } }, new DialogueChoice { text = "오늘은 됐어요", next = "bye" });
            d.Say("happy", "Laugh", "흥! 이번엔 안 진다!").Label("go").End();
            d.Say("normal", "Talk", "…그래. 다음엔 따뜻한 땅콩빵이라도 가져와라. 흥.").Label("bye").End();
            return d;
        }
    }
}
