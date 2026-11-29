namespace MoominAction
{
    /// <summary>수군 북소리(기세)가 오르내리는 사건.</summary>
    public enum DrumEvent { ClashWin, ClashLose, Hit, Counter, Staggered }

    /// <summary>
    /// 고순신(거북선 보스) 전투 규칙 — 순수 C#(tools/status_tests 로 검증). World/GoSunsinBoss 가 씀.
    ///  · 수군 북소리(기세) 0~5: 합 승리 +1 · 기술이 민미에게 처음 적중 +1 · 거북선 반격 성공 +2 · 합 패배 -1 · 경직이 깨지면 0. 2단계(체력 50%↓)에선 2 아래로 안 내려감.
    ///  · 북소리 2개마다 모든 코인 최종 위력 +1(0·0·1·1·2·2) — 합 위력에도 들어감.
    ///  · 북소리 5 = 총공격: 다음 기술 코인 +1, 북소리는 2로.
    ///  · 필사즉생: 쌓인 북소리를 모두 써서 최종 위력 +2×북소리.
    ///  · 학익 베기로 합에서 이기면 코인 +2(학익진을 펼침).
    ///  · 거리 운용: 민미가 9m 넘게 떨어져 있으면 각궁(편전 세 발 · 화살비)을 먼저 · 4m 안에서 휘두르면 거북진(막기, 8초마다) → 완벽 방어면 거북선 반격.
    /// </summary>
    public static class GoSunsinMath
    {
        public const int MaxDrum = 5, Phase2Floor = 2, VolleyKeep = 2, CraneClashBonusCoins = 2;
        public const float BowRange = 9f, CounterRange = 4f, CounterCooldown = 8f, CounterGuard = 1.0f, BowCooldown = 3f, Phase2At = 0.5f, ResolveAt = 0.25f;
        public static int Drum(int d, DrumEvent e, bool phase2)
        {
            int n = e switch { DrumEvent.ClashWin => d + 1, DrumEvent.Hit => d + 1, DrumEvent.Counter => d + 2, DrumEvent.ClashLose => d - 1, DrumEvent.Staggered => 0, _ => d };
            int floor = phase2 && e != DrumEvent.Staggered ? Phase2Floor : 0;
            return n < floor ? floor : n > MaxDrum ? MaxDrum : n;
        }
        /// <summary>북소리에 따른 최종 위력 보너스(코인마다).</summary>
        public static int FinalPowerBonus(int d) => (d < 0 ? 0 : d) / 2;
        public static bool Volley(int d) => d >= MaxDrum;
        public static int ResolveBonus(int d) => 2 * (d < 0 ? 0 : d);
        /// <summary>코인 하나의 합 위력 범위(뒷면 = 기본 · 앞면 = 기본 + 코인 위력) + 보너스.</summary>
        public static int MinPower(int basePower, int bonus) => basePower + bonus;
        public static int MaxPower(int basePower, int coinPower, int bonus) => basePower + coinPower + bonus;
        public static bool PreferBow(float dist, bool bowReady) => bowReady && dist > BowRange;
        public static string Gauge(int d) { var s = ""; for (int i = 0; i < MaxDrum; i++) s += i < d ? "●" : "○"; return s; }
    }
}
