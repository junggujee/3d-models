namespace MoominAction
{
    /// <summary>서릿발 장군의 얼음 갑옷이 바뀌는 사건.</summary>
    public enum FrostEvent { ClashLose, Staggered, Regen, Shout }

    /// <summary>
    /// 서릿발 장군(구래성 광산 감독관 · 고래 석방 반대파 보스) 전투 규칙 — 순수 C#(tools/status_tests 로 검증). World/FrostGeneral 이 씀.
    ///  · 얼음 갑옷 0~3겹: 겹마다 받는 피해 -15%(3겹 = 55%만 받음). 합에서 지면 -1 · 경직이 깨지면 모두 깨짐 · 14초마다 +1(2단계는 10초) · 한파 호령 = 3겹으로.
    ///  · 냉기(민미) 0~5: 장군 기술이 맞을 때마다(기술마다 한 번) +1, 고드름 비는 +2. 5가 되면 꽁꽁 얼어 1.6초 경직 → 0. 6초 동안 안 맞으면 1씩 녹음.
    ///  · 갑옷이 깨질수록 고드름 투척 수가 늘어남(3 + 깨진 겹 수) — 화가 나서.
    ///  · 체력 50% → 2단계(한파 호령 · 눈보라 휘몰이 추가) · 25% → 필살기 만년설 감옥(한 번).
    /// </summary>
    public static class FrostGeneralMath
    {
        public const int MaxArmor = 3, MaxChill = 5, IcicleRainChill = 2;
        public const float ArmorCut = 0.15f, RegenSeconds = 14f, RegenSecondsPhase2 = 10f, Phase2At = 0.5f, GlacierAt = 0.25f, FreezeSeconds = 1.6f, ChillMeltSeconds = 6f;
        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Armor(int a, FrostEvent e) => Clamp(e switch { FrostEvent.ClashLose => a - 1, FrostEvent.Staggered => 0, FrostEvent.Regen => a + 1, FrostEvent.Shout => MaxArmor, _ => a }, 0, MaxArmor);
        /// <summary>얼음 갑옷 겹 수에 따른 받는 피해 배율.</summary>
        public static float DamageFactor(int a) => 1f - ArmorCut * Clamp(a, 0, MaxArmor);
        public static float RegenInterval(bool phase2) => phase2 ? RegenSecondsPhase2 : RegenSeconds;
        public static int Chill(int c, int add) => Clamp(c + add, 0, MaxChill);
        public static bool Frozen(int c) => c >= MaxChill;
        public static int Melt(int c) => Clamp(c - 1, 0, MaxChill);
        public static int IcicleCount(int armor) => 3 + (MaxArmor - Clamp(armor, 0, MaxArmor));
        public static bool Phase2(float hp, float max) => max > 0f && hp <= max * Phase2At;
        public static bool GlacierReady(float hp, float max) => max > 0f && hp <= max * GlacierAt;
        public static string ArmorGauge(int a) { var s = ""; for (int i = 0; i < MaxArmor; i++) s += i < a ? "◆" : "◇"; return s; }
        public static string ChillGauge(int c) { var s = ""; for (int i = 0; i < MaxChill; i++) s += i < c ? "❄" : "·"; return s; }
    }
}
