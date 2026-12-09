namespace MoominAction
{
    /// <summary>
    /// 천상국 황제 「황제오리 콰과광」의 대화 — 말투: 짐 · ~느니라 · ~거라 + 말끝 "오리"(사용자 지정: "놀리다오리", "증명하오리"), 크게 화나면 "콰과광!". 초상화 emperor_normal/angry/happy.
    /// 설정(사용자 지정): 하프국 ↔ 천상국 적대 · 고래국 ↔ 천상국 동맹. 여왕 하프리나가 동맹을 청하는 친서(Quests.QueenLetter)를 보내지만
    ///   "우리 친구 고래국을 반파시킨 하프국이... 감히 입을 놀리다오리...... 그러면 번개로 증명하오리!" → 곧바로 「뇌정의 시련」(World/EmperorDuck 전투)
    ///   → 이기면 동맹 보류 + 조건(하프국에 갇힌 고래들이 바다로 돌아간 뒤에 논함) 답신 · 정찰대 철수 · 뇌황의 흰 깃 → 여왕(Story/QueenStory)에게.
    /// 레인보우 딸기 전설(Story/RainbowLegend)은 앞부분만 요약 — 세 친구가 왜 사이가 나빠졌고 각자 바다·땅·하늘로 떠났는지까지.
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
                d.Say("angry", "Thunder", "콰과광!!! 무엄하다오리! 짐의 메인홀에 하프국의 털 냄새라니!").OnShow(() => EmperorDuck.Mark(EmperorDuck.MetId));
                d.Say("normal", "Talk", "짐은 구름 위 천상국의 황제, 뇌황(雷皇) 콰과광이니라오리. 영주의 거처에 있는 콰르릉 대공은 짐의 아우다.");
                d.Say("angry", "No", "천상국은 바다의 고래국과 오랜 벗이니라. 그 벗의 바다를 짓밟은 하프국의 털복숭이가… 무슨 낯으로 짐 앞에 섰느냐오리?");
                d.Say("normal", "Idle", "…흠. 그래도 정찰대를 뚫고 열기구로 여기까지 올라온 배짱은 보아 주마. 말해 보거라오리.");
            }
            else if (EmperorDuck.TrialWon) d.Say("normal", "Yes", "번개를 견딘 하프국의 사신이로구나오리. 고래들은… 아직 바다로 돌아가지 못했느냐?");
            else d.Say("normal", "Idle", "또 왔느냐, 하프국의 털복숭이. 짐은 바쁘니라오리… 용건만 말하거라.");

            bool active = Quests.Log.IsActive(Quests.QueenLetter), hasLetter = EmperorDuck.HasItem("queen_letter");
            var choices = new System.Collections.Generic.List<DialogueChoice>();
            if (active && !EmperorDuck.LetterRead && hasLetter) choices.Add(new DialogueChoice { text = "하프리나 여왕님의 친서를 바친다 민미", next = "letter", primary = true });
            if (EmperorDuck.LetterRead && !EmperorDuck.TrialWon) choices.Add(new DialogueChoice { text = "「뇌정의 시련」을 다시 받겠습니다 민미!", next = "trial", primary = true });
            bool pactNews = Quests.Log.IsActive(Quests.TriplePact) && !EmperorDuck.HasItem("alliance_pact");
            if (pactNews) choices.Insert(0, new DialogueChoice { text = "붙잡혔던 고래들이 바다로 돌아갔어요 민미!", next = "freed", primary = true });
            choices.Add(new DialogueChoice { text = "천상국과 하프국은 왜 원수인가요?", next = "war", primary = choices.Count == 0 });
            choices.Add(new DialogueChoice { text = "메인홀 벽화에는 무슨 이야기가 있나요?", next = "legend" });
            choices.Add(new DialogueChoice { text = "번개 보여 주세요!", next = "show" });
            if (EmperorDuck.TrialWon) choices.Add(new DialogueChoice { text = "시련을 한 번 더! (재대결)", next = "rematch" });
            choices.Add(new DialogueChoice { text = "물러나겠습니다", next = "bye" });
            d.Say("normal", "Idle", "무엇이냐오리?").Label("menu").Choose(choices.ToArray());

            // 하프국 ↔ 천상국 원수 · 고래국 ↔ 천상국 동맹
            d.Say("angry", "No", "끼룩 전쟁을 모르느냐오리? 하프국은 고래국의 바다를 반이나 부수고, 셀 수 없는 고래를 지하 광산에 가두었느니라.").Label("war");
            d.Say("normal", "Talk", "고래국은 천상국의 오랜 동맹이다. 짐의 정찰대 날파리 고래들도 고래국에서 온 아이들이니라오리.");
            d.Say("angry", "Thunder", "벗의 바다를 짓밟은 나라에 하늘 길을 열어 줄 수는 없지! 콰과광!! 그래서 짐은 하프국 하늘 길을 막았느니라오리.");
            d.Say("normal", "Idle", EmperorDuck.TrialWon ? "…허나 번개를 견딘 너를 보아 정찰대는 거두었다. 동맹은, 고래들이 바다로 돌아간 뒤의 이야기니라오리."
                                                        : "고래바다왕국의 고순신 장수도 짐의 벗이다. 하프국은 적이 참 많구나오리.").Then("menu");
            // 레인보우 딸기 전설(앞부분 요약 — 다툼과 떠남까지)
            d.Say("normal", "Talk", "먼 옛날엔 오리도, 하프도, 고래도 모두 한 바다에 살았느니라오리. 세 친구였지.").Label("legend");
            d.Say("happy", "Idle", "바다 가장 깊은 곳에서 레인보우 딸기가 나오기 전까지는… 일곱 빛깔을 품고, 먹는 이의 가장 눈부신 소원을 이뤄 준다는 열매.");
            d.Say("angry", "No", "오리는 하늘의 왕관으로, 하프는 세상에서 가장 아름다운 노래로, 고래는 바다의 보물로 삼고 싶어 했지. 작은 언쟁은 거대한 전쟁이 되었고…");
            d.Say("normal", "Idle", "…승자는 없었느니라오리. 딸기의 빛은 희미해지고, 세 친구는 등을 돌렸다.");
            d.Say("normal", "Talk", "고래는 깊고 푸른 바다로, 하프는 땅 위로, 짐의 조상 오리는 드넓은 하늘로 떠났다. 메인홀 벽화가 바로 그 이야기니라오리.");
            d.Say("angry", "No", "고래는 그 뒤로도 하늘의 벗으로 남았으나… 하프는 땅에서 또 고래를 괴롭혔지. 흥. 뒷이야기가 궁금하면 하프국 책장이나 뒤져 보거라오리.").Then("menu");
            d.Say("happy", "Thunder", "좋다오리! 잘 보거라 — 콰과과광!!!").Label("show");
            d.Say("happy", "Laugh", "콰하하! 아우 콰르릉의 번개는 짐에 비하면 정전기니라오리. …아우에겐 비밀이다.").Then("menu");

            // 동맹 친서 → 곧바로 시련(사용자 지정 대사)
            d.Say("angry", "No", "…하프리나의 친서라고? 흥, 펼쳐 보거라오리.").Label("letter").OnShow(() => { EmperorDuck.Take("queen_letter"); EmperorDuck.Mark(EmperorDuck.LetterReadId); });
            d.Say("normal", "Talk", "『천상국의 황제께. 하프국은 천상국과 동맹을 맺고자 하옵니다. 하늘과 대지가 손을 잡는다면 세 왕국의 오랜 다툼도 끝낼 수 있으리라 믿사옵니다. — 하프리나』");
            d.Say("angry", "Idle", "동맹……? 지금, 동맹이라 했느냐오리?");
            d.Say("angry", "No", "우리 친구 고래국을 반파시킨 하프국이... 감히 입을 놀리다오리......");
            d.Say("angry", "Thunder", "그러면 번개로 증명하오리!ㅣㅣㅣㅣㅣㅣㅣㅣ").OnShow(e.RequestFight).End();
            d.Say("angry", "Windup", "좋다오리! 메인홀 바닥이 곧 시련의 자리니라. 이번엔 끝까지 견뎌 보아라!").Label("trial");
            d.Say("angry", "Thunder", "콰과광!! 번개로 증명하오리!").OnShow(e.RequestFight).End();
            d.Say("happy", "Laugh", "콰하하! 짐도 몸이 근질근질하던 참이다오리. 덤벼라!").Label("rematch").OnShow(e.RequestFight).End();
            d.Say("normal", "Bow", "물러가거라. 천상국의 하늘이 그대를 지켜보느니라오리.").Label("bye").End();
            // 「세 나라의 약속」 — 고래 석방 소식 → 삼국 동맹 서약서 + 폭풍 망토
            d.Say("surprised", "Surprised", "…정말이냐오리?! 하프국 광산의 고래들이… 모두?").Label("freed");
            d.Say("happy", "Laugh", "콰하하하! 실은 짐의 정찰대가 오늘 아침 선착장 바다에서 끼룩끼룩 헤엄치는 돌고래 떼를 보았다고 아뢰었느니라오리!");
            d.Say("normal", "Talk", "고래국 임금에게 번개 전령을 보냈더니, 벌써 물방울 도장이 찍혀 돌아왔다오리. 그 고래도 생일 케이크 일로 그대에게 신세를 졌다더군.");
            d.Say("happy", "Thunder", "자, 짐의 번개 봉인도 찍었다오리 — 콰과광! 삼국 동맹 서약서니라. 하프리나에게 전하거라.")
             .OnShow(() => { EmperorDuck.Give("alliance_pact"); if (!EmperorDuck.Owns("storm_cape")) EmperorDuck.Give("storm_cape"); LightningFx.Strike(e.transform.position + e.transform.forward * 2.5f, 14f, 0.4f); });
            d.Say("happy", "Bow", "그리고 이것은 짐이 아끼던 폭풍 망토다오리. 하늘과 땅과 바다를 잇는 사신에게 어울리지. 고맙다, 털 동그란 친구여.").Then("menu");
            return d;
        }

        /// <summary>시련에서 진 뒤(다시 일어선 황제가 바로 말을 검): 처음이면 동맹 보류 + 조건 답신 · 흰 깃.</summary>
        static void Victory(Dialogue d, bool first)
        {
            if (!first)
            {
                d.Say("happy", "Laugh", "콰과광… 또 졌구나오리! 짐의 번개를 이렇게 견디다니, 하프국 사신 주제에 제법이다.").OnShow(() => { EmperorDuck.JustLost = false; EmperorDuck.GrantVictory(false); });
                d.Say("normal", "Bow", "이것은 상이니라. 다음에도 짐의 몸을 풀어 주거라오리.").End();
                return;
            }
            d.Say("angry", "Idle", "콰… 콰과광… 짐의 번개를… 끝까지 견디다니…오리…").OnShow(() => EmperorDuck.JustLost = false);
            d.Say("normal", "Talk", "…털복숭이, 네 칼끝에는 흔들림이 없구나. 하프국의 사신이 이토록 곧을 줄은 몰랐느니라오리.");
            d.Say("normal", "Yes", "번개를 견딘 자의 말은 듣는 것이 천상국의 법. 오늘부터 정찰대는 하프국의 열기구를 건드리지 않겠다.");
            d.Say("angry", "No", "허나 동맹은 아직이니라오리!");
            d.Say("angry", "Thunder", "하프국 지하 광산에 갇힌 고래들이 모두 바다로 돌아가는 날 — 그날에야 동맹을 논하겠다. 이것이 짐의 답이다!");
            d.Say("normal", "Bow", "답신을 써 주마. 그리고 이것은 시련을 견딘 자에게 주는 짐의 흰 깃이다. 짐의 눈썹 깃이니 소중히 하거라오리.").OnShow(() => EmperorDuck.GrantVictory(true));
            d.Say("normal", "Idle", "가거라, 하프국의 사신이여. 하프리나에게 전하거라 — 짐의 벗 고래들을 잊지 말라고오리.").End();
        }
    }
}
