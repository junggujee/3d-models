using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>퀘스트 정의: 누가 · 무엇을 몇 개 · 보상.</summary>
    public class QuestDef
    {
        public string id, title, giver, summary, itemId, itemName; public int itemCount;
        public long rewardExp; public int rewardGold; public (string id, int count)[] rewardItems = new (string, int)[0];
        public string RewardLine
        {
            get
            {
                var l = new List<(string, int)>(); foreach (var (rid, n) in rewardItems) { var d = ItemDatabase.Get(rid); l.Add((d != null ? d.name : rid, n)); }
                return QuestText.Rewards(rewardExp, rewardGold, l);
            }
        }
    }

    /// <summary>
    /// 퀘스트 목록 + 진행 기록(QuestLog) + 건네기·보상. 저장은 SaveData.quests(SaveSystem 이 Export/Import).
    /// 첫 이야기: 땅콩빵이 먹고 싶은 조랭이(Story/JoraengStory) — 땅콩빵 조각 2개 → 경험치 120 · 금화 50 · 빨간 물약 2.
    /// </summary>
    public static class Quests
    {
        public const string PeanutCraving = "peanut_craving";
        public const string GrumpyKing = "grumpy_king";
        /// <summary>하프물범 여왕의 첫 부탁 — 알현실 샹들리에 등불을 다시 밝힐 곰기름. 끝내면 「장비에 축복」이 열림.</summary>
        public const string QueenLamps = "queen_lamps";
        /// <summary>어부 철썩이의 부탁 — 선착장에서 낚은 넙치 3마리(넙치 요리).</summary>
        public const string FisherFlounder = "fisher_flounder";
        /// <summary>여왕의 두 번째 부탁 — 천상국 황제오리에게 동맹을 청하는 친서를 전하고 답신을 받아 오기(하프프 ↔ 천상국 적대, 천상국 = 고래국 동맹). 「여왕의 등불」을 끝낸 뒤 열림.</summary>
        public const string QueenLetter = "queen_letter";
        /// <summary>왕궁 도서관 하프물범 사서의 부탁 — 서고 곳곳에 흩어진 「레인보우 딸기의 전설」 책 5권(World/LegendBook · Story/LibrarianStory). 보상 = 레인보우 딸기 단서.</summary>
        public const string LegendBooks = "legend_books";
        /// <summary>여왕의 세 번째 부탁(친서 다음) — 레인보우 딸기 단서로 여왕을 설득해 「고래 석방 명령서」를 받아 간수에게 전하기. 아이템 release_order.</summary>
        public const string WhaleRelease = "whale_release";
        /// <summary>간수의 부탁 — 석방을 막아선 광산 감독관 서릿발 장군을 꺾고 「서릿발 열쇠」로 감방을 열기. 아이템 frost_key.</summary>
        public const string FrostKey = "frost_key";
        /// <summary>고래들이 바다로 돌아간 뒤 — 황제오리의 「삼국 동맹 서약서」를 여왕에게 전하기. 아이템 alliance_pact.</summary>
        public const string TriplePact = "triple_pact";
        /// <summary>돌고래 죄수들이 풀려났는가(퀘스트와 별개 기록 — 노역장에 돌고래를 다시 세우지 않음).</summary>
        public const string WhalesFreed = "whales_freed";
        /// <summary>서릿발 장군을 처음 꺾었는가.</summary>
        public const string FrostDefeated = "frost_defeated";
        /// <summary>여왕과 처음 인사를 나눴는가(퀘스트와 별개 기록).</summary>
        public const string QueenMet = "queen_met";
        public static readonly QuestLog Log = new QuestLog();
        static readonly Dictionary<string, QuestDef> defs = new Dictionary<string, QuestDef>();
        /// <summary>수락·완료·가방 변화로 추적 HUD 를 다시 그려야 할 때.</summary>
        public static event Action Updated;
        /// <summary>화면 가운데 큰 알림(퀘스트 수락 / 완료).</summary>
        public static event Action<string, string> Announce;

        static Quests()
        {
            Add(new QuestDef
            {
                id = PeanutCraving, title = "땅콩빵이 먹고 싶은 조랭이", giver = "조랭이", summary = "배고픈 조랭이에게 땅콩빵 조각 두 개를 가져다주자. 땅콩빵은 산 쪽에 있고, 때리면 조각이 떨어진다.",
                itemId = "peanut_piece", itemName = "땅콩빵 조각", itemCount = 2, rewardExp = 120, rewardGold = 50, rewardItems = new[] { ("potion_red", 2) },
            });
            Add(new QuestDef
            {
                id = GrumpyKing, title = "삐진 고래고래 임금님", giver = "철썩이",
                summary = "바다 밑 용궁의 고래고래 임금님이 생일 케이크 딸기를 잃어버려 단단히 삐졌다. 용궁 결투장에서 임금님과 겨뤄 기분을 풀어 주고, 친구의 증표를 받아 오자.",
                itemId = "royal_pearl", itemName = "임금님의 무지개 진주", itemCount = 1, rewardExp = 1500, rewardGold = 600, rewardItems = new[] { ("potion_red", 3), ("potion_blue", 2) },
            });
            Add(new QuestDef
            {
                id = QueenLamps, title = "여왕의 등불", giver = "하프물범 여왕",
                summary = "구래성 알현실의 큰 샹들리에가 하나둘 꺼져 간다. 등불을 밝히는 데는 곰곰이가 겨울잠용으로 모아 둔 진한 곰기름이 제일이라고. 보스 웨이브의 곰곰이를 쓰러뜨려 곰기름 두 병을 여왕에게 바치자.",
                itemId = "bear_oil", itemName = "곰기름", itemCount = 2, rewardExp = 1800, rewardGold = 800, rewardItems = new[] { ("potion_red", 3), ("shard_star", 4) },
            });
            Add(new QuestDef
            {
                id = FisherFlounder, title = "철썩이의 넙치 요리", giver = "철썩이",
                summary = "어부 철썩이가 오랜만에 넙치 요리를 하고 싶어 한다. 선착장 다리의 낚시터에서 넙치 세 마리를 낚아 가져다주자. 느낌표가 뜨면 재빨리 클릭, 그다음엔 연타!",
                itemId = "fish_flounder", itemName = "넙치", itemCount = 3, rewardExp = 600, rewardGold = 300, rewardItems = new[] { ("potion_red", 2), ("fish_salmon", 1) },
            });
            Add(new QuestDef
            {
                id = QueenLetter, title = "구름 위로 보내는 친서", giver = "하프물범 여왕",
                summary = "여왕 하프리나가 천상국과 동맹을 맺고 싶어 한다. 고래국의 벗인 천상국은 하프프를 원수로 여긴다. 풍선고래 열기구를 타고 올라가, 메인홀의 황제오리 뇌황에게 동맹을 청하는 친서를 전하고 답신을 받아 오자.",
                itemId = "emperor_reply", itemName = "황제의 답신", itemCount = 1, rewardExp = 2600, rewardGold = 1200, rewardItems = new[] { ("potion_red", 3), ("potion_blue", 2), ("shard_star", 5) },
            });
            Add(new QuestDef
            {
                id = LegendBooks, title = "흩어진 전설의 책", giver = "하프물범 사서",
                summary = "왕궁 도서관의 사서가 「레인보우 딸기의 전설」 다섯 권을 잃어버렸다. 서고 높은 층 · 사다리 위 · 숨은 구석에서 은은히 빛나는 책을 찾아 읽고 사서에게 돌려주자. 순서는 상관없다.",
                itemId = "legend_book", itemName = "전설의 책", itemCount = 5, rewardExp = 1800, rewardGold = 800, rewardItems = new[] { ("rainbow_clue", 1), ("potion_blue", 2) },
            });
            Add(new QuestDef
            {
                id = WhaleRelease, title = "바다로 돌아가는 길", giver = "간수 하프",
                summary = "황제오리는 붙잡힌 고래들이 바다로 돌아가야 동맹을 맺겠다고 했다. 도서관에서 얻은 레인보우 딸기의 단서를 여왕에게 보여 주고 마음을 돌려, 고래 석방 명령서를 지하 노역장의 간수에게 전하자.",
                itemId = "release_order", itemName = "고래 석방 명령서", itemCount = 1, rewardExp = 2200, rewardGold = 900, rewardItems = new[] { ("potion_red", 2), ("shard_star", 3) },
            });
            Add(new QuestDef
            {
                id = FrostKey, title = "서릿발의 반란", giver = "하프물범 여왕",
                summary = "여왕의 허락으로 감방이 열리자, 고래 석방에 반대한 서릿발 장군의 반란 하프들이 노역장으로 들이닥쳤다! 탈출한 고래들 편에 서서 반란군을 막고(고래가 3마리 이하로 줄면 실패), 알현실까지 쳐들어온 서릿발 장군을 꺾어 장군의 서릿발 열쇠를 여왕에게 바치자.",
                itemId = "frost_key", itemName = "서릿발 열쇠", itemCount = 1, rewardExp = 3400, rewardGold = 1500, rewardItems = new[] { ("potion_red", 3), ("potion_blue", 2), ("frost_shard", 2) },
            });
            Add(new QuestDef
            {
                id = TriplePact, title = "세 나라의 약속", giver = "하프물범 여왕",
                summary = "고래들이 바다로 돌아갔다. 천상국의 황제오리 콰과광에게 이 소식을 전하고, 고래국 · 천상국 · 하프프 세 나라의 동맹 서약서를 받아 여왕에게 돌아가자.",
                itemId = "alliance_pact", itemName = "삼국 동맹 서약서", itemCount = 1, rewardExp = 4200, rewardGold = 2000, rewardItems = new[] { ("potion_red", 3), ("potion_blue", 3), ("trident_shard", 1), ("thunder_crystal", 4) },
            });
            Log.Changed += (_, __) => Updated?.Invoke();
        }
        static void Add(QuestDef q) => defs[q.id] = q;
        public static QuestDef Get(string id) => id != null && defs.TryGetValue(id, out var q) ? q : null;

        public static Inventory Bag
        {
            get { var gm = GameManager.Instance; if (gm == null || gm.player == null) return null; return gm.player.TryGetComponent<Inventory>(out var inv) ? inv : null; }
        }
        public static int Have(QuestDef q) { var b = Bag; return q == null || b == null || string.IsNullOrEmpty(q.itemId) ? 0 : b.Count(q.itemId); }
        public static bool CanTurnIn(QuestDef q) => q != null && Log.IsActive(q.id) && QuestText.Enough(Have(q), q.itemCount);
        public static string ProgressLine(QuestDef q) => q == null ? "" : QuestText.Progress(q.itemName, Have(q), q.itemCount);

        public static bool Accept(QuestDef q)
        {
            if (q == null || !Log.Accept(q.id)) return false;
            Announce?.Invoke("퀘스트 수락", q.title); return true;
        }

        /// <summary>물건 건네기 → 완료 → 보상(경험치·금화·아이템).</summary>
        public static bool TurnIn(QuestDef q)
        {
            if (!CanTurnIn(q)) return false; var bag = Bag;
            if (bag != null && q.itemCount > 0 && !bag.Remove(q.itemId, q.itemCount)) return false;
            Log.Complete(q.id);
            var gm = GameManager.Instance;
            if (q.rewardExp > 0 && gm != null && gm.player != null && gm.player.TryGetComponent<Experience>(out var xp)) xp.Gain(q.rewardExp);
            if (bag != null)
            {
                if (q.rewardGold > 0) bag.AddGold(q.rewardGold);
                foreach (var (rid, n) in q.rewardItems)
                {   // 가방이 가득 차면 남은 보상은 발밑에 떨어뜨림(예전엔 그냥 사라짐)
                    int left = bag.Add(rid, n);
                    if (left > 0) ItemPickup.Spawn(rid, left, bag.transform.position + bag.transform.forward * 0.8f + Vector3.up * 0.4f, 2f);
                }
            }
            Announce?.Invoke("퀘스트 완료", q.title); return true;
        }

        /// <summary>추적 HUD 줄들: (제목, 진행 글자, 다 모았나).</summary>
        public static List<(string title, string progress, bool ready)> Tracker()
        {
            var l = new List<(string, string, bool)>();
            if (RebellionBattle.TrackerLine(out var rb)) l.Add(("⚔ 서릿발의 반란", rb, false));   // 난전 진행(고래 · 반란군 수)
            foreach (var id in Log.Active()) { var q = Get(id); if (q == null) continue; bool ready = CanTurnIn(q); l.Add((q.title, ready ? $"{q.giver}에게 돌아가자  ({ProgressLine(q)})" : ProgressLine(q), ready)); }
            Hunts.AddTrackerLines(l);   // 토벌 퀘스트
            return l;
        }

        public static void Refresh() => Updated?.Invoke();
        /// <summary>큰 알림 띄우기(토벌 퀘스트 등 다른 곳에서).</summary>
        public static void AnnounceNow(string kind, string title) => Announce?.Invoke(kind, title);
        public static string[] Export() => Log.Export();
        public static void Import(string[] entries) { Log.Import(entries); Updated?.Invoke(); }
        public static void NewGame() { Log.Clear(); Updated?.Invoke(); }
    }
}
