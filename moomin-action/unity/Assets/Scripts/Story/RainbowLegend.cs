namespace MoominAction
{
    /// <summary>
    /// 🌈 레인보우 딸기의 전설 — 바다와 하늘, 그리고 대지에 흩어진 세 친구의 이야기(사용자 지정 원문).
    /// 오리 · 하프 · 고래는 모두 바다에서 살았으나 전설의 레인보우 딸기를 두고 다퉜고, 전쟁 뒤 고래는 바다, 하프는 땅, 오리는 하늘로 갔다.
    /// 쓰는 곳: 게임 시작 프롤로그 · 하프국 궁전 도서관 전설 책 5권(장마다 한 권, 다 모으면 전문) — UI/LegendScroll(양피지 위 금빛 글자 한 줄씩, 세 왕국 그림, 마지막 질문 뒤 암전) ·
    ///          천상국 메인홀 벽화 4점(World/SkyMurals) · 황제오리의 요약(Story/EmperorDuckStory).
    /// 순수 C#(UnityEngine 없음).
    /// </summary>
    public static class RainbowLegend
    {
        public const string Title = "레인보우 딸기의 전설", Subtitle = "— 바다와 하늘, 그리고 대지에 흩어진 세 친구의 이야기";

        /// <summary>한 줄: 글 + 이 줄이 나올 때 비출 그림(없으면 null — 왕국 그림 sea/land/sky · 벽화 mural_1..4).</summary>
        public struct Line { public string text, image; public Line(string t, string img = null) { text = t; image = img; } }
        public struct Chapter { public string title; public Line[] lines; }

        /// <summary>책 다섯 권 = 장 다섯(도서관 책 순서와 같음).</summary>
        public static readonly Chapter[] Chapters =
        {
            new Chapter { title = "제1권 · 태초의 바다", lines = new[]
            {
                new Line("아주 먼 옛날, 아직 하늘과 바다가 서로 맞닿아 있던 태초의 시대."),
                new Line("세상에는 오직 하나의 왕국만이 존재했다. 끝없이 펼쳐진 푸른 바다, 그곳에는 세 친구가 함께 살고 있었다.", "mural_1"),
                new Line("하늘을 동경하던 작은 오리, 아름다운 선율을 연주하는 하프, 그리고 바다의 깊은 곳을 지키던 거대한 고래였다."),
                new Line("세 친구는 파도가 노래하고 별빛이 물결 위에 내려앉는 평화로운 나날을 보냈다."),
            } },
            new Chapter { title = "제2권 · 일곱 빛깔의 열매", lines = new[]
            {
                new Line("그러던 어느 날, 바다의 가장 깊은 곳에서 신비로운 열매 하나가 발견되었다."),
                new Line("그 이름은 바로 레인보우 딸기.", "mural_2"),
                new Line("일곱 빛깔의 무지개를 품은 이 전설의 열매는 먹는 이에게 세상에서 가장 눈부신 소원을 이루어 준다고 전해졌다."),
                new Line("그 빛은 태양보다 영롱했고, 향기는 바다의 모든 생명체를 매혹시켰다."),
            } },
            new Chapter { title = "제3권 · 세 친구의 다툼", lines = new[]
            {
                new Line("오리는 그것을 하늘의 왕관으로 삼고 싶어 했으며, 하프는 세상에서 가장 아름다운 음악을 만드는 데 사용하고 싶어 했다. 고래는 바다의 영원한 보물로 간직하고 싶어 했다."),
                new Line("서로의 소망은 달랐지만, 누구도 자신의 욕심이 친구의 마음을 아프게 하고 있다는 사실을 알지 못했다."),
                new Line("마침내 세 친구 사이에는 다툼이 벌어졌고, 작은 언쟁은 거대한 전쟁으로 번져 갔다.", "mural_3"),
                new Line("파도는 하늘까지 솟구쳤고, 하프의 선율은 폭풍 속에 묻혔으며, 오리의 날갯짓은 바다에 거센 소용돌이를 일으켰다."),
            } },
            new Chapter { title = "제4권 · 셋으로 나뉜 세상", lines = new[]
            {
                new Line("그렇게 오랜 시간이 흘렀다."),
                new Line("그러나 승자는 없었다."),
                new Line("레인보우 딸기의 빛은 점점 희미해졌고, 세 친구는 서로에게 등을 돌린 채 각자의 길을 떠나기로 했다.", "mural_4"),
                new Line("고래는 깊고 푸른 바다로 돌아가 그곳의 왕이 되었고,", "sea"),
                new Line("하프는 땅 위에 올라 아름다운 숲과 들판을 노래로 가꾸었으며,", "land"),
                new Line("오리는 드넓은 하늘로 날아올라 구름 너머의 세계를 여행했다.", "sky"),
                new Line("그날 이후 바다는 고래의 것이 되었고, 대지는 하프의 것이 되었으며, 하늘은 오리의 것이 되었다."),
                new Line("세상은 그렇게 셋으로 나뉘었다.", "mural_4"),
            } },
            new Chapter { title = "제5권 · 다시 피어날 날", lines = new[]
            {
                new Line("하지만 아주 오래된 전설은 이렇게 전한다."),
                new Line("레인보우 딸기는 사라진 것이 아니라, 세 친구가 처음 만났던 바다의 어딘가에서 여전히 빛나고 있다고.", "mural_2"),
                new Line("그리고 그 열매가 다시 일곱 빛깔로 피어나는 날,"),
                new Line("바다와 대지와 하늘의 세 친구가 다시 만나게 되리라고.", "mural_1"),
                new Line("과연 세 친구는 잊혀진 우정을 되찾고, 다시 하나의 노래를 부를 수 있을까?"),
                new Line("아니면 레인보우 딸기를 향한 오래된 경쟁은 영원히 끝나지 않을 것인가?"),
            } },
        };
        public const string Epilogue = "세 왕국의 전설은 지금도 이어지고 있다.";

        /// <summary>천상국 메인홀 벽화 4점(사용자 그림 Resources/World/Murals/mural_N) — 이름 · 한 줄 설명 · 보여 줄 장(章).</summary>
        public static readonly (string id, string title, string caption, int chapter)[] Murals =
        {
            ("mural_2", "전설의 레인보우 딸기", "바다 가장 깊은 곳에서 발견된 일곱 빛깔의 열매. 그 빛은 태양보다 영롱했다.", 1),
            ("mural_3", "세 친구의 전쟁", "하늘의 왕관, 가장 아름다운 노래, 바다의 보물 — 서로 다른 소망이 전쟁이 되었다.", 2),
            ("mural_4", "하늘 · 대지 · 바다로", "승자 없는 전쟁 끝에 오리는 하늘로, 하프는 땅으로, 고래는 바다로 떠났다.", 3),
            ("mural_1", "다시 하나로", "열매가 다시 일곱 빛깔로 피어나는 날, 세 친구는 다시 만나리라.", 4),
        };
    }
}
