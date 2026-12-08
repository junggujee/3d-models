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
            for (int k = 0; k < 5; k++) { var (vx, vz) = StarVertex(k); list.Add((0f, 0f, vx, vz)); }   // 별: 가운데서 꼭짓점으로 뻗는 갈래 5(다방향)
            return list;
        }
        // ── 단계(코인) = 삼지창 동작 하나: 0 내려찍기 → 십자 · 1 옆으로 휘두르기 → 대각선 · 2 높이 들어 크게 → 별(덤 코인도 별)
        public const int OriStages = 3;
        /// <summary>대각선 줄기가 휘두르는 방향을 따라 차례로 떨어지는 간격(초).</summary>
        public const float OriDiagStep = 0.13f;
        /// <summary>코인 번호 → 단계(0 십자 · 1 대각선 · 2 별, 그 뒤는 별).</summary>
        public static int OriStage(int coinIndex) => coinIndex < 0 ? 0 : coinIndex >= OriStages ? OriStages - 1 : coinIndex;
        /// <summary>Pattern(stage) 의 줄기마다 땅에 닿는 시각(코인 판정 순간 기준, 초). 십자·별 = 모두 동시 0,
        /// 대각선 = 오른쪽 앞(줄기 0) → 왼쪽 앞(3) → 왼쪽 뒤(2) → 오른쪽 뒤(1) 순서(삼지창을 오른쪽에서 왼쪽으로 휘두른 방향).</summary>
        public static float[] OriSegmentDelays(int stage)
        {
            int n = Pattern(stage).Count; var d = new float[n];
            if (stage == 1) { int[] order = { 0, 3, 2, 1 }; for (int i = 0; i < order.Length && i < n; i++) d[order[i]] = i * OriDiagStep; }
            return d;
        }
        /// <summary>단계가 끝나기까지(마지막 줄기가 닿는 시각).</summary>
        public static float OriStageSpan(int stage) { float m = 0f; foreach (var x in OriSegmentDelays(stage)) if (x > m) m = x; return m; }
        /// <summary>줄기 seg 하나 위인가(폭의 절반 안).</summary>
        public static bool InSegment(int stage, int seg, float px, float pz)
        {
            var list = Pattern(stage); if (seg < 0 || seg >= list.Count) return false; var s = list[seg];
            return DistToSegment(px, pz, s.ax, s.az, s.bx, s.bz) <= PatternWidth * 0.5f;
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

        // ── 끼룩으로 얼룩진 주둥이, 응당 마땅한 천벌을 내리노니라!: 반드시 합(파란 코인) — 지면 체력이 꼭 1 남음
        public const float KirukCooldown = 30f, KirukFirstAt = 14f, KirukRange = 7f, KirukWindow = 1.8f;
        public const int KirukBolts = 7; public const float KirukBoltShare = 0.55f;
        /// <summary>천벌 컷신 피해 나누기: 체력 hp 를 1 만 남기도록 — 벼락 bolts 번이 share 만큼 나눠 깎고, 마지막 삼지창이 나머지(남은 체력 - 1).</summary>
        public static float KirukBoltDamage(float hp, int bolts, float share) => hp <= 1f || bolts <= 0 ? 0f : (hp - 1f) * share / bolts;
        public static float KirukFinalDamage(float hpNow) => hpNow > 1f ? hpNow - 1f : 0f;
        /// <summary>강제 합: 창이 닫히기 KirukForceLead 초 전에 민미가 저절로 휘두름, KirukForceGrace 초 안에 코인이 안 나오면 합 기권(패배).</summary>
        public const float KirukForceLead = 0.6f, KirukForceGrace = 1.4f;

        /// <summary>천벌 컷신 타임라인(초, 사용자 명세): 먹구름 0~0.8 · 부리 0.8~1.5 · 연속 낙뢰 1.5~5.5 · 구름 걷힘·햇빛 5.5~6.5 · 황제 강림 6.5~8.0 · 삼지창 8.0~9.0 · 그 뒤 경직·복귀.</summary>
        public const float KJCloud = 0f, KJBeak = 0.8f, KJBolts = 1.5f, KJSun = 5.5f, KJDescend = 6.5f, KJStrike = 8.0f, KJEnd = 9.0f, KJStagger = 1.0f;
        /// <summary>부리가 내리꽂히는 순간(구름에서 천천히 나오다가 마지막에 쾅).</summary>
        public const float KJBeakImpact = 1.3f;
        /// <summary>삼지창이 꿰뚫는 순간.</summary>
        public const float KJStrikeImpact = 8.35f;
        /// <summary>최소 간격(낙뢰가 겹치지 않게).</summary>
        public const float KirukMinGap = 0.28f;

        /// <summary>
        /// 낙뢰 n 번의 타격 시각(KJBolts..KJSun 안, 오름차순, 간격 ≥ KirukMinGap) — 고르게 나눈 뒤 seed 로 흔들어 박자를 불규칙하게(사용자 명세: 낙뢰마다 타이밍을 다르게).
        /// 마지막 두 줄기는 몰아치듯 가깝게.
        /// </summary>
        public static float[] KirukBoltTimes(int n, int seed)
        {
            n = Math.Max(0, n); var t = new float[n]; if (n == 0) return t;
            float span = KJSun - KJBolts - 0.25f, step = span / n; uint h = (uint)seed * 2654435761u + 12345u;
            for (int k = 0; k < n; k++)
            {
                h ^= h << 13; h ^= h >> 17; h ^= h << 5; float j = (h % 1000u) / 1000f - 0.5f;   // -0.5..0.5
                float squeeze = k >= n - 2 ? 0.55f : 1f;
                t[k] = KJBolts + 0.1f + step * (k + 0.5f) + j * step * 0.6f * squeeze;
            }
            if (n >= 2) t[n - 1] = Math.Min(KJSun - 0.15f, t[n - 2] + Math.Max(KirukMinGap, step * 0.55f));
            for (int k = 1; k < n; k++) if (t[k] < t[k - 1] + KirukMinGap) t[k] = t[k - 1] + KirukMinGap;
            float over = t[n - 1] - (KJSun - 0.1f);
            if (over > 0f) for (int k = 0; k < n; k++) t[k] -= over;
            if (t[0] < KJBolts) { float sh = KJBolts - t[0]; for (int k = 0; k < n; k++) t[k] += sh; }
            return t;
        }

        /// <summary>k 번째 낙뢰가 떨어지는 자리(민미 기준 x, z 미터) — 첫 줄기와 마지막 줄기는 정통으로(0,0), 나머지는 반경 0.5~1.4m 를 돌며(사용자 명세: 낙하 지점을 다르게).</summary>
        public static (float x, float z) KirukBoltOffset(int k, int n, int seed)
        {
            if (k <= 0 || k >= n - 1) return (0f, 0f);
            uint h = (uint)(seed * 7919 + k * 104729) ^ 0x9E3779B9u; h ^= h << 13; h ^= h >> 17; h ^= h << 5;
            float a = k * 2.399f + (h % 628u) / 100f, r = 0.5f + (h / 628u % 90u) / 100f;
            return ((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
        }

        public static string Gauge(int g) => new string('●', Math.Max(0, Math.Min(MaxStorm, g))) + new string('○', MaxStorm - Math.Max(0, Math.Min(MaxStorm, g)));
    }
    /// <summary>"오"번"리"개"오"공"리"격 — 같은 단계 안에서는 한 대상이 한 번만 맞음(십자·대각선·별은 서로 독립 판정).</summary>
    public class OriStageHits
    {
        readonly HashSet<(int stage, int target)> hit = new();
        /// <summary>처음이면 true(기록), 이 단계에서 이미 맞았으면 false.</summary>
        public bool TryHit(int stage, int targetId) => hit.Add((stage, targetId));
        public int Count => hit.Count;
        public void Clear() => hit.Clear();
    }
}
