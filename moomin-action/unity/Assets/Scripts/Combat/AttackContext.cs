using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 공격 하나(= 코인 하나)의 결과(명세 v2 4-2). 코인을 던지는 순간 만들어지고, 같은 공격의 피해·클래시 계산은 모두 이 값을 씀.
    /// hitTargets 로 한 공격에서 같은 대상에게 피해가 중복으로 들어가지 않게 함.
    /// </summary>
    public class AttackContext
    {
        /// <summary>공격 고유 번호 — 상태이상이 같은 공격에서 두 번 발동하지 않게 하는 키.</summary>
        public readonly int id = ++nextId; static int nextId;
        /// <summary>이 코인에 적용된 힘·위력 감소·마비.</summary>
        public CoinModifiers modifiers;
        public int power; public bool isHeads; public bool isResolved; public bool isHit;
        public SkillDefinition skill; public SkillExecutor owner; public int coinIndex;
        public bool clashed, cancelled; public float activeUntil;
        /// <summary>마지막으로 맞힌 대상과의 상성(+1 유리, -1 불리).</summary>
        public int affinity;
        /// <summary>레벨 차이로 더해진 코인 위력(LevelMath.CoinBonus) — 화면 표시용.</summary>
        public int levelBonus;
        /// <summary>패닉 보정(정신력 -10 부터 -1, -20 부터 -2 — 민미). 앞면 코인 위력에 더함.</summary>
        public int panicPenalty;
        public readonly HashSet<CharacterStats> hitTargets = new();

        public AttackContext(int power, bool isHeads) { this.power = power; this.isHeads = isHeads; isResolved = true; }
        /// <summary>히트박스가 열려 있는가(클래시는 양쪽이 모두 열려 있을 때만).</summary>
        public bool HitboxOpen => isResolved && !cancelled && Time.time <= activeUntil;
    }
}
