namespace MoominAction
{
    /// <summary>
    /// 테스트용 치트 켜짐 상태(저장 안 됨 — 게임을 다시 켜면 모두 꺼짐). 켜는 곳은 UI/DebugPanel 하나(에디터·개발 빌드만).
    /// 피해 처리는 CharacterStats.TakeDamage / LoseHealth 맨 앞에서 Adjust 로.
    /// </summary>
    public static class DebugCheats
    {
        /// <summary>무적: 플레이어가 피해·상태이상 체력 손실을 받지 않음(경직·연출은 그대로).</summary>
        public static bool God;
        /// <summary>한 방: 적이 받는 피해 × DebugStageMath.OneHitMultiplier.</summary>
        public static bool OneHit;

        /// <summary>받는 피해 보정. isPlayer = 조작 중인 민미, isEnemy = 적 팀.</summary>
        public static float Adjust(float damage, bool isPlayer, bool isEnemy)
        {
            if (isPlayer && God) return 0f;
            if (isEnemy && OneHit) return damage * DebugStageMath.OneHitMultiplier;
            return damage;
        }
    }
}
