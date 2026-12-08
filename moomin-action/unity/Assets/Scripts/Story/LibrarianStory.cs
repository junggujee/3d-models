namespace MoominAction
{
    /// <summary>
    /// 구래성 왕궁 도서관(알현실 위 2층 — 사용자 지정)의 하프물범 사서 「책갈피」. 초상화 joraeng(조랭하프족). 말투: 조용조용 · ~랍니다 · 쉿.
    /// 퀘스트 「흩어진 전설의 책」(Quests.LegendBooks): 수락하면 서고 곳곳(높은 층 · 사다리 위 · 숨은 구석)에 전설 책 5권이 은은히 빛남(World/LegendBook) — 순서 상관없음.
    /// 5권을 돌려주면 레인보우 딸기의 전설 전문(UI/LegendScroll.PlayAll — 사용자 지정: 책 5권을 모두 읽었을 때) + 보상 「레인보우 딸기 단서」.
    /// </summary>
    public static class LibrarianStory
    {
        const string MetId = "librarian_met";

        public static Dialogue Build(Npc npc)
        {
            var d = new Dialogue { title = "구래성 · 왕궁 도서관", speaker = "하프물범 사서 책갈피", portrait = "joraeng", npc = npc };
            var q = Quests.Get(Quests.LegendBooks); var state = Quests.Log.State(Quests.LegendBooks);
            bool fullAfter = false;
            if (!Quests.Log.IsDone(MetId))
            {
                d.Say("surprised", "Surprised", "쉿…! 여기는 왕궁 도서관이랍니다. 발소리는 조금만 작게요.").OnShow(() => { Quests.Log.Accept(MetId); Quests.Log.Complete(MetId); });
                d.Say("normal", "Talk", "저는 사서 책갈피예요. 이 둥근 서고의 책은 한 권도 빠짐없이 제 머릿속에 들어 있…었는데요.");
            }
            else if (Quests.CanTurnIn(q)) d.Say("happy", "Yes", "어머나, 그 무지개빛 금박…! 전설의 책들을 모두 찾아 주셨군요!");
            else if (state == QuestState.Active) d.Say("normal", "Idle", $"책은 찾으셨나요? 지금까지 {LegendBook.FoundCount()}권이에요. 빛나는 쪽을 잘 살펴보세요.");
            else d.Say("normal", "Idle", "어서 오세요. 오늘은 어떤 책을 찾으시나요? 쉿, 작은 목소리로요.");

            var choices = new System.Collections.Generic.List<DialogueChoice>();
            if (q != null && state == QuestState.NotStarted) choices.Add(new DialogueChoice { text = "무슨 고민이 있나요?", next = "ask", primary = true });
            if (q != null && Quests.CanTurnIn(q)) choices.Add(new DialogueChoice { text = "전설의 책 다섯 권을 돌려준다", next = "turnin", primary = true });
            if (q != null && state == QuestState.Active && !Quests.CanTurnIn(q)) choices.Add(new DialogueChoice { text = "책이 어디 있을까요?", next = "hint", primary = true });
            if (q != null && state == QuestState.Completed) choices.Add(new DialogueChoice { text = "전설을 처음부터 다시 읽고 싶어요", next = "reread", primary = true });
            choices.Add(new DialogueChoice { text = "레인보우 딸기의 전설이 뭐예요?", next = "legend" });
            choices.Add(new DialogueChoice { text = "물러날게요", next = "bye" });
            d.Say("normal", "Idle", "무엇을 도와드릴까요?").Label("menu").Choose(choices.ToArray());

            d.Say("troubled", "No", "그게요… 어젯밤 창문을 열어 두었더니, 바닷바람이 휘이잉 — 「레인보우 딸기의 전설」 다섯 권이 서고 여기저기로 날아가 버렸어요.").Label("ask");
            d.Say("troubled", "Idle", "높은 층 책장 위, 사다리 꼭대기, 아무도 안 가는 구석… 제 지느러미로는 닿지 않는 곳들이라.");
            if (q != null)
                d.Say("normal", "QuestAccept", $"그 책들은 무지개빛 금박이라 가까이 가면 은은하게 빛날 거예요. 순서는 상관없어요. 찾아 주시겠어요?\n<color=#8A5A1E>퀘스트 — {q.title}</color>")
                 .Choose(new DialogueChoice { text = "찾아 드릴게요 민미!", next = "yes", primary = true, act = () => Quests.Accept(q) },
                         new DialogueChoice { text = "다음에요", next = "menu" });
            d.Say("happy", "Yes", "고마워요! 보세요 — 벌써 서고 곳곳이 반짝이기 시작했어요. 찾으면 그 자리에서 읽어 보셔도 돼요.").Label("yes").Then("menu");

            d.Say("normal", "Talk", "빛을 따라가 보세요. 위층 책장 고리, 사다리 위, 낭독대 뒤 구석… 바람은 늘 엉뚱한 곳으로 책을 데려가거든요.").Label("hint").Then("menu");

            d.Say("normal", "Talk", "아주 먼 옛날, 오리와 하프와 고래가 한 바다에 살던 때의 이야기예요.").Label("legend");
            d.Say("troubled", "Idle", "일곱 빛깔의 열매 하나 때문에 세 친구가 갈라섰고, 고래는 바다로, 하프는 땅으로, 오리는 하늘로 떠났대요.");
            d.Say("normal", "Idle", "하프프에서 고래를 미워하는 것도, 천상국이 하프프를 미워하는 것도… 어쩌면 그날부터일지 몰라요. 쉿, 여왕님께는 비밀이에요.").Then("menu");

            if (q != null)
            {
                d.Say("happy", "QuestComplete", $"하나, 둘, 셋, 넷, 다섯… 전부 있어요! 정말 고마워요.\n<color=#8A5A1E>보상 — {q.RewardLine}</color>").Label("turnin")
                 .OnShow(() => { if (Quests.TurnIn(q)) fullAfter = true; });
                d.Say("surprised", "Surprised", "어머, 제5권 사이에 낡은 바다 지도가 끼워져 있었네요. '세 친구가 처음 만난 바다'… 일곱 빛깔 점 하나.");
                d.Say("normal", "Talk", "이건 당신이 가지세요. 전설이 정말이라면… 레인보우 딸기는 아직 그 바다 어딘가에서 빛나고 있을 거예요.");
                d.Say("happy", "Idle", "자, 이제 다섯 권을 처음부터 끝까지 이어서 읽어 드릴게요. 조용히 들어 보세요.").End();
            }
            d.Say("happy", "Idle", "그럼요. 촛불을 조금 낮출게요… 쉿.").Label("reread").OnShow(() => fullAfter = true).End();
            d.Say("normal", "Bow", "조용히 살펴 가세요. 책은 제자리에 꽂아 주시고요.").Label("bye").End();

            d.onEnd = () => { if (fullAfter) { fullAfter = false; UI.LegendScroll.PlayAll(() => Toast.Show("「레인보우 딸기 단서」 — 세 친구가 처음 만난 바다를 찾아보자.")); } };
            return d;
        }
    }
}
