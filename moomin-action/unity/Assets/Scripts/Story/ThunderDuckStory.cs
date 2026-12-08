namespace MoominAction
{
    /// <summary>천상국 영주 콰르릉 대공(천둥번개 오리) — 말끝마다 "꽥", 화나면 "콰르릉!". 초상화 duck_normal.
    /// 설정(사용자 지정): 천상국은 하프프(하프물범 왕국)와 적대국 — "구름 도둑 전쟁": 하프프가 천상국 구름을 퍼 가 솜이불·여왕 망토 안감을 만든다고 믿음. 하프프 사람은 들이지 않지만, 풍선고래 열기구를 타고 정찰대를 뚫고 온 민미는 "배짱 있는 손님"으로 인정.</summary>
    public static class ThunderDuckStory
    {
        static int met;
        public static Dialogue Greet(ThunderDuckLord lord)
        {
            var d = new Dialogue { title = "천상국 · 영주의 거처", speaker = "콰르릉 대공", portrait = "duck", playAnim = lord.Play };
            if (met++ == 0)
            {
                d.Say("troubled", "Thunder", "콰르릉!! 멈춰라꽥! 그 털… 그 냄새… 너, 하프프에서 왔구나꽥!");
                d.Say("troubled", "No", "이 몸은 천상국의 영주, 천둥번개 오리 콰르릉 대공이시다꽥. 천상국과 하프프는 원수 사이다! 하프프 놈들은 천상국 구름을 몰래 퍼 가서 솜이불을 만든다꽥!");
                d.Say("normal", "Talk", "…그런데 우리 미니 오리 정찰대랑 날파리 고래 떼를 뚫고 풍선고래 열기구로 여기까지 올라왔다고?");
                d.Say("happy", "Laugh", "콰하하! 배짱 하나는 인정한다꽥. 오늘만큼은 손님으로 봐 주지. 단, 구름 한 조각이라도 가져가면 번개 맞을 줄 알아라꽥!");
            }
            else d.Say("normal", "Talk", "또 왔냐꽥, 하프프 털복숭이? …주머니에 구름 넣은 거 아니지? 콰르릉!");
            d.Say("normal", "Idle", "무엇이 궁금하냐꽥?").Label("menu").Choose(
                new DialogueChoice { text = "천상국은 어떤 곳이에요?", next = "lore", primary = true },
                new DialogueChoice { text = "아래 세상 이야기", next = "below" },
                new DialogueChoice { text = "번개 보여 주세요!", next = "show" },
                new DialogueChoice { text = "물러날게요", next = "bye" });
            d.Say("normal", "Talk", "천상국은 구름 위에 뜬 섬나라다꽥. 바람이 섬을 떠받치고, 내 번개가 성의 불을 밝히지.").Label("lore");
            d.Say("happy", "Laugh", "메인홀의 대계단, 하늘빛 유리 천장 복도, 분수 광장… 전부 이 몸의 자랑이다꽥. 금박은 번개 맞은 구름을 녹여 만든 거다. 콰하하!");
            d.Say("normal", "Yes", "성문의 오리 기사 석상 둘은 천상국의 수호자들이다꽥. 낮잠을 자고 있지만… 깨우면 무섭다꽥.");
            d.Say("troubled", "Talk", EmperorDuck.TrialWon ? "그리고 메인홀의 형님 — 황제오리 콰과광 폐하가 너를 '벗'이라 부르시더라꽥. 형님 번개를 견디다니… 너 대체 뭐냐꽥?"
                                                          : "그리고 메인홀 큰 계단 아래엔 내 형님, 천상국의 황제오리 콰과광 폐하가 계신다꽥. 형님 번개는 나보다 세다… 조금. 아주 조금이다꽥!").Then("menu");
            d.Say("troubled", "No", "아래 세상의 하프프… 생각만 해도 깃털이 곤두선다꽥! 그 여왕 망토 안감, 그거 우리 천상국 구름이다꽥!").Label("below");
            d.Say("normal", "Talk", "그 옛날 '구름 도둑 전쟁' 때 하프프 근위대가 사다리를 타고 올라와 구름을 퍼 갔지. 그 뒤로 천상국은 하프프 하늘 길을 막았다꽥. 미니 오리 정찰대가 밤낮으로 지킨다.");
            d.Say("normal", "Idle", "하프물범들은 고래들하고도 '끼룩 전쟁'을 했다더군. 적의 적은… 흠, 고래바다왕국 고순신이라는 장수는 제법 마음에 든다꽥.");
            d.Say("happy", "Laugh", "풍선고래? 그 녀석은 하프프 사람이 아니라 고래족이라 봐주는 거다꽥. 콰르릉!").Then("menu");
            d.Say("happy", "Thunder", "좋다꽥! 잘 봐라 — 콰과광!!!").Label("show");
            d.Say("happy", "Laugh", "콰하하하! 눈이 부시지? 이게 천상국 영주의 번개다꽥!").Then("menu");
            d.Say("normal", "Yes", "그래, 구름 조심해서 다녀라꽥. 섬 가장자리에서 떨어지면… 풍선고래가 주우러 가야 한다꽥.").Label("bye").End();
            return d;
        }
    }
}
