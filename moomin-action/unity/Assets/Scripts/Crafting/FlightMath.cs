using System;

namespace MoominAction
{
    /// <summary>
    /// 「민미 날개」 비행 규칙(Player/WingFlight 가 씀, 순수 C# — status_tests). 베타 클리어 보상.
    ///  · 속도: 보통 7 m/s · Shift 12 m/s(기력 초당 6) · 오르내리기 5 m/s · 내려앉기 7 m/s · 날아오를 때 2.2m 훌쩍
    ///  · 높이 제한: 발밑 땅(또는 바다) + 60m 까지(하늘 위 실내 · 천상국 섬까지 날아가지 못하게) · 바다 위에서는 수면 + 0.8m 아래로 안 내려감(내려앉기 중이면 물에 퐁당 → 헤엄)
    ///  · 날갯짓 각도: 날 때 10° ± 32°(움직일수록 빨리) · 땅에서는 살짝 접힌 채 숨쉬듯 -10° ± 4°
    /// </summary>
    public static class FlightMath
    {
        public const string WingsId = "minmi_wings";
        public const float Speed = 7f, FastSpeed = 12f, FastDrain = 6f, ClimbSpeed = 5f, LandSpeed = 7f, TakeoffLift = 2.2f, MaxAboveGround = 60f, MinAboveWater = 0.8f;

        /// <summary>날 수 있는 가장 높은 곳: 발밑 땅과 바다 중 높은 쪽 + 60m. 둘 다 없으면(NaN) 지금 높이 그대로 허용.</summary>
        public static float Ceiling(float groundY, float seaY, float y)
        {
            float b = float.NegativeInfinity;
            if (!float.IsNaN(groundY)) b = groundY; if (!float.IsNaN(seaY)) b = Math.Max(b, seaY);
            return float.IsNegativeInfinity(b) ? y : b + MaxAboveGround;
        }
        /// <summary>날 때 가장 낮은 곳(바다 위면 수면 + 0.8m · 땅 위는 땅이 막으니 제한 없음).</summary>
        public static float Floor(float groundY, float seaY)
        {
            if (float.IsNaN(seaY)) return float.NegativeInfinity;
            if (!float.IsNaN(groundY) && groundY > seaY) return float.NegativeInfinity;
            return seaY + MinAboveWater;
        }
        /// <summary>이번 프레임 위아래 속도를 높이 제한 안으로 자름.</summary>
        public static float ClampVertical(float y, float vy, float dt, float groundY, float seaY)
        {
            if (dt <= 0f) return 0f;
            float next = y + vy * dt, top = Ceiling(groundY, seaY, y), low = Floor(groundY, seaY);
            if (next > top) return Math.Min(vy, (top - y) / dt);
            if (next < low) return Math.Max(vy, (low - y) / dt);
            return vy;
        }
        /// <summary>날갯짓 각도(도, + = 날개 끝이 위로).</summary>
        public static float FlapAngle(float t, bool flying, float speed01)
        {
            speed01 = Math.Clamp(speed01, 0f, 1f);
            if (!flying) return -10f + 4f * (float)Math.Sin(t * Math.PI * 2 * 0.45);
            return 10f + 32f * (float)Math.Sin(t * Math.PI * 2 * (2.0 + 1.4 * speed01));
        }
    }
}
