namespace MoominAction
{
    /// <summary>
    /// 천상국 황제 「황제오리 콰과광」의 대화 — 말투: 짐 · ~느니라 · ~거라 + 말끝 "꽥", 크게 화나면 "콰과광!". 초상화 emperor_normal/angry/happy.
    /// 하프물범 여왕과 연계(사용자 지정): 여왕의 친서(퀘스트 Quests.QueenLetter) → "번개를 견딘 자의 말만 믿는다" → 「뇌정의 시련」(World/EmperorDuck 전투)
    ///   → 이기면 백 년 묵은 진실(사라진 구름은 어린 황제가 번개 연습하다 태운 것 — 아우 콰르릉에게도 비밀) + 답신 · 뇌황의 흰 깃 → 여왕(Story/QueenStory)에게.
    /// </summary>
    public static class EmperorDuckStory
    {
        public static Dialogue Build(EmperorDuck e)
        {
            var d = new Dialogue { title = "천상국 성 · 메인홀", speaker = "황제오리 콰과광", portrait = "emperor", playAnim = e.Play };
            if (EmperorDuck.JustLost || (EmperorDuck.TrialWon && !EmperorDuck.FirstRewardGiven)) { Victory(d, !EmperorDuck.FirstRewardGiven); return d; }
            bool met = Quests.Log.IsDone(EmperorDuck.MetId);
            if (!met)
            {
                d.Say("angry", "Thunder", "콰과광!!! 무엄하다꽥! 짐의 메인홀에 하프프의 털 냄새라니!").OnShow(() => EmperorDuck.Mark(EmperorDuck.MetId));
                d.Say("normal", "Talk", "짐은 구름 위 천상국의 황제, 뇌황(雷皇) 콰과광이니라꽥. 영주의 거처에 있는 콰르릉 대공은 짐의 아우다.");
                d.Say("angry", "No", "백 년 전 천상국의 흰 구름을 퍼 간 하프프의 털복숭이가… 무슨 낯으로 짐 앞에 섰느냐꽥?");
                d.Say("normal", "Idle", "…흠. 그래도 정찰대를 뚫고 열기구로 여기까지 올라온 배짱은 인정하마. 말해 보거라.");
            }
            else if (EmperorDuck.TrialWon) d.Say("happy", "Laugh", "오오, 짐의 벗 민미로구나꽥! 하프프의 하늘 길은 활짝 열어 두었느니라.");
            else d.Say("normal", "Idle", "또 왔느냐, 하프프의 털복숭이. 짐은 바쁘니라꽥… 용건만 말하거라.");

            bool active = Quests.Log.IsActive(Quests.QueenLetter), hasLetter = EmperorDuck.HasItem("queen_letter");
            var choices = new System.Collections.Generic.List<DialogueChoice>();
            if (active && !EmperorDuck.LetterRead && hasLetter) choices.Add(new DialogueChoice { text = "하프리나 여왕님의 친서를 바친다 민미", next = "letter", primary = true });
            if (EmperorDuck.LetterRead && !EmperorDuck.TrialWon) choices.Add(new DialogueChoice { text = "「뇌정의 시련」을 받겠습니다 민미!", next = "trial", primary = true });
            choices.Add(new DialogueChoice { text = "천상국과 하프프는 왜 싸우나요?", next = "war", primary = choices.Count == 0 });
            choices.Add(new DialogueChoice { text = "번개 보여 주세요!", next = "show" });
            if (EmperorDuck.TrialWon) choices.Add(new DialogueChoice { text = "시련을 한 번 더! (재대결)", next = "rematch" });
            choices.Add(new DialogueChoice { text = "물러나겠습니다", next = "bye" });
            d.Say("normal", "Idle", "무엇이냐꽥?").Label("menu").Choose(choices.ToArray());

            // 구름 도둑 전쟁(황제 쪽 이야기)
            d.Say("angry", "No", "백 년 전, 천상국 하늘에서 가장 크고 흰 구름 '백운(白雲)'이 하룻밤 새 사라졌느니라꽥.").Label("war");
            d.Say("normal", "Talk", "그 무렵 하프프 근위대가 긴 사다리를 들고 산꼭대기를 오르내렸고… 얼마 뒤 하프리나의 할머니 여왕이 눈처럼 흰 망토를 둘렀지.");
            d.Say("angry", "Thunder", "그게 짐의 백운이 아니면 무엇이냐꽥! 콰과광!! 그날로 짐은 하프프 하늘 길을 막고 정찰대를 띄웠느니라.");
            d.Say("normal", "Idle", EmperorDuck.TrialWon ? "…뭐, 지금은 다 지나간 이야기다꽥. 크흠." : "고래바다왕국 놈들과도 끼룩 전쟁을 했다지? 하프프는 적이 참 많구나꽥.").Then("menu");
            d.Say("happy", "Thunder", "좋다꽥! 잘 보거라 — 콰과과광!!!").Label("show");
            d.Say("happy", "Laugh", "콰하하! 아우 콰르릉의 번개는 짐에 비하면 정전기니라꽥. …아우에겐 비밀이다.").Then("menu");

            // 친서
            d.Say("angry", "No", "…하프리나의 친서라고? 흥, 펼쳐 보거라꽥.").Label("letter").OnShow(() => { EmperorDuck.Take("queen_letter"); EmperorDuck.Mark(EmperorDuck.LetterReadId); });
            d.Say("normal", "Talk", "『천상국의 황제께. 짐의 망토 안감은 구름이 아니라 북쪽 얼음 바다의 눈꽃 솜이옵니다. 백 년 묵은 오해를 풀고, 두 나라의 하늘 길을 다시 열기를 청하옵니다. — 하프리나』");
            d.Say("angry", "Thunder", "눈꽃 솜? 콰, 콰과광…! 글이야 무엇이든 꾸밀 수 있느니라꽥!");
            d.Say("normal", "Idle", "천상국의 법은 하나다. 번개를 견딘 자의 말만이 참이니라 — 「뇌정의 시련」.");
            d.Say("angry", "Windup", "하프프의 사신이여, 짐의 번개를 끝까지 견디면 이 친서를 믿어 주마꽥. 받겠느냐?")
             .Choose(new DialogueChoice { text = "시련을 받겠습니다 민미!", next = "go", primary = true }, new DialogueChoice { text = "조금 준비하고 올게요", next = "later" });
            d.Say("angry", "Windup", "좋다! 메인홀 바닥이 곧 시련의 자리니라. 번개에 몸이 찌릿하면… 기술이 손에서 미끄러질 게다꽥!").Label("trial");
            d.Say("angry", "Thunder", "콰과광!! 덤벼라꽥!").Label("go").OnShow(e.RequestFight).End();
            d.Say("normal", "Yes", "그래, 짐은 도망가지 않느니라꽥. 각오가 서면 다시 오너라.").Label("later").End();
            d.Say("happy", "Laugh", "콰하하! 짐도 몸이 근질근질하던 참이다꽥. 덤벼라!").Label("rematch").OnShow(e.RequestFight).End();
            d.Say("normal", "Bow", "물러가거라. 천상국의 하늘이 그대를 지켜보느니라꽥.").Label("bye").End();
            return d;
        }

        /// <summary>시련에서 진 뒤(다시 일어선 황제가 바로 말을 검): 처음이면 진실 + 답신 + 흰 깃.</summary>
        static void Victory(Dialogue d, bool first)
        {
            if (!first)
            {
                d.Say("happy", "Laugh", "콰과광… 또 졌구나꽥! 짐의 번개를 이렇게 가볍게 견디다니, 과연 짐의 벗이다.").OnShow(() => { EmperorDuck.JustLost = false; EmperorDuck.GrantVictory(false); });
                d.Say("normal", "Bow", "이것은 상이니라. 다음에도 짐의 몸을 풀어 주거라꽥.").End();
                return;
            }
            d.Say("angry", "Idle", "콰… 콰과광… 짐의 번개를… 끝까지 견디다니…").OnShow(() => EmperorDuck.JustLost = false);
            d.Say("normal", "Talk", "…털복숭이, 네 칼끝에는 흔들림이 없구나. 그런 자가 들고 온 친서라면… 믿어 볼 만하느니라꽥.");
            d.Say("normal", "Idle", "그리고… 이제야 말하지만, 사실 짐도 알고 있었다.");
            d.Say("angry", "No", "백 년 전 사라진 백운은… 어린 짐이 번개 연습을 하다가… 홀랑 태워 버린 것이니라꽥. 쿨럭.");
            d.Say("normal", "Talk", "황제가 구름을 태웠다고 할 수는 없어서… 마침 사다리를 든 하프프 탓을… 크흠, 꽥.");
            d.Say("angry", "Thunder", "이 일은 아우 콰르릉에게도 절대 말하지 마라꽥! 콰과광!");
            d.Say("happy", "Yes", "답신을 써 주마. 하프리나 여왕에게 전하거라 — 천상국은 오늘부터 하프프에 하늘 길을 다시 연다. 정찰대에게도 명을 내리겠느니라.");
            d.Say("happy", "Bow", "그리고 이것은 시련을 견딘 자에게 주는 짐의 흰 깃이다. 짐의 눈썹 깃이니 소중히 하거라꽥.").OnShow(() => EmperorDuck.GrantVictory(true));
            d.Say("happy", "Laugh", "콰하하! 언제든 다시 오너라, 짐의 벗 민미여!").End();
        }
    }
}
