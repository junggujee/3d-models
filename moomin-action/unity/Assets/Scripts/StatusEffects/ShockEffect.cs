using System;

namespace MoominAction
{
    /// <summary>
    /// 감전(황제오리 기술 — 사용자 지정): 이 캐릭터가 <b>스킬을 쓰려 할 때</b> 강도 × 10%(최대 60%) 확률로 감전 →
    /// 짧게 경직되고 그 스킬은 실패(에너지·정신력은 쓰지 않지만 재사용 대기는 절반 걸림). 성공이든 실패든 스킬을 시도할 때마다 횟수 -1.
    /// Unity 에 의존하지 않는 순수 C#(tools/status_tests 에서 검증) — 확률 판정은 밖에서 넘겨 준 0~1 난수로.
    /// </summary>
    public class ShockEffect : StatusEffect
    {
        public override StatusType Type => StatusType.Shock;
        public const float ChancePerPotency = 0.1f, MaxChance = 0.6f, StunSeconds = 1.2f, CooldownShare = 0.5f;
        /// <summary>지금 스킬을 쓰면 감전될 확률(0~0.6).</summary>
        public float Chance => Active ? Math.Min(MaxChance, ChancePerPotency * Potency) : 0f;
        /// <summary>스킬 시도 1회: roll(0~1) &lt; 확률이면 감전(true). 활성이면 횟수 -1.</summary>
        public bool OnSkillAttempt(double roll)
        {
            if (!Active) return false;
            bool shocked = roll < Chance; Consume(); return shocked;
        }
    }
}
