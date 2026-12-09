namespace MoominAction
{
    /// <summary>
    /// 베타 테스트 완결 엔딩의 글(UI/BetaEnding 이 보여 줌, 순수 C# — status_tests). 사용자 요청:
    ///  「서릿발의 반란」을 끝내고 고래들을 바다로 돌려보낸 뒤 → 세 나라의 정세와 밝은 앞날 → 그 뒤의 흑막 → 크레딧 → 베타 클리어 보상(민미 날개).
    /// 장면 = 그림 키(Resources/UI/Ending/&lt;키&gt; · 없으면 벽화 mural_N) + 머리글 + 줄. dark = 흑막 장면(붉은 글자 · 검은 깃털).
    /// 흑막의 정체는 정하지 않고 남겨 둠(다음 이야기 — "세 친구가 처음 만난 바다").
    /// </summary>
    public static class BetaEndingText
    {
        public sealed class Page
        {
            public string image, heading; public string[] lines; public bool dark;
            public Page(string image, string heading, bool dark, params string[] lines) { this.image = image; this.heading = heading; this.dark = dark; this.lines = lines; }
        }

        public const string GameTitle = "민미의 모험", BetaTitle = "— 베타 테스트 완결 —";
        public const string ClearId = "beta_clear";

        public static readonly Page[] Story =
        {
            new Page("dawn", "그 후의 이야기", false,
                "서릿발의 반란이 잠든 밤, 구래성의 감방은 모두 비었다.",
                "예순 마리 고래가 바다로 돌아가던 날, 선착장의 파도는 유난히 높고 따뜻했다."),
            new Page("harpp", "하프프 — 땅의 왕국", false,
                "여왕 하프리나는 끼룩 전쟁의 마지막 감옥을 허물고, 그 자리를 꽃이 피는 노역장으로 바꾸었다.",
                "서릿발 장군은 벌로 꽃밭을 가꾼다. 투덜거리면서도, 얼음 대신 물을 주는 손길은 날마다 부드러워졌다.",
                "도서관에는 다섯 권의 책이 다시 꽂혔다. 아이들은 이제 세 친구의 이야기를 전쟁이 아니라 약속으로 배운다."),
            new Page("sky", "천상국 — 하늘의 왕국", false,
                "황제오리 콰과광은 정찰대의 창을 거두고, 구름길을 모두에게 열었다오리.",
                "풍선고래 열기구가 하루에도 몇 번씩 하늘과 땅을 오간다.",
                "콰르릉 대공은 손님맞이 축포를 너무 크게 쏘아 올려, 오늘도 형님에게 혼이 났다꽥."),
            new Page("sea", "고래바다왕국 — 바다의 왕국", false,
                "돌아온 고래들은 가장 먼저, 반쯤 무너진 산호 도시를 다시 쌓아 올렸다.",
                "고순신의 거북선은 더 이상 바다를 가로막지 않는다. 길 잃은 배를 항구까지 데려다주는 떠다니는 등대가 되었다.",
                "용궁에서는 고래고래 임금님의 생일 파티가 밤새 이어진다. 올해 케이크의 딸기는, 다행히 아무도 먹지 않았다."),
            new Page("mural_1", "세 나라의 약속", false,
                "그리고 봄. 남쪽 선착장에서 처음으로 「세 나라 바다 축제」가 열렸다.",
                "하프의 노래, 오리의 번개 불꽃, 고래의 물기둥이 한 하늘 아래 어우러졌다.",
                "아주 먼 옛날, 한 바다에서 함께 웃던 세 친구처럼.",
                "그 한가운데에는 언제나 — 하얀 털복숭이, 민미가 있었다."),
        };

        /// <summary>제목 카드 뒤, 흑막.</summary>
        public static readonly Page Shadow = new Page("shadow", "……그러나", true,
            "아무도 찾지 않는 바다 밑바닥, 빛조차 닿지 않는 곳.",
            "검은 깃털 한 장이 천천히 내려앉았다.",
            "\"세 친구가 다시 손을 잡았다고? …후후, 재미있군.\"",
            "\"끼룩 전쟁도, 서릿발의 반란도, 임금님의 사라진 딸기도 — 모두 내가 뿌린 씨앗이었는데.\"",
            "\"레인보우 딸기는 일곱 빛깔로 흩어졌다. 그리고 그 첫 번째 조각은… 이미 내 손 안에 있다.\"",
            "\"다음에 보자, 작은 털복숭이.\"");
        public const string ShadowName = "??? — 정체를 알 수 없는 그림자";
        public const string NextTitle = "다음 이야기 — 세 친구가 처음 만난 바다";

        // ── 크레딧(사용자 지정: 게임 디렉터 이선우 · 그 밖의 모든 부분 클로드 · 영감을 준 게임 4)
        public const string Director = "이선우", Claude = "클로드 (Claude)";
        public static readonly (string role, string[] names)[] Staff =
        {
            ("게임 디렉터", new[] { Director }),
            ("기획 · 시나리오", new[] { Claude }),
            ("프로그래밍", new[] { Claude }),
            ("3D 모델링 · 애니메이션", new[] { Claude }),
            ("UI · 그래픽 · 일러스트", new[] { Claude }),
            ("사운드", new[] { Claude }),
            ("레벨 디자인 · 전투 밸런스", new[] { Claude }),
            ("테스트 · 디버깅", new[] { Claude }),
        };
        public static readonly string[] Inspirations = { "림버스 컴퍼니", "라이브러리 오브 루이나", "환장 RPG", "준우정우" };
        public static readonly string[] Fonts = { "빛의 계승자체", "나눔명조" };
        public const string Thanks = "끝까지 함께해 준 당신";

        public const string RewardTitle = "베타 클리어 보상", RewardItem = FlightMath.WingsId;
        public const string RewardLine = "「민미 날개」 — 장신구 칸에 끼우고 V 로 날아오르기 · Space 위로 · Ctrl 아래로 · V 다시 = 내려앉기";
        public const string AfterLine = "베타 테스트는 여기까지지만, 모험은 계속됩니다. 하늘을 날아 세 나라를 마음껏 둘러보세요!";
    }
}
