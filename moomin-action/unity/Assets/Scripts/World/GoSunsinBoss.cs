using System.Collections;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 거북선 격투장 보스 「고순신」(고래바다왕국 수군 대장 — 파란 고래 얼굴 · 남색 두정갑 · 파란 장검 · 각궁, Models/GoSunsin.fbx, 프리팹 GoSunsin).
    /// TurtleShipEncounter.ArenaReady 에서 Mark_BossSpawn 에 섬(처음엔 플레이어 편 · 보스바 끔).
    ///  · 가까이 오면 등장 대화(Story/GoSunsinStory.Intro) → "나 고순신이 너를 잡겠다!" → 대화창이 닫히면 전투(보스바 · 문장 GoSunsin · 레벨 = 플레이어 + 3, 최소 10)
    ///  · 1단계 기술: 학익 베기 · 일휘소탕 · 삼척서천 · 돌격 앞으로 · 편전 세 발 · 화살비(SkillLibrary GOSUN_*)
    ///  · 체력 50% → 2단계 「필사즉생 필생즉사」: 학익진(화살 고리) · 울돌목 소용돌이 추가 · 빨라짐
    ///  · 체력 25% → 필살기 필사즉생(한 번, 뜸 들인 뒤)
    ///  · 각궁 기술(Shoot) 동안엔 왼손 각궁이 보이고 장검이 숨음
    ///  · 수군 북소리(기세 0~5, Crafting/GoSunsinMath): 합 승리 · 첫 적중 +1 · 반격 +2 · 합 패배 -1 · 경직 깨짐 0 → 2개마다 최종 위력 +1 · 5 = 총공격(다음 기술 코인 +1)
    ///  · 학익 베기 합 승리 = 코인 +2 · 거북진(4m 안에서 민미가 휘두르면 막기) → 완벽 방어면 거북선 반격 · 9m 넘게 떨어지면 각궁 먼저
    ///  · 필사즉생은 북소리를 모두 써서 최종 위력 +2×북소리
    ///  · 쓰러지면 "내 죽음을 알리지 마라 끼룩,," + 보상(처음: 이순신의 갑옷 · 고순신 뱃지 · 고래 마패 — 그 뒤엔 셋 중 하나 30%)
    /// </summary>
    [RequireComponent(typeof(EnemyCombatController))]
    public class GoSunsinBoss : MonoBehaviour
    {
        public const string DefeatedId = "gosunsin_defeated";
        public static bool EverDefeated => Quests.Log.IsDone(DefeatedId);
        EnemyCombatController ec; EnemyBrain brain; CharacterStats stats; SkillExecutor exec; Animator anim;
        TurtleShipEncounter enc; Transform home, player; Renderer[] bow, sword;
        bool introDone, talking, pendingFight, fighting, defeated, phase2, usedResolve, hitThisSkill, counterArmed; float resolveAt = -1f, nextLine, nextGuard, nextBow;
        int drum, resolveBonus; CharacterStats playerStats; DefenseController def;
        /// <summary>수군 북소리(기세) 0~5.</summary>
        public int Drum => drum;
        public bool Fighting => fighting && !defeated;
        static readonly string[] Lines =
        {
            "고순신: 끼룩! 이 바다는 한 치도 내줄 수 없다!", "고순신: 신에게는 아직 열두 척의 거북선이 남아 있다 끼룩!", "고순신: 물러서지 마라, 끼룩! 나를 따르라!",
            "고순신: 하프프에 붙잡혀 간 동포들의 원수다 끼룩!", "고순신: 털복숭이 주제에 제법이구나… 끼룩!",
        };

        public void Setup(TurtleShipEncounter e, Transform homeT)
        {
            enc = e; home = homeT; ec = GetComponent<EnemyCombatController>(); brain = GetComponent<EnemyBrain>(); stats = GetComponent<CharacterStats>(); exec = GetComponent<SkillExecutor>(); anim = GetComponentInChildren<Animator>();
            stats.displayName = "고순신"; stats.epithet = "고래바다왕국 수군 대장"; stats.attribute = SkillAttribute.Blue;
            ec.isBoss = true; ec.bossEmblem = "GoSunsin"; ec.kind = "GoSunsin";
            int pl = Experience.Instance != null ? Experience.Instance.level : 1; ec.SetLevel(Mathf.Max(10, pl + 3));
            bow = Find("GoSunsin_Gakgung"); sword = Find("GoSunsin_Sword"); ShowBow(false);
            def = GetComponent<DefenseController>();
            stats.Died += OnDefeated;
            if (exec != null) { exec.SkillStarted += OnSkillStarted; exec.SkillFinished += (s, done) => { ShowBow(false); if (resolveBonus != 0) { resolveBonus = 0; RefreshDrum(); } }; }
            Peace();
        }
        Renderer[] Find(string n)
        {
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith(n)) list.Add(r);
            return list.ToArray();
        }
        void ShowBow(bool on) { foreach (var r in bow) if (r) r.enabled = on; foreach (var r in sword) if (r) r.enabled = !on; }
        void OnEnable() { ClashManager.ClashEnded += OnClashEnded; DefenseController.AnyGuardResolved += OnGuardResolved; CharacterStats.AnyStaggerBroken += OnStaggerBroken; }
        void OnDisable() { ClashManager.ClashEnded -= OnClashEnded; DefenseController.AnyGuardResolved -= OnGuardResolved; CharacterStats.AnyStaggerBroken -= OnStaggerBroken; if (playerStats != null) playerStats.Damaged -= OnPlayerDamaged; }

        // ── 수군 북소리(기세)
        void Beat(DrumEvent e)
        {
            if (!fighting) return; int before = drum; drum = GoSunsinMath.Drum(drum, e, phase2); if (drum == before) return;
            RefreshDrum();
            if (drum > before) { Toast.Show($"둥! 둥! 수군 북소리 {GoSunsinMath.Gauge(drum)}"); SparkBurst.Spawn(transform.position + Vector3.up * 2.4f, Vector3.up, 6 + drum * 3, 3f, new Color(0.35f, 0.6f, 1f)); }
            if (GoSunsinMath.Volley(drum)) Quests.AnnounceNow("총공격!", "북소리가 가득 찼다 — 다음 기술 코인 +1");
        }
        void RefreshDrum() { stats.equipFinalPower = GoSunsinMath.FinalPowerBonus(drum) + resolveBonus; stats.epithet = $"고래바다왕국 수군 대장 · 북소리 {GoSunsinMath.Gauge(drum)}"; }
        void OnClashEnded(ClashOutcome o)
        {
            if (!fighting || o == null || exec == null || o.enemyAttack == null || o.enemyAttack.owner != exec) return;
            if (o.result == ClashResult.EnemyWin)
            {
                Beat(DrumEvent.ClashWin);
                if (exec.CurrentSkill != null && exec.CurrentSkill.skillId == "GOSUN_CRANE") { exec.GrantExtraCoins(GoSunsinMath.CraneClashBonusCoins); Toast.Show("고순신: 학익진을 펼쳐라! 끼룩!"); ThirdPersonCamera.Shake(0.12f, 0.3f); }
            }
            else if (o.result == ClashResult.PlayerWin) Beat(DrumEvent.ClashLose);
        }
        void OnStaggerBroken(CharacterStats who) { if (who == stats && fighting) { drum = GoSunsinMath.Drum(drum, DrumEvent.Staggered, phase2); RefreshDrum(); Toast.Show("북소리가 멎었다! (고순신 경직)"); } }
        void OnPlayerDamaged(float amount, Vector3 a, Vector3 b) { if (fighting && exec != null && exec.IsExecuting && !hitThisSkill) { hitThisSkill = true; Beat(DrumEvent.Hit); } }
        // ── 거북진: 막아 낸 뒤 완벽 방어면 거북선 반격
        void OnGuardResolved(DefenseController who, bool perfect, int guardPower, int attackPower)
        {
            if (who != def || !counterArmed || !fighting || !stats.IsAlive) return;
            counterArmed = false;
            if (!perfect) { Toast.Show("고순신: 끼룩… 제법 무겁구나!"); return; }
            Toast.Show($"고순신: 거북진! (방어 {guardPower} > 공격 {attackPower}) 반격이다 끼룩!"); Beat(DrumEvent.Counter);
            var c = SkillLibrary.Get("GOSUN_COUNTER"); if (c != null && player != null) { stats.Guarding = false; ec.Attack(c, player); }
        }
        bool PlayerSwinging() => playerStats != null && playerStats.TryGetComponent<SkillExecutor>(out var px) && px.IsExecuting && px.Phase != SkillPhase.Recovery;

        void OnSkillStarted(SkillDefinition s)
        {
            hitThisSkill = false;
            if (s != null && fighting && GoSunsinMath.Volley(drum)) { exec.GrantExtraCoins(1); drum = GoSunsinMath.VolleyKeep; RefreshDrum(); Toast.Show($"고순신: 총공격이다 끼룩!! ({s.skillName} 코인 +1)"); }
            if (s != null && s.skillId == "GOSUN_RESOLVE") { resolveBonus = GoSunsinMath.ResolveBonus(drum); drum = 0; RefreshDrum(); }
            bool shoot = false; if (s != null && s.attackAnimations != null) foreach (var a in s.attackAnimations) if (a == "Shoot") shoot = true;
            ShowBow(shoot);
            if (s != null && fighting && Random.value < 0.45f) Toast.Show($"고순신: {s.skillName}!");
        }

        /// <summary>싸우기 전: 플레이어 편(맞지 않음) · 보스바 끔 · 제자리.</summary>
        void Peace()
        {
            fighting = false; stats.team = Team.Player; ec.showBossBar = false;
            if (brain != null) { brain.aggroRange = 0f; brain.externalIdle = true; brain.home = null; }
        }
        public void RequestFight() { pendingFight = true; }
        void StartFight()
        {
            pendingFight = false; fighting = true; stats.team = Team.Enemy; ec.showBossBar = true;
            if (brain != null) { brain.personality = EnemyPersonality.Boss; brain.aggroRange = 30f; brain.externalIdle = false; brain.home = home; brain.leash = 18f; }
            Quests.AnnounceNow("⚔  고래바다왕국 수군 대장 고순신  ⚔", "나 고순신이 너를 잡겠다!");
            ThirdPersonCamera.Shake(0.35f, 0.8f); SparkBurst.Spawn(transform.position + Vector3.up * 1.6f, Vector3.up, 40, 6f, new Color(0.35f, 0.6f, 1f));
            nextLine = Time.time + 9f; drum = 0; resolveBonus = 0; RefreshDrum();
        }

        void Update()
        {
            if (defeated || !stats.IsAlive) return;
            if (talking) { if (!UIState.Paused) talking = false; else return; }
            if (UIState.Paused) return;
            if (pendingFight) { StartFight(); return; }
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; if (p.TryGetComponent(out playerStats)) playerStats.Damaged += OnPlayerDamaged; }
            float d = Vector3.Distance(player.position, transform.position);
            if (!fighting)
            {
                ec.Hold(); Vector3 to = player.position - transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 3f * Time.deltaTime);
                if (!introDone && d < 13f) Intro();
                else if (introDone && d < 6f) Interaction.Offer(this, d, "F   고순신에게 다시 맞서기", () => { RequestFight(); });
                return;
            }
            // 2단계: 필사즉생 필생즉사
            if (!phase2 && stats.currentHealth <= stats.maxHealth * GoSunsinMath.Phase2At)
            {
                phase2 = true; drum = Mathf.Max(drum, GoSunsinMath.Phase2Floor); RefreshDrum();   // 2단계: 북소리가 2 아래로 안 내려감
                foreach (var id in new[] { "GOSUN_WING", "GOSUN_WHIRL" }) { var k = SkillLibrary.Get(id); if (k != null && !ec.skills.Contains(k)) ec.skills.Add(k); }
                ec.moveSpeed *= 1.15f; var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.speed = ec.moveSpeed;
                Quests.AnnounceNow("2단계 — 학익진", "필사즉생 필생즉사! 끼루룩!!"); ThirdPersonCamera.Shake(0.3f, 1f);
                SparkBurst.Spawn(transform.position + Vector3.up * 1.2f, Vector3.up, 60, 7f, new Color(0.3f, 0.55f, 1f));
            }
            // 필살기(25%): 뜸 들인 뒤 한 번
            var resolve = SkillLibrary.Get("GOSUN_RESOLVE");
            if (!usedResolve && resolve != null && stats.currentHealth <= stats.maxHealth * GoSunsinMath.ResolveAt)
            {
                if (resolveAt < 0f) { resolveAt = Time.time + 1.4f; Toast.Show("고순신: 반드시 죽고자 하면 살 것이다… 끼룩!!"); ThirdPersonCamera.Shake(0.25f, 1.3f); }
                else if (Time.time >= resolveAt && !ec.Busy && !stats.InClash) { ec.Attack(resolve, player); usedResolve = true; }
            }
            // 거북진: 가까이서 휘두르면 막기(8초마다)
            if (!ec.Busy && !stats.Guarding && Time.time >= nextGuard && d < GoSunsinMath.CounterRange && PlayerSwinging())
            { nextGuard = Time.time + GoSunsinMath.CounterCooldown; counterArmed = true; ec.Guard(player, GoSunsinMath.CounterGuard); Toast.Show("고순신: 거북진!"); }
            // 거리 운용: 멀면 각궁 먼저
            if (!ec.Busy && !stats.InClash && Time.time >= nextBow)
            {
                SkillDefinition bowSkill = null; foreach (var id in new[] { "GOSUN_ARROW", "GOSUN_RAIN" }) { var k = SkillLibrary.Get(id); if (k != null && exec.IsReady(k)) { bowSkill = k; break; } }
                if (GoSunsinMath.PreferBow(d, bowSkill != null)) { nextBow = Time.time + GoSunsinMath.BowCooldown; ec.Attack(bowSkill, player); }
            }
            if (Time.time >= nextLine) { nextLine = Time.time + Random.Range(11f, 16f); Toast.Show(Lines[Random.Range(0, Lines.Length)]); }
        }
        void Intro()
        {
            introDone = true; var ui = UI.UIRoot.Instance; if (ui == null) { RequestFight(); return; }
            if (ui.StartDialogue(GoSunsinStory.Intro(this))) { talking = true; ec.Hold(); } else RequestFight();
        }
        public void Play(string state)
        {
            if (anim == null || anim.runtimeAnimatorController == null || !anim.HasState(0, Animator.StringToHash(state))) return;
            anim.CrossFadeInFixedTime(state, 0.15f);
        }

        void OnDefeated()
        {
            defeated = true; fighting = false; ShowBow(false);
            Vector3 p = transform.position + Vector3.up * 0.8f; bool first = !EverDefeated;
            if (first)
            {
                foreach (var id in new[] { "yi_armor", "go_badge", "whale_mapae" }) ItemPickup.Spawn(id, 1, p);
                Quests.Log.Accept(DefeatedId); Quests.Log.Complete(DefeatedId);
            }
            else if (Random.value < 0.3f) ItemPickup.Spawn(new[] { "yi_armor", "go_badge", "whale_mapae" }[Random.Range(0, 3)], 1, p);
            ItemPickup.Spawn("fish_salmon", 2, p);
            Quests.AnnounceNow("고순신을 쓰러뜨렸다!", first ? "이순신의 갑옷 · 고순신 뱃지 · 고래 마패" : "고래바다왕국 수군이 물러간다");
            if (enc != null) { enc.BossDefeated(); enc.StartCoroutine(Farewell()); }
            else Toast.Show("고순신: …내 죽음을 알리지 마라 끼룩,,");
        }
        static IEnumerator Farewell()
        {
            yield return new WaitForSeconds(1.6f);
            var ui = UI.UIRoot.Instance;
            if (ui == null || !ui.StartDialogue(GoSunsinStory.Defeat())) Toast.Show("고순신: …내 죽음을 알리지 마라 끼룩,,");
        }
    }
}
