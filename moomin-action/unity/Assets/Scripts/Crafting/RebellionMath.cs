namespace MoominAction
{
    /// <summary>
    /// 서릿발의 반란 — 고래 석방에 반대한 반란 하프와 탈출한 고래들의 난전 규칙(순수 C#, status_tests).
    ///  · 1막 노역장: 반란군 선봉 6 + 증원 2 · 2막 알현실: 본대 5 + 증원 3 → 증원이 끝나면 서릿발 장군 등장
    ///  · 증원은 살아 있는 반란군이 ReinforceAt 이하가 되면 한 번에
    ///  · 고래 20마리로 시작, 살아 있는 고래가 LoseAt 이하 = 패배(그 막을 다시)
    ///  · 아군(고래 · 간수 · 근위병) 공격력·간격, 반란군이 고를 상대(민미를 조금 더 노림)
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
        public static int RetryWhales(int act, int whalesAtActStart) => act == 0 ? WhaleTotal : System.Math.Min(WhaleTotal, System.Math.Max(whalesAtActStart, RetryFloor));

        public enum Ally { Dolphin, Jailer, Guard }
        public static float AllyDamage(Ally a) => a switch { Ally.Dolphin => 6f, Ally.Jailer => 9f, _ => 9f };
        public static float AllyInterval(Ally a) => a switch { Ally.Dolphin => 2.2f, Ally.Jailer => 1.8f, _ => 1.8f };
        public static float AllyHealth(Ally a) => a switch { Ally.Dolphin => 60f, Ally.Jailer => 160f, _ => 140f };
        /// <summary>반란군이 상대를 고르는 점수(작을수록 먼저): 거리 × (민미면 0.8).</summary>
        public static float TargetScore(float distance, bool isPlayer) => distance * (isPlayer ? 0.8f : 1f);
        /// <summary>HUD 줄: "고래 14/20 · 반란군 5".</summary>
        public static string Tracker(int whales, int rebels) => $"고래 {whales}/{WhaleTotal} · 반란군 {rebels}";
        static int Clamp(int act) => act <= 0 ? 0 : 1;
    }
}
