namespace MoominAction
{
    /// <summary>천상국 영주 콰르릉 대공(천둥번개 오리) — 말끝마다 "꽥", 기분이 좋거나 화나면 "콰르릉!". 초상화 duck_normal.</summary>
    public static class ThunderDuckStory
    {
        static int met;
        public static Dialogue Greet(ThunderDuckLord lord)
        {
            var d = new Dialogue { title = "천상국 · 영주의 거처", speaker = "콰르릉 대공", portrait = "duck", playAnim = lord.Play };
            if (met++ == 0)
            {
                d.Say("normal", "Thunder", "콰르릉!! 놀랐냐꽥? 이 몸이 바로 천상국의 영주, 천둥번개 오리 콰르릉 대공이시다꽥!");
                d.Say("normal", "Talk", "풍선고래 녀석의 열기구를 타고 왔다고? 흥, 그 녀석 겁도 없이 구름 위까지 잘도 올라온다꽥.");
                d.Say("happy", "Laugh", "콰하하! 털복숭이, 손님은 오랜만이다꽥. 구경은 마음껏 해도 좋다. 다만 샹들리에는 건드리지 마라꽥, 내 번개로 켠 거니까.");
            }
            else d.Say("happy", "Talk", "또 왔냐꽥? 구름 위 공기는 맛있지? 콰르릉!");
            d.Say("normal", "Idle", "무엇이 궁금하냐꽥?").Label("menu").Choose(
                new DialogueChoice { text = "천상국은 어떤 곳이에요?", next = "lore", primary = true },
                new DialogueChoice { text = "아래 세상 이야기", next = "below" },
                new DialogueChoice { text = "번개 보여 주세요!", next = "show" },
                new DialogueChoice { text = "물러날게요", next = "bye" });
            d.Say("normal", "Talk", "천상국은 구름 위에 뜬 섬나라다꽥. 바람이 섬을 떠받치고, 내 번개가 성의 불을 밝히지.").Label("lore");
            d.Say("happy", "Laugh", "메인홀의 대계단, 하늘빛 유리 천장 복도, 분수 광장… 전부 이 몸의 자랑이다꽥. 금박은 번개 맞은 구름을 녹여 만든 거다. 콰하하!");
            d.Say("normal", "Yes", "성문의 오리 기사 석상 둘은 천상국의 수호자들이다꽥. 낮잠을 자고 있지만… 깨우면 무섭다꽥.").Then("menu");
            d.Say("troubled", "No", "아래 세상은 늘 시끄럽다꽥. 하프물범들과 고래들이 바다를 두고 '끼룩 전쟁'을 벌였지.").Label("below");
            d.Say("normal", "Talk", "요즘은 고래바다왕국 거북선이 먼바다를 지킨다더군. 고순신이라는 고래 장수가 아주 깐깐하다꽥.");
            d.Say("normal", "Idle", "천상국은 어느 편도 들지 않는다꽥. 구름 위에서 내려다볼 뿐… 그래도 번개가 필요하면 언제든 말해라. 콰르릉!").Then("menu");
            d.Say("happy", "Thunder", "좋다꽥! 잘 봐라 — 콰과광!!!").Label("show");
            d.Say("happy", "Laugh", "콰하하하! 눈이 부시지? 이게 천상국 영주의 번개다꽥!").Then("menu");
            d.Say("normal", "Yes", "그래, 구름 조심해서 다녀라꽥. 섬 가장자리에서 떨어지면… 풍선고래가 주우러 가야 한다꽥.").Label("bye").End();
            return d;
        }
    }
}
