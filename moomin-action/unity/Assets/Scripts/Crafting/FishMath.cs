namespace MoominAction
{
    /// <summary>
    /// 선착장 낚시 규칙(순수 C# — tools/status_tests 로 검증).
    ///  · 던지기 → 찌가 가만히 떠 있다 WaitMin~WaitMax 초 뒤 물고기가 묾 → 짧게 뜨는 느낌표(BiteWindow 초) 안에 클릭(챔질)
    ///  · 줄다리기: 클릭 연타로 게이지를 채움(클릭마다 1 / 물고기 Clicks), 손을 떼면 초당 Decay 만큼 빠짐 · ReelSeconds 안에 다 채우면 잡힘
    /// 물고기(사용자 지정: 가장 좋은 등급 = 오징어 4% · 10% 는 실수로 걸린 고래 → 다시 바다로):
    ///  멸치 C 28%(재료) · 고등어 B 22%(체력) · 넙치 B 16%(철썩이 퀘스트) · 도미 A 12%(체력) · 연어 S 8%(체력) · 오징어 SS 4%(재료) · 고래 10%
    /// </summary>
    public static class FishMath
    {
        public const string Rod = "fishing_rod", Whale = "whale", Best = "squid";
        public const float WaitMin = 3f, WaitMax = 9f, BiteWindow = 0.7f, ReelSeconds = 6f, Decay = 0.18f;
        /// <summary>(아이디, 확률, 등급, 연타 수) — 흔한 것부터.</summary>
        public static readonly (string id, float chance, string grade, int clicks)[] Table =
        {
            ("fish_anchovy", 0.28f, "C", 8), ("fish_mackerel", 0.22f, "B", 11), ("fish_flounder", 0.16f, "B", 12), ("fish_snapper", 0.12f, "A", 15),
            ("fish_salmon", 0.08f, "S", 19), ("squid", 0.04f, "SS", 24), ("whale", 0.10f, "?", 14),
        };
        /// <summary>0~1 난수 하나로 무엇이 물었는지.</summary>
        public static string Roll(float r)
        {
            float acc = 0f;
            foreach (var t in Table) { acc += t.chance; if (r < acc) return t.id; }
            return Table[0].id;
        }
        static int Index(string id) { for (int i = 0; i < Table.Length; i++) if (Table[i].id == id) return i; return -1; }
        public static string Grade(string id) { int i = Index(id); return i < 0 ? "" : Table[i].grade; }
        public static int Clicks(string id) { int i = Index(id); return i < 0 ? 10 : Table[i].clicks; }
        /// <summary>입질까지 기다리는 시간(0~1 난수).</summary>
        public static float Wait(float r) => WaitMin + (WaitMax - WaitMin) * (r < 0f ? 0f : r > 1f ? 1f : r);
        /// <summary>줄다리기 게이지 한 프레임: 클릭 수만큼 올리고 시간만큼 뺌(0~1).</summary>
        public static float Reel(float gauge, int clicks, float dt, string id)
        {
            float g = gauge + clicks / (float)Clicks(id) - Decay * dt;
            return g < 0f ? 0f : g > 1f ? 1f : g;
        }
        public static bool Caught(float gauge) => gauge >= 1f;
        /// <summary>챔질 성공: 느낌표가 뜬 뒤 BiteWindow 안에 눌렀는가.</summary>
        public static bool Hooked(float sinceBite) => sinceBite >= 0f && sinceBite <= BiteWindow;
    }
}
