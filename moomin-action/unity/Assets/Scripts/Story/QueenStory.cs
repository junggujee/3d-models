using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 하프프 왕국의 하프물범 여왕 하프리나(구래성 알현실, 초상화 queen_* — 금박 메달). 말투: 짐 · ~니라 · ~구나 · ~거라(고풍스럽고 다정하게).
    /// 처음: 여왕 소개 → 민미 소개(선택지) → 왕국 소개 → 퀘스트 「여왕의 등불」(곰기름 2) 제시.
    /// 그 뒤: 선택지 ① 이 왕국에 대해 자세히 소개해줘 민미 ② 장비에 축복을 부탁해 민미(퀘스트 끝내기 전엔 잠김)
    ///             ③ 끼루룩 끼룩끼룩 민미민미 → "? 뭐야 하프 너 고래족이었나." → "어쩔 수 없군." → "넌 지하감옥으로 가라" → 지하감옥
    ///         (+ 곰기름을 다 모았으면 바치기 · 물러나기)
///         ⑥ 친서 뒤: 「바다로 돌아가는 길」(레인보우 딸기 단서로 설득 → release_order · 노역장 방문 VisitDungeon) → 서릿발 장군 → 「세 나라의 약속」(alliance_pact → 삼국 동맹, 다음 이야기 예고)
///         ④ 등불을 밝힌 뒤: 「구름 위로 보내는 친서」 — 천상국 황제오리 콰과광에게 친서(queen_letter) → 뇌정의 시련 → 답신(emperor_reply: 동맹 보류 + 조건 — 붙잡은 고래들을 바다로)을 가져오면 완료
    /// </summary>
    public static class QueenStory
    {
        public static Dialogue Build(Npc npc)
        {
            var d = new Dialogue { title = "구래성 · 알현실", speaker = "하프물범 여왕", portrait = "queen", npc = npc };
            var q = Quests.Get(Quests.QueenLamps);
            if (!Quests.Log.IsDone(Quests.QueenMet)) First(d, q); else Menu(d, q);
            return d;
        }

        static void MarkMet() { Quests.Log.Accept(Quests.QueenMet); Quests.Log.Complete(Quests.QueenMet); }

        // ── 처음 만남: 서로 소개 · 왕국 소개 · 퀘스트
        static void First(Dialogue d, QuestDef q)
        {
            d.Say("surprised", "Surprised", "오호… 맨두가 성문을 열어 주었다니. 꿀바른 땅콩빵을 들고 온 손님이 바로 그대로구나.").OnShow(MarkMet);
            d.Say("normal", "Talk", "짐은 이 구래성의 주인이자 눈처럼 흰 하프물범들의 여왕, 하프리나니라.");
            d.Say("normal", "Idle", "그대는 누구인가? 이름을 들려주겠느냐?")
             .Choose(new DialogueChoice { text = "민미라고 해요! 조랭하프 마을에서 왔어요 민미", next = "me", primary = true });
            d.Say("happy", "Laugh", "민미… 동글동글 귀여운 이름이로구나. 반갑다, 민미.").Label("me");
            d.Say("normal", "Talk", "이곳은 하프프 왕국. 바다와 산 사이, 이 언덕 위에 하프물범들이 세운 나라란다.");
            d.Say("happy", "Yes", "성문은 근위대 엘리트 맨두가, 언덕 아래 마을은 짐의 사랑스러운 조랭하프 백성들이 지키고 있지.");
            d.Say("normal", "Talk", "그리고 이 알현실의 별빛 샹들리에는 왕국의 자랑이니라. 그런데…");
            d.Say("sad", "Sad", "겨울이 가까워지며 등불이 하나둘 꺼져 가고 있구나. 이대로면 성 안이 어둠에 잠길 게다.");
            if (q == null) { d.Say("normal", "Idle", "…부디 편히 쉬다 가거라.").End(); return; }
            d.Say("troubled", "Talk", "등불을 밝히는 데는 곰곰이가 겨울잠용으로 모아 둔 진한 곰기름이 제일이지. 보스 웨이브에 나타나는 그 잠꾸러기 곰 말이다.");
            d.Say("normal", "QuestAccept", $"민미, 곰곰이를 혼내 주고 곰기름 두 병을 가져와 줄 수 있겠느냐?\n<color=#8A5A1E>퀘스트 — {q.title}</color>")
             .Choose(new DialogueChoice { text = "맡겨 주세요 민미!", next = "yes", primary = true, act = () => Quests.Accept(q) }, new DialogueChoice { text = "조금 생각해 볼게요 민미", next = "later" });
            d.Say("happy", "Laugh", "고맙구나! 등불이 다시 켜지면, 짐이 그대의 장비에 왕실의 축복을 내려 주마.").Label("yes").End();
            d.Say("normal", "Yes", "그래, 서두를 필요는 없다. 마음이 정해지면 다시 오너라.").Label("later").End();
        }

        // ── 그 뒤: 선택지
        static void Menu(Dialogue d, QuestDef q)
        {
            var state = q != null ? Quests.Log.State(q.id) : QuestState.NotStarted;
            bool done = state == QuestState.Completed, ready = q != null && Quests.CanTurnIn(q);
            string hello = ready ? "그 반짝이는 병은… 곰기름이로구나!" : state == QuestState.Active ? "곰기름은 구했느냐? 등불이 그대를 기다리고 있단다." : done ? "민미, 왔구나. 샹들리에가 다시 환하게 빛나는구나." : "다시 왔구나, 민미.";
            var lq0 = Quests.Get(Quests.QueenLetter);
            if (lq0 != null && Quests.CanTurnIn(lq0)) hello = "그 하늘빛 두루마리… 번개 금 봉인! 설마 천상국 황제의 답신이냐?";
            else if (lq0 != null && Quests.Log.IsActive(lq0.id)) hello = "친서는 황제에게 닿았느냐? 천상국 메인홀의 그 시끄러운 오리 말이다.";
            var wr0 = Quests.Get(Quests.WhaleRelease); var tp0 = Quests.Get(Quests.TriplePact);
            if (tp0 != null && Quests.CanTurnIn(tp0)) hello = "그 금테 두루마리… 번개 봉인과 물방울 도장이 나란히?! 민미, 설마…!";
            else if (tp0 != null && Quests.Log.IsActive(tp0.id)) hello = "고래들이 바다로 돌아갔다고 들었다. 황제에게 소식은 전했느냐?";
            else if (Quests.Log.IsActive(Quests.FrostKey) && EmperorDuck.HasItem("frost_key")) hello = "그 얼음 열쇠는… 서릿발의 것이로구나. 반란을 잠재웠느냐?";
            else if (Quests.Log.IsActive(Quests.FrostKey)) hello = "서릿발이 반란을…! 짐의 가장 오래된 대신이 창을 들다니. 민미, 고래들을 지켜 다오.";
            else if (wr0 != null && Quests.Log.IsActive(wr0.id)) hello = "명령서는 간수에게 전했느냐? 노역장으로 내려가려면 짐에게 말하거라.";
            d.Say(ready ? "surprised" : "normal", ready ? "Surprised" : "Talk", hello);
            var choices = new List<DialogueChoice>
            {
                new DialogueChoice { text = "이 왕국에 대해 자세히 소개해줘 민미", next = "lore", primary = !ready },
                new DialogueChoice { text = done ? "장비에 축복을 부탁해 민미" : "장비에 축복을 부탁해 민미  (잠김)", next = done ? "bless" : "locked" },
                new DialogueChoice { text = "끼루룩 끼룩끼룩 민미민미", next = "whale" },
            };
            if (ready) choices.Insert(0, new DialogueChoice { text = "곰기름 두 병을 바친다", next = "turnin", primary = true, act = () => Quests.TurnIn(q), failNext = "menu" });
            if (q != null && state == QuestState.NotStarted) choices.Add(new DialogueChoice { text = "등불 일을 맡을게요 민미", next = "accept", act = () => Quests.Accept(q) });
            // 황제오리 연계: 「구름 위로 보내는 친서」(등불을 밝힌 뒤 열림)
            var lq = Quests.Get(Quests.QueenLetter); var lstate = lq != null ? Quests.Log.State(lq.id) : QuestState.NotStarted;
            if (lq != null && done && lstate == QuestState.NotStarted) choices.Insert(1, new DialogueChoice { text = "천상국과는 정말 화해할 수 없나요? 민미", next = "sky", primary = !ready });
            if (lq != null && lstate == QuestState.Active && Quests.CanTurnIn(lq)) choices.Insert(0, new DialogueChoice { text = "황제오리의 답신을 전한다", next = "reply", primary = true });
            else if (lq != null && lstate == QuestState.Active && !EmperorDuck.LetterRead && !EmperorDuck.HasItem("queen_letter"))
                choices.Insert(1, new DialogueChoice { text = "친서를… 잃어버렸어요 민미", next = "relost" });
            // 고래 석방 → 삼국 동맹(「바다로 돌아가는 길」 · 「세 나라의 약속」)
            var wr = Quests.Get(Quests.WhaleRelease); var tp = Quests.Get(Quests.TriplePact); var wstate = wr != null ? Quests.Log.State(wr.id) : QuestState.NotStarted;
            if (wr != null && lstate == QuestState.Completed && wstate == QuestState.NotStarted) choices.Insert(0, new DialogueChoice { text = "붙잡힌 고래들을 바다로 돌려보내 주세요 민미", next = "free", primary = !ready });
            if (wr != null && wstate == QuestState.Active && !EmperorDuck.HasItem("release_order")) choices.Insert(0, new DialogueChoice { text = "명령서를… 잃어버렸어요 민미", next = "orderlost" });
            if (wstate == QuestState.Active || Quests.Log.IsActive(Quests.FrostKey)) choices.Insert(0, new DialogueChoice { text = "지하 노역장으로 보내 주세요 민미", next = "visit", primary = true });
            if (tp != null && Quests.CanTurnIn(tp)) choices.Insert(0, new DialogueChoice { text = "삼국 동맹 서약서를 바친다", next = "pact", primary = true });
            var fkq = Quests.Get(Quests.FrostKey);
            if (fkq != null && Quests.CanTurnIn(fkq) && !RebellionBattle.Running)                          // 난전 뒤 바로 못 바쳤을 때(저장·불러오기)
                choices.Insert(0, new DialogueChoice { text = "서릿발 열쇠를 바친다", next = "done", primary = true, act = RebellionBattle.Conclude, failNext = "menu" });
            choices.Add(new DialogueChoice { text = "물러날게요 민미", next = "bye" });
            d.Say("normal", "Idle", "무슨 일로 왔느냐, 민미?").Label("menu").Choose(choices.ToArray());
            if (wr != null) Release(d, wr);
            if (tp != null) Pact(d, tp);
            if (fkq != null) RebellionStory.Ending(d);

            // ① 왕국 소개
            d.Say("normal", "Talk", "하프프 왕국은 아주 먼 옛날, 얼음 바다에서 올라온 하프물범들이 세운 나라란다.").Label("lore");
            d.Say("happy", "Yes", "첫 여왕께서 진주 지팡이로 이 언덕을 콩 두드리시자, 눈처럼 하얀 성이 솟아올랐다고 전해지지. 그게 바로 구래성이니라.");
            d.Say("normal", "Talk", "언덕 아래 조랭하프 마을은 짐의 백성들의 마을이고, 남쪽 바다 밑에는 고래족의 용궁이 있단다.");
            d.Say("troubled", "No", "고래족과는… 흠, 사이가 좋지 않단다. 오래전 고래족과 하프물범이 이 바다를 두고 크게 싸웠지. 그것이 '끼룩 전쟁'이니라.");
            d.Say("normal", "Talk", "고래들이 끼룩끼룩 몰려와 언덕을 넘보았으나, 하프프의 근위대가 그물과 얼음 창으로 막아 냈다. 그때 이 왕국에서 붙잡힌 고래가 셀 수도 없었단다.");
            d.Say("troubled", "Idle", "그 뒤로 하프프에서 '끼룩' 소리는 곧 고래족의 말… 고래 말을 하는 자는 지금도 지하 광산으로 보내는 것이 이 나라의 법이니라.");
            d.Say("normal", "Talk", "…요즘 고래고래 임금님이 생일 잔치를 연다니, 언젠가는 화해할 날도 오겠지.");
            d.Say("troubled", "No", "하늘 위의 천상국은 고래족의 오랜 벗이니라. 끼룩 전쟁 뒤로 그 번개 오리들은 하프프를 원수로 여기고 하늘 길도 막아 버렸지. 흥.");
            d.Say("normal", "Talk", "성문은 맨두가, 성 안은 근위대가 지킨다. 성 깊은 곳엔 짐도 함부로 열지 않는 보물고와…");
            d.Say("happy", "Laugh", "…말 안 듣는 이들이 땀 흘리는 지하감옥과 광산 노역장이 있지. 후후, 그대는 갈 일이 없겠지?").Then("menu");

            // ② 축복(잠김 / 열림)
            d.Say("troubled", "No", "그 축복은 왕국의 등불을 밝힌 이에게만 내리는 것이니라. 곰기름 두 병을 먼저 부탁하마.").Label("locked").Then("menu");
            d.Say("normal", "QuestAccept", "좋다. 장비를 가까이 내밀어 보거라…").Label("bless").OnShow(Bless);
            d.Say("happy", "Laugh", BlessText()).Then("menu");

            // ③ 고래 말 → 지하감옥
            d.Say("surprised", "Surprised", "-? 뭐야 하프 너 고래족이었나.").Label("whale");
            d.Say("troubled", "No", "-어쩔 수 없군.");
            d.Say("troubled", "Idle", "-넌 지하감옥으로 가라").OnShow(() => { if (CastleInterior.Instance != null) CastleInterior.Instance.pendingDungeon = true; }).End();

            // 황제오리 연계 — 친서 맡기기
            if (Quests.Get(Quests.QueenLetter) is QuestDef lqd)
            {
                d.Say("troubled", "Idle", "…천상국 말이냐. 그 번개 오리들은 바다의 고래국과 오랜 동맹이니라. 끼룩 전쟁 뒤로 하프프를 원수로 여기지.").Label("sky");
                d.Say("troubled", "No", "고래들의 바다가 반이나 부서졌다고, 하프프 광산에 고래들이 갇혀 있다고… 그 일로 천상국은 하프프 하늘 길을 막았느니라.");
                d.Say("normal", "Talk", "허나 하늘과 대지가 손을 잡는다면, 아주 먼 옛날 세 친구가 갈라선 그날부터 이어진 다툼도 끝낼 수 있지 않겠느냐.");
                d.Say("normal", "Talk", "천상국을 다스리는 이는 콰르릉 대공의 형, 황제오리 콰과광. 성미가 불같지만… 용기 있는 자의 말은 듣는다고 하더구나.");
                d.Say("normal", "QuestAccept", $"민미, 열기구를 타고 올라가 동맹을 청하는 이 친서를 황제에게 전해 주겠느냐? 하늘 길을 다시 열고 싶구나.\n<color=#8A5A1E>퀘스트 — {lqd.title}</color>")
                 .Choose(new DialogueChoice { text = "제가 전할게요 민미!", next = "skyyes", primary = true, act = () => { if (!Quests.Accept(lqd)) return false; EmperorDuck.Give("queen_letter"); return true; } },
                         new DialogueChoice { text = "조금 생각해 볼게요 민미", next = "menu" });
                d.Say("happy", "Yes", "고맙구나. 대장간의 풍선고래에게 부탁하면 열기구를 태워 줄 게다. 정찰대를 조심하거라 — 그 오리들은 하프프 냄새만 맡아도 달려드니.").Label("skyyes");
                d.Say("normal", "Talk", "황제는 천상국 성 메인홀, 큰 계단 아래에 있다고 들었다. 짐의 이름을 대거라.").Then("menu");
                d.Say("surprised", "Surprised", "잃어버렸다고? …후후, 괜찮다. 짐이 한 통 더 써 주마. 이번엔 꼭 품에 넣어 두거라.").Label("relost").OnShow(() => EmperorDuck.Give("queen_letter")).Then("menu");
                // 답신 → 완료(동맹 보류 + 조건)
                d.Say("surprised", "Surprised", $"…『하프프의 여왕께. 그대의 사신이 짐의 번개를 끝까지 견뎠으니, 오늘부터 천상국 정찰대는 하프프의 열기구를 막지 않겠다. 허나 동맹은 하프국이 붙잡은 고래들을 바다로 돌려보낸 뒤에 논하겠오리. — 뇌황 콰과광』\n<color=#8A5A1E>보상 — {lqd.RewardLine}</color>").Label("reply")
                 .OnShow(() => Quests.TurnIn(lqd));
                d.Say("troubled", "No", "…고래들을 바다로, 라. 끝에 붙은 '오리'까지 그 오리 황제답구나.");
                d.Say("troubled", "Idle", "지하 광산의 고래들은 끼룩 전쟁 때부터 붙잡혀 온 이들이니라. 짐의 대신들이 쉽게 고개를 끄덕이지는 않을 게다…");
                d.Say("normal", "Talk", "그래도 하늘 길이 열렸고, 황제가 문을 완전히 닫지는 않았구나. 이것만으로도 백 년 만의 일이니라.");
                d.Say("happy", "Yes", "고맙다, 민미. 고래들의 일은… 짐이 깊이 생각해 보마. 언젠가 그대에게 다시 부탁할 날이 올지도 모르겠구나.").Then("menu");
            }

            // 퀘스트 완료 · 수락 · 작별
            d.Say("happy", "QuestComplete", q != null ? $"오오… 이 진한 향! 등불이 다시 별처럼 빛나겠구나. 고맙다, 민미.\n<color=#8A5A1E>보상 — {q.RewardLine}</color>" : "고맙구나.").Label("turnin");
            d.Say("happy", "Yes", "약속대로 이제부터 짐의 축복을 청할 수 있느니라. '장비에 축복을 부탁해'라고 말하거라.").Then("menu");
            d.Say("happy", "Laugh", "고맙구나! 곰곰이는 보스 웨이브에 나타난다. 곰기름 두 병, 기다리마.").Label("accept").Then("menu");
            d.Say("normal", "Yes", "그래, 조심히 가거라. 구래성의 문은 언제나 열려 있단다.").Label("bye").End();
        }

        /// <summary>「바다로 돌아가는 길」 — 레인보우 딸기 단서(도서관)로 여왕을 설득 → 고래 석방 명령서. 단서가 없으면 도서관 사서를 알려 줌.</summary>
        static void Release(Dialogue d, QuestDef wr)
        {
            bool clue = EmperorDuck.HasItem("rainbow_clue");
            d.Say("troubled", "Sad", "…고래들 말이로구나. 짐도 밤마다 지하에서 올라오는 끼룩 소리를 듣는단다.").Label("free");
            if (!clue)
            {
                d.Say("troubled", "No", "허나 대신들은 '고래는 하프프의 원수'라고만 하는구나. 그들의 마음을 돌릴 무언가가 없으면 짐의 옥새도 무겁기만 하니라.");
                d.Say("normal", "Talk", "위층 왕궁 도서관의 사서가 아주 오래된 전설을 모은다더구나. 하프와 고래가 원수가 아니었던 시절의 이야기 말이다… 그것이라면 혹시.").Then("menu");
                return;
            }
            d.Say("surprised", "Surprised", "그 낡은 지도는…? 오리 · 하프 · 고래가 손을 모은 그림… '세 친구가 처음 만난 바다'…!");
            d.Say("sad", "Sad", "레인보우 딸기의 전설. 어릴 적 유모가 들려주던 옛이야기니라. 우리는 원래 한 바다의 친구였다고…");
            d.Say("normal", "Talk", "딸기 하나를 두고 다투다 고래는 바다로, 하프는 땅으로, 오리는 하늘로 갈라섰다지. 그 다툼을 짐의 대에서도 이어 가야 하겠느냐.");
            d.Say("normal", "QuestAccept", $"…좋다. 대신들에게는 이 지도를 보이마. 짐의 옥새를 찍은 고래 석방 명령서니라. 지하 노역장의 간수에게 전하거라.\n<color=#8A5A1E>퀘스트 — {wr.title}</color>")
             .Choose(new DialogueChoice { text = "꼭 전할게요 민미!", next = "freeyes", primary = true, act = () => { if (!Quests.Accept(wr)) return false; EmperorDuck.Give("release_order"); return true; } },
                     new DialogueChoice { text = "조금 생각해 볼게요 민미", next = "menu" });
            d.Say("troubled", "Idle", "다만… 광산 감독관 서릿발 장군이 걸리는구나. 끼룩 전쟁 때 부하들을 많이 잃어 고래라면 이를 가는 고집쟁이니라.").Label("freeyes");
            d.Say("normal", "Yes", "노역장으로 내려가려거든 짐에게 말하거라. 이번엔 죄수가 아니라 짐의 사신으로 보내 주마.").Then("menu");
            d.Say("surprised", "Surprised", "또 잃어버렸느냐? …후후, 옥새는 짐의 손에 있으니 걱정 말거라. 다시 찍어 주마.").Label("orderlost").OnShow(() => EmperorDuck.Give("release_order")).Then("menu");
            d.Say("normal", "Yes", "그래. 근위병들이 노역장 계단까지 데려다줄 게다. 조심하거라, 민미.").Label("visit")
             .OnShow(() => { var ci = CastleInterior.Instance; if (ci != null) ci.pendingVisit = true; }).End();
        }
        /// <summary>「세 나라의 약속」 완료 — 옥새를 찍어 삼국 동맹 → 다음 이야기(세 친구가 처음 만난 바다) 예고.</summary>
        static void Pact(Dialogue d, QuestDef tp)
        {
            d.Say("surprised", "Surprised", $"…『고래국 · 천상국 · 하프프, 세 나라는 오늘부터 다시 한 바다의 친구가 되기를 약속한다.』 고래 임금님의 물방울 도장까지…!\n<color=#8A5A1E>보상 — {tp.RewardLine}</color>").Label("pact")
             .OnShow(() => Quests.TurnIn(tp));
            d.Say("happy", "QuestComplete", "쿵! …짐의 옥새도 찍었느니라. 백 년 넘게 이어진 끼룩 전쟁이, 털 동글한 사신 하나 덕분에 끝났구나.");
            d.Say("happy", "Laugh", "서릿발 장군에게도 짐이 직접 말하마. 그 고집쟁이도 속으로는 지쳐 있었을 게다.");
            d.Say("normal", "Talk", "그런데 민미… 그 낡은 지도의 일곱 빛깔 점 말이다. 세 친구가 처음 만난 바다… 그곳에 아직도 레인보우 딸기가 남아 있을까?");
            d.Say("normal", "Yes", "언젠가 세 나라가 함께 그 바다를 찾아 나서는 날이 오겠지. 그날 앞장설 이는… 후후, 말하지 않아도 알겠지?").Then("menu");
        }

        static List<string> lastBlessed = new();
        static void Bless()
        {
            lastBlessed.Clear();
            var gm = GameManager.Instance; if (gm == null || gm.player == null || !gm.player.TryGetComponent<Inventory>(out var inv)) return;
            lastBlessed = inv.BlessEquipped();
            var p = gm.player.transform.position + Vector3.up * 0.8f;
            SparkBurst.Spawn(p, Vector3.up, 70, 6f, new Color(1f, 0.88f, 0.5f)); SparkBurst.Spawn(p, Vector3.up, 30, 4f, new Color(0.5f, 0.75f, 1f));
            if (lastBlessed.Count > 0) Quests.AnnounceNow("여왕의 축복", string.Join(" · ", lastBlessed));
        }
        /// <summary>축복 대사(OnShow 뒤에 보이는 줄이라, 글자는 그때 정해짐 — 대사 생성 시점엔 미리 계산).</summary>
        static string BlessText()
        {
            var gm = GameManager.Instance; if (gm == null || gm.player == null || !gm.player.TryGetComponent<Inventory>(out var inv)) return "짐, 하프리나의 이름으로… 축복을!";
            var names = new List<string>(); bool any = false;
            foreach (var id in inv.EquippedIds()) { var dd = ItemDatabase.Get(id); if (dd == null || !dd.Equippable) continue; any = true; if (!inv.Blessed(id)) names.Add(dd.name); }
            if (!any) return "흠… 그대는 지금 낀 장비가 없구나. 장비를 갖추고 다시 오거라.";
            if (names.Count == 0) return "이미 그대의 장비엔 짐의 축복이 깃들어 있구나. 새 장비를 끼면 다시 오거라.";
            return $"짐, 하프리나의 이름으로… 「{string.Join(", ", names)}」에 왕실의 축복을!\n<color=#8A5A1E>무기: 공격 ×1.06 · 최종 위력 +1 / 방어구·아티팩트: 받는 피해 -2% · 최대 체력 +10</color>";
        }
    }
}
