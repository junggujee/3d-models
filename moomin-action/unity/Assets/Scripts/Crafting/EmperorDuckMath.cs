using System;

namespace MoominAction
{
    /// <summary>뇌운(雷雲) 게이지가 바뀌는 전투 사건.</summary>
    public enum StormEvent { PlayerShocked, Hit, ClashWin, ClashLose, Staggered }

    /// <summary>
    /// 천상국 황제오리(뇌황) 전투 규칙 — 순수 C#(tools/status_tests 에서 검증). 수치는 docs/EMPEROR_DUCK.md 와 같게.
    ///  · 뇌운 0~6: 민미가 감전으로 스킬 실패 +2 · 이번 기술 첫 적중 +1 · 합 승리 +1 · 합 패배 -1 · 황제 경직 → 0 (2단계에선 1 아래로 안 내려감)
    ///  · 뇌운 2개마다 최종 위력 +1 · 뇌운 4 이상이면 감전 부여 강도 +1 · 6 = 과충전(다음 기술 코인 +1 → 뇌운 2로)
    ///  · 50% 2단계 「폭풍의 황제」: 7초마다 민미 둘레에 낙뢰 3개(예고 1.1초 · 반경 2.2m · 감전 1/1)
    ///  · 25% 필살기 「천벌 — 뇌황의 심판」(한 번): 최종 위력 + (민미의 감전 강도, 최대 3) + 뇌운/2
    ///  · 「황제의 일갈」: 4m 안에서 민미가 휘두르면 홀로 막기(9초마다) → 완벽 방어면 반격(EMP_SCEPTER)
    /// </summary>
    public static class EmperorDuckMath
    {
        public const int MaxStorm = 6, OverchargeKeep = 2, Phase2Floor = 1;
        public const float Phase2At = 0.5f, JudgmentAt = 0.25f;
        public const float StrikeInterval = 7f, StrikeDelay = 1.1f, StrikeRadius = 2.2f, StrikeRing = 3.2f; public const int StrikeCount = 3;
        public const float GuardRange = 4f, GuardCooldown = 9f, GuardSeconds = 0.9f, BoltRange = 10f, BoltCooldown = 6f;
        public const int JudgmentShockCap = 3;

        public static int Storm(int g, StormEvent e, bool phase2)
        {
            int v = e switch
            {
                StormEvent.PlayerShocked => g + 2, StormEvent.Hit => g + 1, StormEvent.ClashWin => g + 1,
                StormEvent.ClashLose => g - 1, StormEvent.Staggered => 0, _ => g,
            };
            int floor = phase2 ? Phase2Floor : 0;
            return v < floor ? floor : v > MaxStorm ? MaxStorm : v;
        }
        /// <summary>뇌운 2개마다 최종 위력 +1.</summary>
        public static int FinalPowerBonus(int g) => Math.Max(0, g) / 2;
        /// <summary>뇌운 4 이상: 감전 부여 강도 +1.</summary>
        public static int ShockBonus(int g) => g >= 4 ? 1 : 0;
        public static bool Overcharged(int g) => g >= MaxStorm;
        /// <summary>천벌 — 뇌황의 심판: 민미의 감전 강도(최대 3) + 뇌운/2.</summary>
        public static int JudgmentBonus(int targetShockPotency, int g) => Math.Min(JudgmentShockCap, Math.Max(0, targetShockPotency)) + FinalPowerBonus(g);
        /// <summary>멀리 있으면 번개 깃 화살부터(10m 넘게, 쓸 수 있을 때).</summary>
        public static bool PreferBolt(float distance, bool boltReady) => boltReady && distance > BoltRange;
        /// <summary>낙뢰 k 번째 자리(민미 기준 x, z 오프셋): 하나는 민미 바로 위, 나머지는 둘레 원 위에 고르게(phase 로 돌림).</summary>
        public static (float x, float z) StrikeOffset(int k, int n, float phase)
        {
            if (k == 0) return (0f, 0f);
            double a = phase + 2 * Math.PI * (k - 1) / Math.Max(1, n - 1);
            return ((float)(Math.Cos(a) * StrikeRing), (float)(Math.Sin(a) * StrikeRing));
        }
        public static string Gauge(int g) => new string('●', Math.Max(0, Math.Min(MaxStorm, g))) + new string('○', MaxStorm - Math.Max(0, Math.Min(MaxStorm, g)));
    }
}
