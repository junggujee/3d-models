using System;

namespace MoominAction
{
    /// <summary>
    /// 서릿발의 반란 — 고래 석방에 반대한 반란 하프와 탈출한 고래들의 난전 규칙(순수 C#, status_tests).
    ///  · 1막 노역장: 반란군 선봉 6 + 증원 2 · 2막 알현실: 본대 5 + 증원 3 → 증원이 끝나면 서릿발 장군 등장
    ///  · 증원은 살아 있는 반란군이 ReinforceAt 이하가 되면 한 번에
    ///  · 고래 20마리로 시작, 살아 있는 고래가 LoseAt 이하 = 패배(그 막을 다시)
    ///  · 아군(고래 · 간수 · 근위병) 체력·박치기는 레벨 비례, 반란군이 고를 상대(민미를 조금 더 · 장군은 훨씬 더), 광역 기술은 아군에게 약하게
    /// </summary>
    public static class RebellionMath
    {
        public const int WhaleTotal = 20, LoseAt = 3, ReinforceAt = 2, RetryFloor = 12, GuardCount = 3;
        public static readonly int[] FirstWave = { 6, 5 }, Reinforce = { 2, 3 };
        /// <summary>막(0 = 노역장, 1 = 알현실)의 반란 병사 수 합계.</summary>
        public static int RebelsInAct(int act) => FirstWave[Clamp(act)] + Reinforce[Clamp(act)];
        /// <summary>두 막 합계(고래 20 vs 반란 16).</summary>
        public static int RebelsTotal => RebelsInAct(0) + RebelsInAct(1);
        public static bool Lost(int whalesAlive) => whalesAlive <= LoseAt;
        /// <summary>증원을 부를 때인가(아직 안 불렀고 살아 있는 반란군이 ReinforceAt 이하).</summary>
        public static bool ShouldReinforce(int rebelsAlive, bool reinforced) => !reinforced && rebelsAlive <= ReinforceAt;
        /// <summary>장군이 나설 때인가(2막 · 증원이 끝났고 아직 안 나왔음).</summary>
        public static bool GeneralArrives(int act, bool reinforced, bool generalOut) => act == 1 && reinforced && !generalOut;
        /// <summary>막을 이겼는가: 1막 = 증원까지 모두 쓰러뜨림, 2막 = 장군을 꺾음(남은 병사는 항복).</summary>
        public static bool ActWon(int act, bool reinforced, int rebelsAlive, bool generalDown) => act == 0 ? reinforced && rebelsAlive == 0 : generalDown;
        /// <summary>다시 할 때 고래 수: 1막 = 20, 2막 = 2막 시작 때 수(적어도 RetryFloor — 너무 적으면 바로 지므로).</summary>
        public static int RetryWhales(int act, int whalesAtActStart) => act == 0 ? WhaleTotal : Math.Min(WhaleTotal, Math.Max(whalesAtActStart, RetryFloor));

        public enum Ally { Dolphin, Jailer, Guard }
        /// <summary>반란 병사 레벨 = 민미 레벨(최소 8).</summary>
        public static int RebelLevel(int playerLevel) => Math.Max(8, playerLevel);
        /// <summary>아군 체력 = 기본 × 반란군 공격력 비율(레벨이 올라도 같은 수의 찌르기를 버팀 — 시뮬레이션 tools/rebellion_sim 으로 맞춤).</summary>
        public static float AllyHealth(Ally a, int playerLevel) => AllyBaseHealth(a) * (10f + LevelMath.EnemyAttackBonus(RebelLevel(playerLevel))) / 10f;
        /// <summary>아군 박치기 피해 = 기본 × 반란군 체력 비율(레벨이 올라도 같은 수의 박치기로 쓰러뜨림).</summary>
        public static float AllyDamage(Ally a, int playerLevel) => AllyBaseDamage(a) * LevelMath.EnemyHealthScale(RebelLevel(playerLevel));
        public static float AllyBaseHealth(Ally a) => a switch { Ally.Dolphin => 18f, Ally.Jailer => 120f, _ => 105f };
        public static float AllyBaseDamage(Ally a) => a switch { Ally.Dolphin => 4.2f, _ => 6.3f };
        public static float AllyInterval(Ally a) => a switch { Ally.Dolphin => 2.2f, Ally.Jailer => 1.8f, _ => 1.8f };
        /// <summary>반란군이 상대를 고르는 점수(작을수록 먼저): 거리 × (민미면 0.8). 장군은 민미를 훨씬 더 노림(× 0.35 — 보스 결투는 민미 몫).</summary>
        public static float TargetScore(float distance, bool isPlayer, bool general = false) => distance * (isPlayer ? (general ? GeneralPlayerBias : 0.8f) : 1f);
        public const float GeneralPlayerBias = 0.35f;
        /// <summary>광역 기술이 아군(고래 · 간수 · 근위병)에게 주는 피해 배율 — 뭉친 고래 떼가 내려찍기 한 번에 사라지지 않게(시뮬레이션 tools/rebellion_sim).</summary>
        public const float AllyAreaTaken = 0.35f;
        /// <summary>아군 박치기의 경직 게이지 = 피해 × 이 값(반란군은 박치기에 움찔하지 않음 — 피해만).</summary>
        public const float AllyStaggerRatio = 0.4f;
        /// <summary>아군이 이 상대를 노리는가: 장군은 노리지 않음(병사만 · 병사가 없으면 물러서서 응원).</summary>
        public static bool AllyTargets(bool isGeneral) => !isGeneral;
        /// <summary>HUD 줄: "고래 14/20 · 반란군 5".</summary>
        // ── 승리 뒤 바다로 돌려보내기(World/WhaleSeaRelease) — 선착장 다리 끝에서 고래 떼가 통통 뛰어 바다로
        /// <summary>바다로 뛰어드는 고래 수(감방에 갇혀 있던 고래족 전부 — 노역장 20 은 그 일부).</summary>
        public const int ReleaseCount = 60;
        /// <summary>다리 끝에서 바다로 뛰는 높이: t 0→1 동안 from → to 직선 + 가운데에서 peak 만큼 더 높은 포물선.</summary>
        public static float LeapHeight(float t, float from, float to, float peak) { t = Math.Clamp(t, 0f, 1f); return from + (to - from) * t + 4f * peak * t * (1f - t); }
        /// <summary>LeapHeight 의 기울기(t 당 높이 변화) — 몸을 날아가는 방향으로 숙이는 데 씀.</summary>
        public static float LeapSlope(float t, float from, float to, float peak) { t = Math.Clamp(t, 0f, 1f); return (to - from) + 4f * peak * (1f - 2f * t); }
        public static string Tracker(int whales, int rebels) => $"고래 {whales}/{WhaleTotal} · 반란군 {rebels}";
        static int Clamp(int act) => act <= 0 ? 0 : 1;
    }

    public enum RebelEvent { None, Reinforce, GeneralArrives, ActWon, Lost }

    /// <summary>
    /// 난전 한 막의 흐름(순수 C#) — World/RebellionBattle 이 매 프레임 Step 을 부르고, 나온 사건대로 증원·장군·막 전환·패배를 연출.
    /// Pending = 알렸지만 아직 전장에 안 나온 반란군 수(첫 무리 · 증원이 걸어 들어오는 동안은 "살아 있는 반란군 0" 을 전멸로 보지 않음).
    /// </summary>
    public sealed class RebellionFlow
    {
        public int Act { get; private set; }
        public int WhalesAtActStart { get; private set; }
        public int Pending { get; private set; }
        public bool Reinforced { get; private set; }
        public bool GeneralOut { get; private set; }
        public bool GeneralDown { get; private set; }
        public bool Over { get; private set; }
        public void StartAct(int act, int whales)
        {
            Act = act <= 0 ? 0 : 1; WhalesAtActStart = whales; Pending = RebellionMath.FirstWave[Act];
            Reinforced = GeneralOut = GeneralDown = Over = false;
        }
        /// <summary>반란 병사 하나가 전장에 나옴.</summary>
        public void Spawned() { if (Pending > 0) Pending--; }
        /// <summary>장군이 쓰러짐(프리팹이 없어 못 나와도 이것으로 막을 끝냄).</summary>
        public void GeneralDefeated() { GeneralDown = true; }
        public RebelEvent Step(int whalesAlive, int rebelsAlive)
        {
            if (Over) return RebelEvent.None;
            if (RebellionMath.Lost(whalesAlive)) { Over = true; return RebelEvent.Lost; }
            if (Pending > 0) return RebelEvent.None;
            if (RebellionMath.ShouldReinforce(rebelsAlive, Reinforced)) { Reinforced = true; Pending = RebellionMath.Reinforce[Act]; return RebelEvent.Reinforce; }
            if (RebellionMath.GeneralArrives(Act, Reinforced, GeneralOut)) { GeneralOut = true; return RebelEvent.GeneralArrives; }
            if (RebellionMath.ActWon(Act, Reinforced, rebelsAlive, GeneralDown)) { Over = true; return RebelEvent.ActWon; }
            return RebelEvent.None;
        }
        /// <summary>다시 할 때 고래 수(RebellionMath.RetryWhales).</summary>
        public int RetryWhales => RebellionMath.RetryWhales(Act, WhalesAtActStart);
    }
}
