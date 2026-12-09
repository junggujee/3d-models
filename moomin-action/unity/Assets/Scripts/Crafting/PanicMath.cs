using System;

namespace MoominAction
{
    /// <summary>
    /// 정신력 패닉 규칙(2026-12, 사용자 지정 — 민미 전용). 순수 C# — status_tests.
    ///  · 기본 공격은 정신력과 관계없이 항상 사용. 스킬은 정신력이 모자라도 사용 가능하되 소모는 그대로(빚).
    ///  · 정신력 0 미만 = <b>패닉</b>: 앞면 확률은 원래대로 정신력에 따라 떨어지고(CoinMath), 앞면 코인 위력 감소 -1~-9: 0 · -10~-19: -1 · -20~-29: -2.
    ///  · -10 이하 = <b>떨어진 의욕</b>(붉은 아래 화살표가 민미 주변에서 가라앉는 연출).
    ///  · -30 에 닿으면 <b>몸부림</b> 5초(이동·공격·회피·방어 불가, 맞을 수 있음) → 정신력 0 으로 회복.
    ///  · 합 승리: 그 스킬에 쓴 정신력보다 많이 돌아옴(기본 +5 + 소모량).
    ///  · 행운의 고래반지: 스킬(기본 공격 제외)을 맞히면 피해에 비례해 조금 회복.
    /// </summary>
    public static class PanicMath
    {
        public const int DemoralizedAt = -10, BreakdownAt = -30; public const float BreakdownSeconds = 5f;
        public static bool Panic(int sanity) => sanity < 0;
        public static bool Demoralized(int sanity) => sanity <= DemoralizedAt;
        public static bool Breakdown(int sanity) => sanity <= BreakdownAt;
        /// <summary>앞면 코인 위력 보정(0 · -1 · -2).</summary>
        public static int CoinPenalty(int sanity) => sanity <= -20 ? -2 : sanity <= -10 ? -1 : 0;
        /// <summary>합 승리 정신력: 기본 + 그 스킬의 정신력 소모(소모보다 항상 많이).</summary>
        public static int ClashWinGain(int baseGain, int skillSanityCost) => baseGain + Math.Max(0, skillSanityCost);
        /// <summary>스킬을 쓸 수 있나: 빚 허용(민미)이면 정신력과 무관, 아니면 소모 0 인 기술(기본 공격)은 항상, 그 밖엔 정신력 ≥ 소모.</summary>
        public static bool CanAfford(int sanity, int cost, bool allowDebt) => allowDebt || cost <= 0 || sanity >= cost;

        public const string RingId = "lucky_whale_ring";
        public const float RingDamagePerPoint = 15f; public const int RingMaxPerHit = 4;
        /// <summary>행운의 고래반지: 피해 15 당 정신력 1(최소 1, 한 번에 최대 4).</summary>
        public static int RingSanity(float damage) => damage <= 0f ? 0 : Math.Min(RingMaxPerHit, Math.Max(1, (int)(damage / RingDamagePerPoint)));
    }
}
