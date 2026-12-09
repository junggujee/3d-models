using System.Collections.Generic;

namespace MoominAction
{
    /// <summary>
    /// 테스트용 이야기 단계 건너뛰기(순수 C# — UnityEngine 없음, status_tests). UI/DebugPanel 이 씀(에디터·개발 빌드만).
    /// 단계는 누적: k 단계로 가면 0..k 단계의 done 이 모두 '완료', k 단계의 active 만 '진행 중', k 단계의 give 를 받음.
    /// 앞으로만 감(이미 완료한 기록을 되돌리지 않음) — 저장 데이터는 기록을 더하기만 하므로 이후 불러오기에도 안전.
    /// 아이디는 Story/Quests.cs · World/CastleGuard · EmperorDuck · LibrarianStory · GameManager · BetaEndingText 와 같아야 함(테스트가 확인).
    /// </summary>
    public static class DebugStageMath
    {
        public sealed class Stage
        {
            public string name, hint; public string[] done = new string[0], active = new string[0]; public (string id, int n)[] give = new (string, int)[0];
        }

        /// <summary>이 기록이 있는 세이브는 디버그 기능을 쓴 것(저장 파일에 남음 — 테스트 세이브 구분용).</summary>
        public const string UsedId = "debug_used";
        /// <summary>한 방 모드: 적이 받는 피해 배율(체력 기준 단계가 있는 보스도 연출이 너무 건너뛰지 않게 '즉사' 대신 배율).</summary>
        public const float OneHitMultiplier = 20f;

        public static readonly Stage[] Stages =
        {
            new Stage { name = "① 성문 앞", hint = "성문 맨두에게 꿀바른 땅콩빵을 바치기",
                done = new[] { "prologue_legend", "peanut_craving", "fisher_flounder", "grumpy_king" },
                give = new[] { ("honey_peanut_bread", 1), ("fishing_rod", 1) } },
            new Stage { name = "② 여왕의 등불", hint = "알현실 여왕에게 곰기름 2병",
                done = new[] { "castle_gate", "queen_met" }, active = new[] { "queen_lamps" },
                give = new[] { ("bear_oil", 2) } },
            new Stage { name = "③ 천상국 친서", hint = "열기구로 천상국 → 메인홀 황제오리에게 친서",
                done = new[] { "queen_lamps" }, active = new[] { "queen_letter" },
                give = new[] { ("queen_letter", 1) } },
            new Stage { name = "④ 전설의 책", hint = "도서관 사서에게 전설의 책 5권",
                done = new[] { "queen_letter", "emperor_met", "emperor_letter_read", "emperor_trial_won", "emperor_first_reward", "librarian_met" }, active = new[] { "legend_books" },
                give = new[] { ("legend_book", 5) } },
            new Stage { name = "⑤ 반란 직전", hint = "노역장 간수에게 석방 명령서 → 서릿발의 반란 시작",
                done = new[] { "legend_books" }, active = new[] { "whale_release" },
                give = new[] { ("release_order", 1) } },
            new Stage { name = "⑥ 열쇠 바치기", hint = "알현실 여왕에게 서릿발 열쇠 → 고래 방류 → 베타 엔딩",
                done = new[] { "whale_release", "frost_defeated" }, active = new[] { "frost_key" },
                give = new[] { ("frost_key", 1) } },
            new Stage { name = "⑦ 엔딩 뒤", hint = "황제에게 「세 나라의 약속」 · 민미 날개(V)",
                done = new[] { "frost_key", "whales_freed", "beta_clear" }, active = new[] { "triple_pact" },
                give = new[] { ("minmi_wings", 1) } },
        };

        /// <summary>기록을 k 단계 상태로(앞으로만). 바뀐 기록 수를 돌려줌. 받을 아이템은 give 에 채움(가진 것 확인은 호출하는 쪽).</summary>
        public static int Apply(QuestLog log, int k, List<(string id, int n)> give = null)
        {
            if (log == null || k < 0 || k >= Stages.Length) return 0;
            int changed = 0;
            for (int i = 0; i <= k; i++) foreach (var id in Stages[i].done) changed += Complete(log, id) ? 1 : 0;
            foreach (var id in Stages[k].active) if (log.Accept(id)) changed++;
            if (give != null) give.AddRange(Stages[k].give);
            return changed;
        }
        /// <summary>진행 중이든 시작 전이든 '완료'로.</summary>
        public static bool Complete(QuestLog log, string id)
        {
            if (log.IsDone(id)) return false;
            log.Accept(id); return log.Complete(id);
        }
        /// <summary>지금 기록이 몇 단계까지 와 있는가(마지막으로 done 이 모두 채워진 단계 + 1, 아무것도 없으면 -1 → 0 단계 전).</summary>
        public static int Reached(QuestLog log)
        {
            int r = -1;
            for (int i = 0; i < Stages.Length; i++)
            {
                bool all = true; foreach (var id in Stages[i].done) if (!log.IsDone(id)) { all = false; break; }
                if (!all) break; r = i;
            }
            return r;
        }
    }
}
