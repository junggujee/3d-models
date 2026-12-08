using System;
using System.Collections.Generic;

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
        // ── "오"번"리"개"오"공"리"격: 먹구름 아래 낙뢰 줄기 세 번 — 십자(+) → 대각선(×) → 오각별(☆)
        public const float PatternReach = 8.4f, PatternWidth = 2.2f, PatternStarRadius = 7.2f, PatternBoltSpacing = 1.8f;
        /// <summary>낙뢰 줄기(선분) 목록 — 황제 기준 로컬(x 오른쪽, z 앞). wave 0 십자 · 1 대각선 · 2 오각별 다섯 변.</summary>
        public static List<(float ax, float az, float bx, float bz)> Pattern(int wave)
        {
            var list = new List<(float, float, float, float)>();
            if (wave < 2)
            {
                double off = wave == 0 ? 0 : Math.PI / 4;
                for (int k = 0; k < 4; k++) { double a = off + k * Math.PI / 2; list.Add((0f, 0f, (float)(Math.Sin(a) * PatternReach), (float)(Math.Cos(a) * PatternReach))); }
                return list;
            }
            for (int k = 0; k < 5; k++)
            {
                var (ax, az) = StarVertex(k); var (bx, bz) = StarVertex(k + 2); list.Add((ax, az, bx, bz));
            }
            return list;
        }
        /// <summary>오각별 꼭짓점 k(0 = 정면).</summary>
        public static (float x, float z) StarVertex(int k)
        {
            double a = 2 * Math.PI * (k % 5) / 5; return ((float)(Math.Sin(a) * PatternStarRadius), (float)(Math.Cos(a) * PatternStarRadius));
        }
        /// <summary>점 (px, pz) 에서 선분까지 거리.</summary>
        public static float DistToSegment(float px, float pz, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz; float t = l2 > 1e-6f ? ((px - ax) * dx + (pz - az) * dz) / l2 : 0f;
            t = t < 0 ? 0 : t > 1 ? 1 : t; float qx = ax + dx * t - px, qz = az + dz * t - pz; return (float)Math.Sqrt(qx * qx + qz * qz);
        }
        /// <summary>이번 줄기 무리에 맞는가(어느 선분이든 폭의 절반 안).</summary>
        public static bool InPattern(int wave, float px, float pz)
        {
            foreach (var s in Pattern(wave)) if (DistToSegment(px, pz, s.ax, s.az, s.bx, s.bz) <= PatternWidth * 0.5f) return true;
            return false;
        }

        // ── 끼룩으로 얼룩진 주댕이, 응당 마땅한 천벌을 내리노니라!: 반드시 합(파란 코인) — 지면 체력이 꼭 1 남음
        public const float KirukCooldown = 30f, KirukFirstAt = 14f, KirukRange = 7f, KirukWindow = 1.8f;
        public const int KirukBolts = 7; public const float KirukBoltShare = 0.55f;
        /// <summary>천벌 컷신 피해 나누기: 체력 hp 를 1 만 남기도록 — 벼락 bolts 번이 share 만큼 나눠 깎고, 마지막 삼지창이 나머지(남은 체력 - 1).</summary>
        public static float KirukBoltDamage(float hp, int bolts, float share) => hp <= 1f || bolts <= 0 ? 0f : (hp - 1f) * share / bolts;
        public static float KirukFinalDamage(float hpNow) => hpNow > 1f ? hpNow - 1f : 0f;

        public static string Gauge(int g) => new string('●', Math.Max(0, Math.Min(MaxStorm, g))) + new string('○', MaxStorm - Math.Max(0, Math.Min(MaxStorm, g)));
    }
}
