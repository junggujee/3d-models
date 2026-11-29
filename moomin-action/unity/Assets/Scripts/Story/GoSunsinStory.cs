namespace MoominAction
{
    /// <summary>거북선 격투장 보스 고순신의 대사(사용자 지정: 등장 "나 고순신이 너를 잡겠다!" · 패배 "내 죽음을 알리지 마라 끼룩,,"). 초상화 gosunsin_normal.</summary>
    public static class GoSunsinStory
    {
        public static Dialogue Intro(GoSunsinBoss b)
        {
            var d = new Dialogue { title = "거북선 격투장", speaker = "고순신", portrait = "gosunsin", playAnim = b.Play };
            if (GoSunsinBoss.EverDefeated)
            {
                d.Say("normal", "Guard", "끼룩… 또 왔구나, 하프프의 털복숭이. 지난번 패배를 나는 잊지 않았다.");
                d.Say("normal", "Windup", "나 고순신이 너를 잡겠다!").OnShow(b.RequestFight).End();
                return d;
            }
            d.Say("normal", "Idle", "끼룩… 하프프의 털복숭이로구나. 감히 고래바다왕국의 영해를 넘보다니.");
            d.Say("normal", "Guard", "그 옛날 끼룩 전쟁 때, 이 바다의 고래들이 하프프로 셀 수도 없이 끌려갔다. 끼룩… 지금도 그 울음이 파도에 실려 온다.");
            d.Say("normal", "Idle", "나는 고래바다왕국 수군 대장. 이 거북선과 열두 척의 함대로 바다의 경계를 지킨다.");
            d.Say("normal", "Windup", "나 고순신이 너를 잡겠다!").OnShow(b.RequestFight).End();
            return d;
        }
        public static Dialogue Defeat()
        {
            var d = new Dialogue { title = "거북선 격투장", speaker = "고순신", portrait = "gosunsin" };
            d.Say("normal", "", "끼룩… 털복숭이, 너의 칼끝은… 거짓이 없구나.");
            d.Say("normal", "", "…내 죽음을 알리지 마라 끼룩,,").End();
            return d;
        }
    }
}
