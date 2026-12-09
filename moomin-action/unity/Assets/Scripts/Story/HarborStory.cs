namespace MoominAction
{
    /// <summary>
    /// 남쪽 선착장 어부 철썩이(조랭하프족, 노란 어부 모자 — 초상화 fisher_<표정>).
    /// 인사 → 무엇이 궁금하니? [통통배 타는 법 · 헤엄·잠수하는 법 · 바다 이야기 · 괜찮아요] → 설명 뒤 다시 고르기.
    /// </summary>
    public static class HarborStory
    {
        static int talks;

        /// <summary>퀘스트 「삐진 고래고래 임금님」: 처음이면 부탁 · 진주를 가져오면 건네기(메뉴 전에 끼어듦).</summary>
        static void KingQuest(Dialogue d)
        {
            var q = Quests.Get(Quests.GrumpyKing); if (q == null) return;
            switch (Quests.Log.State(q.id))
            {
                case QuestState.NotStarted:
                    d.Say("surprised", "Surprised", "아참! 털복숭이 친구, 혹시 요즘 바다가 이상한 거 느꼈어?");
                    d.Say("troubled", "No", "바다 위로 딸기가 퐁퐁 튀어 오르고, 물고기들이 공기방울에 갇혀 둥둥 떠다녀…");
                    d.Say("sad", "Sad", "바다 밑 용궁의 고래고래 임금님이 단단히 삐졌대. 생일 케이크 위 딸기를 누가 몽땅 먹어 버렸다나?");
                    d.Say("normal", "Talk", "임금님은 '나보다 센 친구가 오면 기분이 풀릴 거다! 끼룩!' 하고 큰소리쳤대. 혹시… 한번 겨뤄 봐 줄래?")
                     .Choose(new DialogueChoice { text = "수락", next = "kq_yes", primary = true, act = () => Quests.Accept(q) }, new DialogueChoice { text = "나중에", next = "kq_no" });
                    d.Say("happy", "QuestAccept", "고마워! 용궁은 다리 끝에서 바다 쪽으로 쭉, 노란 왕관 부표가 떠 있는 곳 바로 아래야.").Label("kq_yes");
                    d.Say("normal", "Yes", "Z 로 잠수해서 내려가면 커다란 공기방울이 있어. 그 안은 숨도 쉬고 걸어 다닐 수 있지! 공기방울 기둥을 따라가면 돼.");
                    d.Say("troubled", "No", $"임금님이 각성하면 딸기 폭탄이랑 버블 감옥을 쓴대. 떨어질 자리에 분홍 원이 생기면 얼른 밖으로!\n<color=#8A5A1E>퀘스트 — {q.title}</color>").Then("menu");
                    d.Say("sad", "Sad", "그래… 마음이 바뀌면 말해 줘. 임금님이 계속 끼룩끼룩 울고 있대.").Label("kq_no").Then("menu");
                    break;
                case QuestState.Completed:
                    d.Say("happy", "Laugh", "용궁에서 임금님 생일 파티가 한창이래! 커다란 딸기 케이크도 있고, 조랭하프 친구들도 다 모였어. 나도 이따 배 타고 갈 거야!");
                    break;
                case QuestState.Active:
                    if (!Quests.CanTurnIn(q)) { d.Say("troubled", "No", "임금님은 아직도 삐져 있대… 노란 왕관 부표 아래, 용궁 결투장으로 가 봐!"); break; }
                    d.Say("surprised", "Surprised", "그 반짝이는 건… 무지개 진주?! 임금님이 준 거야?")
                     .Choose(new DialogueChoice { text = "보여 주기  (임금님의 무지개 진주)", next = "kq_done", primary = true, act = () => Quests.TurnIn(q), failNext = "menu" }, new DialogueChoice { text = "나중에", next = "menu" });
                    d.Say("happy", "Laugh", "임금님이 친구로 인정했구나! 바다가 다시 잔잔해졌어. 딸기도 더는 안 튀어 오르고!").Label("kq_done");
                    d.Say("happy", "QuestComplete", $"이건 선착장 사람들이 모은 고마움의 선물이야. 받아 줘!\n<color=#8A5A1E>보상 — {q.RewardLine}</color>").Then("menu");
                    break;
            }
        }
        /// <summary>낚시: 낚싯대 빌려주기(fishing_rod) · 하는 법 · 퀘스트 「철썩이의 넙치 요리」(넙치 3).</summary>
        static void FishTalk(Dialogue d)
        {
            var gm = GameManager.Instance; Inventory inv = null; if (gm != null && gm.player != null) gm.player.TryGetComponent(out inv);
            bool hasRod = inv != null && inv.Count(FishMath.Rod) > 0;
            if (!hasRod)
            {
                d.Say("happy", "Laugh", "낚시? 좋지! 마침 남는 대나무 낚싯대가 있어. 빌려줄게!").Label("fish")
                 .OnShow(() => { var g = GameManager.Instance; if (g != null && g.player != null && g.player.TryGetComponent<Inventory>(out var iv) && iv.Count(FishMath.Rod) <= 0) { iv.Add(FishMath.Rod, 1, silent: true); Quests.AnnounceNow("낚싯대를 빌렸다", "철썩이의 낚싯대"); } });
            }
            else d.Say("happy", "Yes", "낚싯대는 잘 쓰고 있지? 헤헤.").Label("fish");
            d.Say("normal", "Talk", "다리 왼쪽 난간이랑 다리 끝 넓은 판에 '낚시터' 팻말이 있어. 거기서 F 를 누르면 휙 던지지.");
            d.Say("surprised", "Surprised", "찌가 가만히 떠 있다가 쏙 들어가면서 느낌표가 번쩍! 아주 잠깐이니까 그때 재빨리 클릭해서 챔질해!");
            d.Say("troubled", "No", "걸리면 그다음부턴 클릭을 마구마구 연타! 손을 쉬면 줄이 풀려서 도망가 버려. 큰 놈일수록 힘이 세지.");
            d.Say("happy", "Laugh", "멸치, 고등어, 넙치, 도미, 연어… 제일 귀한 건 오징어야! 나도 평생 몇 번 못 봤어. 고등어·도미·연어는 먹으면 기운이 나지.");
            d.Say("surprised", "Surprised", "아, 그리고… 가끔 고래가 실수로 걸려. 그럴 땐 얼른 바다로 돌려보내 줘. 여기선 고래 얘기 크게 하면 안 되는 거 알지? 쉿.");
            var q = Quests.Get(Quests.FisherFlounder); if (q == null) { d.Say("happy", "Yes", "그럼 월척 기원할게!").Then("menu"); return; }
            switch (Quests.Log.State(q.id))
            {
                case QuestState.NotStarted:
                    d.Say("normal", "Talk", "그런데 부탁이 하나 있어. 오랜만에 넙치 요리를 하고 싶은데, 넙치 세 마리만 낚아다 줄래?")
                     .Choose(new DialogueChoice { text = "수락", next = "fq_yes", primary = true, act = () => Quests.Accept(q) }, new DialogueChoice { text = "나중에", next = "menu" });
                    d.Say("happy", "QuestAccept", $"고마워! 넙치는 납작하고 두 눈이 한쪽에 몰려 있어. 금방 알아볼 거야.\n<color=#8A5A1E>퀘스트 — {q.title}</color>").Label("fq_yes").Then("menu");
                    break;
                case QuestState.Active:
                    if (!Quests.CanTurnIn(q)) { d.Say("normal", "Talk", $"넙치는 아직이야? 세 마리면 돼! ({q.itemName} {q.itemCount}마리)").Then("menu"); break; }
                    d.Say("surprised", "Surprised", "오오, 넙치 냄새! 세 마리 다 낚았구나?")
                     .Choose(new DialogueChoice { text = "넙치 건네기", next = "fq_done", primary = true, act = () => Quests.TurnIn(q), failNext = "menu" }, new DialogueChoice { text = "나중에", next = "menu" });
                    d.Say("happy", "QuestComplete", $"오늘 저녁은 넙치 조림이다! 이건 고마움의 선물이야. 덤으로 내가 아끼던 연어도!\n<color=#8A5A1E>보상 — {q.RewardLine}</color>").Label("fq_done").Then("menu");
                    break;
                default:
                    d.Say("happy", "Laugh", "넙치 조림 정말 맛있었어! 오징어 낚으면 꼭 자랑하러 와!").Then("menu");
                    break;
            }
        }

        public static Dialogue Fisher(Npc npc)
        {
            var d = new Dialogue { title = "남쪽 선착장", speaker = npc.npcName, portrait = npc.portrait, npc = npc };
            if (talks++ == 0)
            {
                d.Say("happy", "Wave", "어이, 털복숭이 친구! 이 바닷바람 냄새, 처음 맡아 보는 얼굴인데?");
                d.Say("normal", "Talk", "나는 이 선착장을 지키는 조랭하프족 어부 철썩이야. 파도 소리가 철썩철썩해서 철썩이지. 헤헤.");
            }
            else if (Quests.Log.IsDone(Quests.WhalesFreed)) d.Say("happy", "Laugh", "또 왔구나! 아직도 눈앞에 선해 — 고래들이 다리 끝에서 통통통 바다로 뛰어드는 거! 요즘 바다에서 끼룩 소리가 들리면 손을 흔들어 준다니까.");
            else d.Say("happy", "Wave", "또 왔구나! 오늘 바다는 잔잔해서 놀기 딱 좋아.");
            KingQuest(d);
            d.Say("normal", "Talk", "무엇이 궁금하니?").Label("menu")
             .Choose(new DialogueChoice { text = "통통배 타는 법", next = "boat", primary = true },
                     new DialogueChoice { text = "헤엄 · 잠수하는 법", next = "swim" },
                     new DialogueChoice { text = "바다 이야기", next = "story" },
                     new DialogueChoice { text = "용궁 이야기", next = "palace" },
                     new DialogueChoice { text = "낚시하고 싶어요", next = "fish" },
                     new DialogueChoice { text = "괜찮아요", next = "bye" });
            d.Say("happy", "Yes", "다리 끝 오른쪽에 내 통통배를 매어 뒀어. 가까이 가서 F 를 누르면 탈 수 있지.").Label("boat");
            d.Say("normal", "Talk", "W 는 앞으로, S 는 뒤로, A·D 로 방향을 틀어. Shift 를 누르면 굴뚝이 통통통 신나게 연기를 뿜지!");
            d.Say("troubled", "No", "내릴 땐 다시 F. 다리 옆이면 다리 위로 내려 주지만… 바다 한가운데서 내리면 풍덩이야!").Then("menu");
            d.Say("normal", "Talk", "물에 들어가면 저절로 헤엄쳐져. Shift 로 빨리 헤엄칠 수 있지만 기운이 금방 빠져.").Label("swim");
            d.Say("surprised", "Surprised", "Z 를 누르면 잠수! 물속에선 바라보는 쪽으로 헤엄치고, Space 는 위로, 왼쪽 Ctrl 은 아래로 가.");
            d.Say("troubled", "No", "숨이 다 떨어지기 전에 Z 를 다시 눌러 물 위로 올라와야 해. 물에서 나올 땐 모래밭이나 다리 끝 계단으로!").Then("menu");
            d.Say("happy", "Laugh", "이 바다 밑엔 불가사리랑 해초, 분홍 산호가 잔뜩 있어. 다리 기둥 아래가 특히 예쁘지.").Label("story");
            d.Say("surprised", "Surprised", "가끔 산 너머에서 고래고래가 끼룩대는 소리가 들리는데… 설마 바다까지 오는 건 아니겠지?");
            d.Say("happy", "Laugh", "땅콩빵 부스러기를 바다에 뿌리면 물고기들이 줄을 선다니까. 하하!").Then("menu");
            d.Say("happy", "Laugh", Quests.Log.IsDone(Quests.GrumpyKing) ? "요즘 고래고래 임금님이 가끔 선착장까지 와서 땅콩빵을 얻어먹고 가. 생일 케이크도 다시 구웠대!" : "바다 밑 용궁은 노란 왕관 부표 바로 아래야. 커다란 공기방울 안은 숨을 쉴 수 있지!").Label("palace").Then("menu");
            FishTalk(d);
            d.Say("happy", "Wave", "바닷바람 조심하고! 언제든 또 놀러 와.").Label("bye").End();
            return d;
        }
    }
}
