using System.Collections;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 구래성 광산 감독관 「서릿발 장군」 — 고래 석방을 막아서는 하프물범 강경파 보스(조랭하프 몸 × 1.5 + 얼음 투구·흉갑·남색 망토·얼음 창, Models/FrostGeneral.fbx · 프리팹 FrostGeneral).
    /// CastleInterior.SpawnFrostGeneral 이 노역장 가운데에 세움(퀘스트 「서릿발 장군의 열쇠」 진행 중 · 또는 이미 꺾은 뒤 = 삐진 NPC).
    ///  · 처음: 가까이 오면 등장 대화(Story/FrostGeneralStory.Intro) → 전투(보스바 · 문장 FrostGeneral · 레벨 = 플레이어 + 3, 최소 12)
    ///  · 1단계 기술: 서릿발 찌르기 · 빙결 휘두르기 · 빙하 내려찍기 · 고드름 투척(SkillLibrary FROST_*)
    ///  · 얼음 갑옷 0~3겹(Crafting/FrostGeneralMath): 겹마다 받는 피해 -15% · 합에서 지면 한 겹 깨짐 · 경직이 깨지면 모두 깨짐 · 시간이 지나면 다시 자람
    ///  · 냉기(민미) 0~5: 장군 기술이 맞을 때마다 +1(고드름 비 +2) → 5 = 꽁꽁 얼어 1.6초 경직 · 6초 동안 안 맞으면 하나씩 녹음
    ///  · 체력 50% → 2단계: 한파 호령(갑옷 3겹 회복) · 눈보라 휘몰이 · 고드름 비 추가, 빨라짐 · 25% → 필살기 만년설 감옥(한 번)
    ///  · 쓰러지면 서릿발 열쇠(퀘스트 중 처음) + 서릿발 조각 → 잠시 뒤 삐진 NPC 로 다시 섬(F 대화 · 재대결)
    /// </summary>
    [RequireComponent(typeof(EnemyCombatController))]
    public class FrostGeneral : MonoBehaviour
    {
        public static FrostGeneral Current { get; private set; }
        public static bool EverDefeated => Quests.Log.IsDone(Quests.FrostDefeated);
        EnemyCombatController ec; EnemyBrain brain; CharacterStats stats; SkillExecutor exec; Animator anim; Transform home, player; CharacterStats playerStats;
        bool introDone, talking, pendingFight, fighting, defeated, phase2, usedGlacier, hitThisSkill, sulking; float glacierAt = -1f, nextLine, nextRegen, nextMelt, nextMope;
        int armor = FrostGeneralMath.MaxArmor, chill; SkillDefinition icicle;
        public bool Fighting => fighting && !defeated;
        /// <summary>반란 난전(World/RebellionBattle) 2막의 장군 — 등장 대화 없이 바로 싸우고, 고래·간수·근위병도 노림. 쓰러지면 Defeated(열쇠는 전투가 직접 줌).</summary>
        public bool BattleMode { get; private set; }
        public event System.Action Defeated; System.Func<Transform> pickTarget;
        public void SetupBattle(Transform homeT, System.Func<Transform> picker)
        {
            Setup(homeT, false); introDone = true; BattleMode = true; pickTarget = picker; RequestFight();
        }
        public int Armor => armor; public int Chill => chill;
        static readonly string[] Lines =
        {
            "서릿발 장군: 고래는 한 마리도 못 내보낸다!", "서릿발 장군: 이 노역장은 내 구역이다!", "서릿발 장군: 끼룩 전쟁을 벌써 잊었나!",
            "서릿발 장군: 여왕님은 마음이 너무 여리시다…!", "서릿발 장군: 흥, 털 하나 안 얼었군. 제법이다.",
        };
        /// <summary>난전 2막(알현실) 외침.</summary>
        static readonly string[] BattleLines =
        {
            "서릿발 장군: 여왕님, 눈을 뜨십시오! 고래는 친구가 아닙니다!", "서릿발 장군: 알현실을 고래 비린내로 채울 셈이냐!", "서릿발 장군: 반란군이여, 물러서지 마라!",
            "서릿발 장군: 꼬마 하나에 고래 떼라니… 흥, 다 얼려 주마!", "서릿발 장군: 끼룩 전쟁을 벌써 잊었나!",
        };

        /// <summary>sulk = 이미 꺾인 뒤 — 싸우지 않고 노역장 구석에서 삐져 있음(F 대화 · 재대결).</summary>
        public void Setup(Transform homeT, bool sulk)
        {
            Current = this; home = homeT; sulking = sulk; introDone = sulk;
            ec = GetComponent<EnemyCombatController>(); brain = GetComponent<EnemyBrain>(); stats = GetComponent<CharacterStats>(); exec = GetComponent<SkillExecutor>(); anim = GetComponentInChildren<Animator>();
            stats.displayName = "서릿발 장군"; stats.attribute = SkillAttribute.Blue;
            ec.isBoss = true; ec.bossEmblem = "FrostGeneral"; ec.kind = "FrostGeneral";
            int pl = Experience.Instance != null ? Experience.Instance.level : 1; ec.SetLevel(Mathf.Max(12, pl + 3));
            for (int i = 0; i < ec.skills.Count; i++)                                                   // 고드름 수는 갑옷에 따라 바뀜 → 공용 에셋 대신 사본
                if (ec.skills[i] != null && ec.skills[i].skillId == "FROST_ICICLE") { icicle = Instantiate(ec.skills[i]); icicle.name = "FROST_ICICLE"; ec.skills[i] = icicle; }
            stats.Died += OnDefeated;
            if (exec != null) exec.SkillStarted += OnSkillStarted;
            Peace(); RefreshArmor();
        }
        void OnEnable() { ClashManager.ClashEnded += OnClashEnded; CharacterStats.AnyStaggerBroken += OnStaggerBroken; }
        void OnDisable() { ClashManager.ClashEnded -= OnClashEnded; CharacterStats.AnyStaggerBroken -= OnStaggerBroken; if (playerStats != null) playerStats.Damaged -= OnPlayerDamaged; if (Current == this) Current = null; }

        // ── 얼음 갑옷
        void SetArmor(FrostEvent e)
        {
            int before = armor; armor = FrostGeneralMath.Armor(armor, e); if (armor == before) return; RefreshArmor();
            Vector3 c = transform.position + Vector3.up * 1.2f;
            if (armor < before) { Toast.Show($"쩡! 얼음 갑옷이 깨졌다 {FrostGeneralMath.ArmorGauge(armor)}"); SparkBurst.Spawn(c, Vector3.up, 18 + 8 * (before - armor), 5f, new Color(0.75f, 0.92f, 1f)); ThirdPersonCamera.Shake(0.12f, 0.3f); }
            else { Toast.Show($"서릿발 장군의 얼음 갑옷이 다시 자란다 {FrostGeneralMath.ArmorGauge(armor)}"); SparkBurst.Spawn(c, Vector3.up, 10, 2.5f, new Color(0.55f, 0.85f, 1f)); }
        }
        void RefreshArmor()
        {
            stats.equipDamageReduction = 1f - FrostGeneralMath.DamageFactor(armor);
            stats.epithet = sulking && !fighting ? "구래성 광산 감독관 · 삐짐" : $"구래성 광산 감독관 · 얼음 갑옷 {FrostGeneralMath.ArmorGauge(armor)}";
            if (icicle != null) icicle.projectileCount = FrostGeneralMath.IcicleCount(armor);
        }
        void OnClashEnded(ClashOutcome o)
        {
            if (!fighting || o == null || exec == null || o.enemyAttack == null || o.enemyAttack.owner != exec) return;
            if (o.result == ClashResult.PlayerWin) SetArmor(FrostEvent.ClashLose);
        }
        void OnStaggerBroken(CharacterStats who) { if (who == stats && fighting) SetArmor(FrostEvent.Staggered); }
        // ── 냉기(민미)
        void OnPlayerDamaged(float amount, Vector3 a, Vector3 b)
        {
            if (!fighting || exec == null || !exec.IsExecuting || hitThisSkill) return;
            hitThisSkill = true; bool rain = exec.CurrentSkill != null && exec.CurrentSkill.skillId == "FROST_RAIN";
            chill = FrostGeneralMath.Chill(chill, rain ? FrostGeneralMath.IcicleRainChill : 1); nextMelt = Time.time + FrostGeneralMath.ChillMeltSeconds;
            if (FrostGeneralMath.Frozen(chill))
            {
                chill = 0;
                if (playerStats != null && playerStats.TryGetComponent<ICombatant>(out var cb)) cb.Stagger(FrostGeneralMath.FreezeSeconds, 1.1f);
                if (player != null) SparkBurst.Spawn(player.position + Vector3.up * 0.8f, Vector3.up, 40, 4f, new Color(0.7f, 0.92f, 1f));
                Quests.AnnounceNow("꽁꽁!", "냉기가 가득 차 몸이 얼어붙었다"); ThirdPersonCamera.Shake(0.2f, 0.5f);
            }
            else Toast.Show($"으슬으슬… 냉기 {FrostGeneralMath.ChillGauge(chill)}");
        }
        void OnSkillStarted(SkillDefinition s)
        {
            hitThisSkill = false; if (s == null || !fighting) return;
            if (s.skillId == "FROST_SHOUT") { SetArmor(FrostEvent.Shout); Toast.Show("서릿발 장군: 노역장은 내 구역이다!!"); }
            else if (s.skillId == "FROST_GLACIER") Toast.Show("서릿발 장군: 만년설에 갇혀라!!");
            else if (Random.value < 0.4f) Toast.Show($"서릿발 장군: {s.skillName}!");
        }

        void Peace()
        {
            fighting = false; stats.team = Team.Player; ec.showBossBar = false;
            if (brain != null) { brain.aggroRange = 0f; brain.externalIdle = true; brain.home = null; }
            RefreshArmor();
        }
        public void RequestFight() { pendingFight = true; }
        void StartFight()
        {
            pendingFight = false; fighting = true; stats.team = Team.Enemy; ec.showBossBar = true; armor = FrostGeneralMath.MaxArmor; chill = 0; RefreshArmor();
            stats.currentHealth = stats.maxHealth;
            if (brain != null) { brain.personality = EnemyPersonality.Boss; brain.aggroRange = 30f; brain.externalIdle = false; brain.home = BattleMode ? null : home; brain.leash = BattleMode ? 0f : 16f; brain.pickTarget = pickTarget; }
            if (BattleMode) Quests.AnnounceNow("❄  반란군 대장 서릿발 장군  ❄", "\"여왕님, 고래를 놓아주시려거든 이 서릿발을 먼저 꺾으십시오!\"");
            else Quests.AnnounceNow("❄  구래성 광산 감독관 서릿발 장군  ❄", "고래는 한 마리도 못 내보낸다!");
            ThirdPersonCamera.Shake(0.35f, 0.8f); SparkBurst.Spawn(transform.position + Vector3.up * 1.4f, Vector3.up, 45, 6f, new Color(0.6f, 0.88f, 1f));
            nextLine = Time.time + 9f; nextRegen = Time.time + FrostGeneralMath.RegenInterval(false);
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
                if (d < 10f && to.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 3f * Time.deltaTime);
                if (!introDone && d < 12f) Intro();
                else if (introDone && d < 4.5f) Interaction.Offer(this, d, sulking ? "F   서릿발 장군과 이야기" : "F   서릿발 장군에게 맞서기", Talk);
                if (sulking && Time.time >= nextMope) { nextMope = Time.time + Random.Range(9f, 15f); Play(Random.value < 0.6f ? "Sad" : "No"); }
                return;
            }
            // 얼음 갑옷 자람 · 냉기 녹음
            if (Time.time >= nextRegen) { nextRegen = Time.time + FrostGeneralMath.RegenInterval(phase2); SetArmor(FrostEvent.Regen); }
            if (chill > 0 && Time.time >= nextMelt) { chill = FrostGeneralMath.Melt(chill); nextMelt = Time.time + FrostGeneralMath.ChillMeltSeconds; }
            // 2단계: 한파 호령
            if (!phase2 && FrostGeneralMath.Phase2(stats.currentHealth, stats.maxHealth))
            {
                phase2 = true;
                foreach (var id in new[] { "FROST_SHOUT", "FROST_BLIZZARD", "FROST_RAIN" }) { var k = SkillLibrary.Get(id); if (k != null && !ec.skills.Contains(k)) ec.skills.Add(k); }
                ec.moveSpeed *= 1.15f; var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.speed = ec.moveSpeed;
                Quests.AnnounceNow("2단계 — 한파 호령", "노역장의 공기가 얼어붙는다!"); ThirdPersonCamera.Shake(0.3f, 1f);
                var shout = SkillLibrary.Get("FROST_SHOUT"); if (shout != null && !ec.Busy && !stats.InClash) ec.Attack(shout, player);
            }
            // 필살기(25%): 뜸 들인 뒤 한 번
            var glacier = SkillLibrary.Get("FROST_GLACIER");
            if (!usedGlacier && glacier != null && FrostGeneralMath.GlacierReady(stats.currentHealth, stats.maxHealth))
            {
                if (glacierAt < 0f) { glacierAt = Time.time + 1.4f; Toast.Show(BattleMode ? "서릿발 장군: 이 알현실을 통째로 얼려 주마…!" : "서릿발 장군: 이 노역장을 통째로 얼려 주마…!"); ThirdPersonCamera.Shake(0.25f, 1.3f); Play("Shout"); }
                else if (Time.time >= glacierAt && !ec.Busy && !stats.InClash) { ec.Attack(glacier, player); usedGlacier = true; }
            }
            if (Time.time >= nextLine) { nextLine = Time.time + Random.Range(11f, 16f); var pool = BattleMode ? BattleLines : Lines; Toast.Show(pool[Random.Range(0, pool.Length)]); }
        }
        void Intro()
        {
            introDone = true; var ui = UI.UIRoot.Instance; if (ui == null) { RequestFight(); return; }
            if (ui.StartDialogue(FrostGeneralStory.Intro(this))) { talking = true; ec.Hold(); } else RequestFight();
        }
        void Talk()
        {
            var ui = UI.UIRoot.Instance; if (ui == null) return;
            if (ui.StartDialogue(sulking ? FrostGeneralStory.Sulk(this) : FrostGeneralStory.Rechallenge(this))) talking = true;
        }
        public void Play(string state)
        {
            if (anim == null || anim.runtimeAnimatorController == null || !anim.HasState(0, Animator.StringToHash(state))) return;
            anim.CrossFadeInFixedTime(state, 0.15f);
        }

        void OnDefeated()
        {
            defeated = true; fighting = false; ec.showBossBar = false;
            Vector3 p = transform.position + Vector3.up * 0.8f; bool first = !EverDefeated;
            if (!BattleMode && Quests.Log.IsActive(Quests.FrostKey) && !EmperorDuck.HasItem("frost_key")) ItemPickup.Spawn("frost_key", 1, p);
            ItemPickup.Spawn("frost_shard", first ? 3 : Random.Range(1, 3), p);
            if (first) ItemPickup.Spawn("potion_blue", 2, p);
            EmperorDuck.Mark(Quests.FrostDefeated);
            if (BattleMode) { Defeated?.Invoke(); return; }
            Quests.AnnounceNow("서릿발 장군을 꺾었다!", Quests.Log.IsActive(Quests.FrostKey) ? "서릿발 열쇠를 간수 하프에게" : "얼음 갑옷이 산산이 깨졌다");
            var ci = CastleInterior.Instance; if (ci != null) ci.StartCoroutine(Afterwards(ci));
        }
        static IEnumerator Afterwards(CastleInterior ci)
        {
            float t = 0f; while (t < 2.2f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            var ui = UI.UIRoot.Instance; if (ui == null || !ui.StartDialogue(FrostGeneralStory.Defeat())) Toast.Show("서릿발 장군: …흥. 명령이니까 비켜 주는 거다.");
            t = 0f; while (t < 4f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            if (Current != null) Destroy(Current.gameObject);
            ci.SpawnFrostGeneral();
        }
    }
}
