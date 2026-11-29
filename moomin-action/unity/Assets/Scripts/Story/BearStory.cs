namespace MoominAction
{
    /// <summary>곰곰이의 동굴 마지막 방 — 잠든 곰곰이(World/BearSleeper). 잠꼬대 → 다시 잠듦 → "곰을 흔들어 깨운다" = 전투 · "곰곰이를 쓰다듬기" = 곰꿀(싸우기 전·후 한 번씩).</summary>
    public static class BearStory
    {
        static int met;
        public static Dialogue Sleeping(BearSleeper b)
        {
            var d = new Dialogue { title = "곰곰이의 동굴", speaker = "곰곰이", portrait = "gomgomi" };
            if (met++ == 0) d.Say("normal", "", "(짚더미 위에 거대한 곰이 웅크리고 있다. 쿠울… 쿠울… 코 고는 소리에 동굴 천장의 종유석이 파르르 떤다)");
            d.Say("normal", "", "…음냐… 겨울잠을 방해하지 마라 곰… 자야한다 곰…");
            d.Say("normal", "", "(곰곰이는 몸을 다시 동그랗게 말더니 쿨쿨 잠들었다. 쿠울… 쿠울…)")
             .Label("menu").Choose(new DialogueChoice { text = "곰을 흔들어 깨운다", next = "wake", primary = true },
                     new DialogueChoice { text = "곰곰이를 쓰다듬기", next = "pet", act = () => b.Pet(), failNext = "petagain" }, new DialogueChoice { text = "살금살금 물러난다", next = "bye" });
            d.Say("normal", "", "(복슬복슬한 머리를 살살 쓰다듬었다…) …그르르릉… 기분 좋다 곰…").Label("pet");
            d.Say("normal", "", "(곰곰이가 잠결에 품속에서 끈적한 단지를 꺼내 내밀었다) …곰꿀… 한 입만 줄게 곰… 쿠울…").Then("menu");
            d.Say("normal", "", "…그르릉… 곰꿀은 이제 없다 곰… 더 쓰다듬으면 깨버린다 곰…").Label("petagain").Then("menu");
            d.Say("normal", "", "(곰곰이의 커다란 어깨를 붙잡고 힘껏 흔들었다! 흔들흔들흔들…)").Label("wake");
            d.Say("normal", "", "……곰? …누구냐 곰. 겨울잠을 깨운 녀석은… 용서 못 한다 곰!!").OnShow(() => b.RequestFight()).End();
            d.Say("normal", "", "(곰곰이가 잠꼬대를 한다) …꿀… 땅콩빵… 연어는 내 거다 곰… 쿠울…").Label("bye").End();
            return d;
        }

        /// <summary>쓰러진 뒤 짚더미에 뻗어 있는 지친 곰곰이 — 싸우지 않음, 쓰다듬기만.</summary>
        public static Dialogue Tired(BearSleeper b)
        {
            var d = new Dialogue { title = "곰곰이의 동굴", speaker = "곰곰이", portrait = "gomgomi" };
            d.Say("normal", "", "(곰곰이가 짚더미에 대자로 뻗어 있다) …졌다 곰… 이제 진짜로 겨울잠 잔다 곰… 깨우지 마라 곰…")
             .Label("menu").Choose(new DialogueChoice { text = "곰곰이를 쓰다듬기", next = "pet", primary = true, act = () => b.Pet(), failNext = "petagain" }, new DialogueChoice { text = "푹 자라고 인사한다", next = "bye" });
            d.Say("normal", "", "(혹이 난 머리를 살살 쓰다듬어 주었다…) …흐응… 아까는 미안했다 곰. 화해의 곰꿀이다 곰…").Label("pet");
            d.Say("normal", "", "(곰곰이가 곰꿀 단지를 슥 밀어 주더니 곧바로 코를 골기 시작했다. 쿠울… 쿠울…)").End();
            d.Say("normal", "", "…곰꿀은 다 줬다 곰… 쿠울…").Label("petagain").End();
            d.Say("normal", "", "…잘 자라 곰… 아니, 내가 자는 거다 곰… 쿠울…").Label("bye").End();
            return d;
        }
    }
}
