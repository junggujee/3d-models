using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 천상국 황제 「황제오리 콰과광」(뇌황 — 콰르릉 대공의 형, blender/build_emperor_duck.py → Models/EmperorDuck.fbx, 프리팹 EmperorDuck = enemyPrefabs 이름으로).
    /// SkyKingdom 이 메인홀 대계단 아래(Mark_Emperor)에 세움 — 평소엔 플레이어 편(F 대화 Story/EmperorDuckStory), 「뇌정의 시련」을 받으면 메인홀 바닥에서 전투.
    ///  · 하프프 연계(사용자 지정): 하프국 ↔ 천상국 적대 · 고래국 ↔ 천상국 동맹. 여왕의 동맹 제안 친서 → "우리 친구 고래국을 반파시킨 하프국이…" 시련 → 이기면 동맹 보류 + 조건(고래 포로 석방) 답신 + 뇌황의 흰 깃
    ///  · "오"번"리"개"오"공"리"격(EMP_ORIBEON): 먹구름 + 낙뢰 줄기 십자 → 대각선 → 별(EmperorDuckMath.Pattern) · 끼룩 천벌(EMP_KIRUK): 반드시 합(파란 코인) — 지면 World/EmperorJudgment 컷신, 체력 1
    ///  · 기술(EMP_*)은 모두 감전(스킬을 쓸 때 강도×10% 확률로 1.2초 경직 + 스킬 실패 — StatusEffects/ShockEffect)
    ///  · 뇌운 0~6(Crafting/EmperorDuckMath): 민미 감전 실패 +2 · 첫 적중 +1 · 합 승리 +1 · 합 패배 -1 · 경직 0 → 2개마다 최종 위력 +1 · 4 이상 감전 강도 +1 · 6 과충전(코인 +1)
    ///  · 50% 「폭풍의 황제」: 번개 회오리 · 뇌정 강림 추가 + 7초마다 낙뢰 3개(예고 1.1초) · 25% 필살기 「천벌 — 뇌황의 심판」(민미 감전 강도만큼 더 셈)
    ///  · 황제의 일갈: 가까이서 휘두르면 홀로 막기 → 완벽 방어면 EMP_SCEPTER 반격 · 10m 밖이면 번개 깃 화살
    ///  · 쓰러지면 털썩(Death) → 잠시 뒤 SkyKingdom 이 다시 세우고(평화) 승리 대화가 바로 열림
    /// </summary>
    [RequireComponent(typeof(EnemyCombatController))]
    public class EmperorDuck : MonoBehaviour
    {
        public const string MetId = "emperor_met", LetterReadId = "emperor_letter_read", TrialWonId = "emperor_trial_won";
        public static bool TrialWon => Quests.Log.IsDone(TrialWonId);
        public static bool LetterRead => Quests.Log.IsDone(LetterReadId);
        /// <summary>방금 시련에서 졌다(다시 선 황제가 승리 대화를 바로 엶).</summary>
        public static bool JustLost;
        public static EmperorDuck Current { get; private set; }
        public static void Mark(string id) { if (!Quests.Log.IsDone(id)) { Quests.Log.Accept(id); Quests.Log.Complete(id); } }

        EnemyCombatController ec; EnemyBrain brain; CharacterStats stats; SkillExecutor exec; Animator anim; DefenseController def; SkyKingdom kingdom;
        Transform home, player; CharacterStats playerStats; StatusEffectManager playerStatus; Quaternion homeRot; Vector3 homePos;
        bool talking, pendingFight, fighting, defeated, phase2, usedJudgment, hitThisSkill, counterArmed, greeted; int storm, judgmentBonus;
        float judgmentAt = -1f, nextLine, nextGuard, nextBolt, nextStrike, flashT; Light flash;
        readonly List<(Vector3 at, float when, TelegraphIndicator tele)> strikes = new();
        public int Storm => storm;
        public bool Fighting => fighting && !defeated;
        static readonly string[] Lines =
        {
            "황제오리: 콰과광!! 짐의 번개 앞에 고개를 숙이라오리!", "황제오리: 하프국 털복숭이 주제에 제법이구나오리…!", "황제오리: 천상국의 하늘은 짐의 것이니라오리!",
            "황제오리: 찌릿하냐오리? 그것이 고래국을 짓밟은 값이니라!", "황제오리: 뇌정의 시련은 아직 끝나지 않았느니라오리!",
        };
        static readonly string[] Phase1 = { "EMP_THRUST", "EMP_SWEEP", "EMP_HAMMER", "EMP_BOLT", "EMP_ORIBEON" };
        // "오"번"리"개"오"공"리"격 — 시전 순간의 자리·방향에 고정한 낙뢰 줄기 + 먹구름 · 끼룩 천벌(반드시 합) 창
        Vector3 oriPos; Quaternion oriRot = Quaternion.identity; OribeonStorm oriStorm; Transform tipBone; Vector3 tipLocal; AttackContext kirukCtx; float kirukEnd, nextKiruk, kirukForceUntil; bool kirukForcing; TelegraphIndicator kirukTele;

        public void Setup(SkyKingdom k, Transform homeT)
        {
            Current = this; kingdom = k; home = homeT; homePos = transform.position; homeRot = transform.rotation;
            ec = GetComponent<EnemyCombatController>(); brain = GetComponent<EnemyBrain>(); stats = GetComponent<CharacterStats>(); exec = GetComponent<SkillExecutor>(); anim = GetComponentInChildren<Animator>(); def = GetComponent<DefenseController>();
            stats.displayName = "황제오리 콰과광"; stats.attribute = SkillAttribute.Yellow; ec.isBoss = true; ec.bossEmblem = "EmperorDuck"; ec.kind = "EmperorDuck";
            int pl = Experience.Instance != null ? Experience.Instance.level : 1; ec.SetLevel(Mathf.Max(12, pl + 3));
            ec.skills = new List<SkillDefinition>(); foreach (var id in Phase1) { var sk = SkillLibrary.Get(id); if (sk != null) ec.skills.Add(sk); } if (ec.skills.Count > 0) ec.basicSkill = ec.skills[0];
            stats.Died += OnDefeated; ec.customTelegraph = CustomTelegraph;
            if (exec != null) { exec.SkillStarted += OnSkillStarted; exec.CoinAttacked += OnCoin; exec.SkillFinished += (s, done) => { if (judgmentBonus != 0) { judgmentBonus = 0; Refresh(); } if (oriStorm != null) { oriStorm.End(); oriStorm = null; } }; }
            Seaside.GlowLamps(gameObject);
            foreach (var b in GetComponentsInChildren<Transform>(true)) if (b.name == "wing.R" || b.name == "wing_R") { tipBone = b; tipLocal = b.InverseTransformPoint(transform.TransformPoint(TipRest)); break; }   // 기본 자세에서 삼지창 끝을 뼈에 묶어 둠
            flash = new GameObject("BoltFlash").AddComponent<Light>(); flash.transform.SetParent(transform, false); flash.transform.localPosition = new Vector3(-0.9f, 3.2f, 0.2f);
            flash.type = LightType.Point; flash.color = LightningFx.Sky; flash.range = 16f; flash.intensity = 0f;
            Peace(); Refresh();
        }
        void OnDestroy() { if (Current == this) Current = null; foreach (var s in strikes) if (s.tele) s.tele.Hide(); if (oriStorm != null) oriStorm.Kill(); }
        void OnEnable() { ClashManager.ClashEnded += OnClashEnded; DefenseController.AnyGuardResolved += OnGuardResolved; CharacterStats.AnyStaggerBroken += OnStaggerBroken; SkillExecutor.AnyShocked += OnAnyShocked; }
        void OnDisable() { ClashManager.ClashEnded -= OnClashEnded; DefenseController.AnyGuardResolved -= OnGuardResolved; CharacterStats.AnyStaggerBroken -= OnStaggerBroken; SkillExecutor.AnyShocked -= OnAnyShocked; if (playerStats != null) playerStats.Damaged -= OnPlayerDamaged; }

        // ── 뇌운
        void Charge(StormEvent e)
        {
            if (!fighting) return; int before = storm; storm = EmperorDuckMath.Storm(storm, e, phase2); if (storm == before) return; Refresh();
            if (storm > before) SparkBurst.Spawn(transform.position + Vector3.up * 3.2f, Vector3.up, 6 + storm * 3, 3.5f, LightningFx.Sky);
            if (EmperorDuckMath.Overcharged(storm) && before < storm) Quests.AnnounceNow("뇌운 과충전!", "황제의 다음 기술 코인 +1");
        }
        void Refresh()
        {
            stats.equipFinalPower = EmperorDuckMath.FinalPowerBonus(storm) + judgmentBonus;
            stats.epithet = fighting ? $"천상국의 뇌황 · 뇌운 {EmperorDuckMath.Gauge(storm)}" : TrialWon ? "천상국의 뇌황 · 고래국의 벗" : "천상국의 뇌황(雷皇)";
        }
        void OnAnyShocked(SkillExecutor who, SkillDefinition s)
        {
            if (!fighting || who == null || playerStats == null || who.gameObject != playerStats.gameObject) return;
            Charge(StormEvent.PlayerShocked); Toast.Show(Random.value < 0.5f ? "황제오리: 찌릿하냐오리? 콰하하!" : "황제오리: 짐의 번개가 네 몸을 묶었느니라오리!");
        }
        void OnClashEnded(ClashOutcome o)
        {
            if (!fighting || o == null || exec == null || o.enemyAttack == null || o.enemyAttack.owner != exec) return;
            if (o.result == ClashResult.EnemyWin) Charge(StormEvent.ClashWin); else if (o.result == ClashResult.PlayerWin) Charge(StormEvent.ClashLose);
            if (o.enemyAttack.skill != null && o.enemyAttack.skill.mustClash)
            {
                kirukCtx = null; kirukForcing = false; if (kirukTele) kirukTele.Hide();
                if (o.result == ClashResult.PlayerWin) { Toast.Show("황제오리: 끼… 끼룩?! 짐의 천벌을 받아치다니오리!!"); Quests.AnnounceNow("천벌을 받아쳤다!", "파란 코인을 이겼다"); }
                else
                {
                    if (o.mustClashBump) { Toast.Show("황제오리: 비겼다고? 천벌은 비기지 않느니라오리! (위력 +1 — 강제 승리)"); Quests.AnnounceNow("천벌 위력 +1", "비기면 황제의 강제 승리"); }
                    if (playerStats != null) EmperorJudgment.Play(this, playerStats, o.enemyAttack);
                }
            }
        }
        /// <summary>강제 합 진행(true = 이번 프레임은 여기서 끝).</summary>
        bool KirukForceTick()
        {
            if (playerStats == null || !playerStats.IsAlive || kirukCtx.cancelled) { kirukCtx = null; kirukForcing = false; if (kirukTele) kirukTele.Hide(); return false; }
            var px = playerStats.GetComponent<SkillExecutor>();
            if (!kirukForcing)
            {
                if (Time.time < kirukEnd - EmperorDuckMath.KirukForceLead) return false;
                kirukForcing = true; kirukForceUntil = Time.time + EmperorDuckMath.KirukForceGrace; if (exec) exec.Held = true;   // 천벌 코인을 붙잡아 둠
                Vector3 to = transform.position - player.position; to.y = 0; if (to.sqrMagnitude > 0.01f) player.rotation = Quaternion.LookRotation(to);
                Toast.Show("반드시 합! — 파란 코인이 민미를 끌어당긴다"); Quests.AnnounceNow("강제 합", "천벌은 피할 수 없다 — 합으로 이겨라!");
                var cm = playerStats.GetComponent<CombatManager>();
                if (px != null && cm != null && (!px.IsExecuting || px.CanCancel)) { if (px.IsExecuting) px.Interrupt(); px.UseSkill(cm.SlotSkill(0)); }
            }
            var pa = px != null ? px.CurrentAttack : null;
            if (pa != null && pa.HitboxOpen && !pa.clashed && pa.skill != null && pa.skill.MeleeClashable)
            {
                var kc = kirukCtx; kirukForcing = false; if (exec) exec.Held = false;
                ClashManager.Instance.Resolve(pa, kc); return true;   // 결과는 OnClashEnded
            }
            if (Time.time >= kirukForceUntil)
            {
                var kc = kirukCtx; kirukCtx = null; kirukForcing = false; if (exec) exec.Held = false; if (kirukTele) kirukTele.Hide();
                Toast.Show("황제오리: 합도 못 치느냐오리! (합 기권 — 패배)"); EmperorJudgment.Play(this, playerStats, kc); return true;
            }
            return true;
        }

        void OnStaggerBroken(CharacterStats who) { if (who == stats && fighting) { storm = EmperorDuckMath.Storm(storm, StormEvent.Staggered, phase2); Refresh(); Toast.Show("뇌운이 흩어졌다! (황제 경직)"); } }
        void OnPlayerDamaged(float amount, Vector3 a, Vector3 b)
        {
            if (!fighting || exec == null || !exec.IsExecuting) return;
            if (!hitThisSkill) { hitThisSkill = true; Charge(StormEvent.Hit); }
            if (playerStatus != null && EmperorDuckMath.ShockBonus(storm) > 0) playerStatus.Apply(StatusType.Shock, new StatusAmount(EmperorDuckMath.ShockBonus(storm), 0));   // 뇌운 4+ : 감전 강도 +1
        }
        void OnGuardResolved(DefenseController who, bool perfect, int guardPower, int attackPower)
        {
            if (who != def || !counterArmed || !fighting || !stats.IsAlive) return;
            counterArmed = false;
            if (!perfect) { Toast.Show("황제오리: 오리… 무거운 일격이로구나!"); return; }
            Toast.Show($"황제오리: 무엄하다오리!! (방어 {guardPower} > 공격 {attackPower}) — 황제의 일갈!");
            var c = SkillLibrary.Get("EMP_SCEPTER"); if (c != null && player != null) { stats.Guarding = false; ec.Attack(c, player); }
        }
        bool PlayerSwinging() => playerStats != null && playerStats.TryGetComponent<SkillExecutor>(out var px) && px.IsExecuting && px.Phase != SkillPhase.Recovery;

        void OnSkillStarted(SkillDefinition s)
        {
            hitThisSkill = false; if (s == null || !fighting) return;
            if (EmperorDuckMath.Overcharged(storm)) { exec.GrantExtraCoins(1); storm = EmperorDuckMath.OverchargeKeep; Refresh(); Toast.Show($"황제오리: 과충전이다오리!! ({s.skillName} 코인 +1)"); }
            if (s.skillId == "EMP_JUDGMENT")
            {
                int sp = playerStatus != null && playerStatus.Shock.Active ? playerStatus.Shock.Potency : 0;
                judgmentBonus = EmperorDuckMath.JudgmentBonus(sp, storm); storm = phase2 ? EmperorDuckMath.Phase2Floor : 0; Refresh();
                Toast.Show($"황제오리: 천벌을 받으라오리!!! (최종 위력 +{judgmentBonus})");
            }
            if (s.skillId == "EMP_SMITE" || s.skillId == "EMP_JUDGMENT" || s.skillId == "EMP_ORIBEON") flashT = 1.2f;
            if (s.skillId == "EMP_ORIBEON") Toast.Show("황제오리: 하늘이여, 먹구름을 모으라오리! \"오\"번\"리\"개\"오\"공\"리\"격!!");
            else if (s.mustClash) { Quests.AnnounceNow("반드시 합! — 파란 코인", "방어·회피 불가. 코인이 빛나는 동안 합을 쳐서 이겨라!"); Toast.Show("황제오리: 끼룩으로 얼룩진 주둥이… 받아 보아라오리!"); }
            else if (Random.value < 0.45f) Toast.Show($"황제오리: {s.skillName}!");
        }
        /// <summary>코인마다: 뇌정 강림은 창끝에 하늘의 번개가 꽂힘 · 천벌은 메인홀 둘레에 낙뢰가 쏟아짐 · 벼락 내려찍기는 앞 땅에 번개.</summary>
        void OnCoin(AttackContext ctx)
        {
            var s = ctx != null ? ctx.skill : null; if (s == null) return;
            Vector3 fwd = transform.forward; fwd.y = 0; fwd.Normalize();
            if (s.skillId == "EMP_ORIBEON") { OribeonWave(ctx); return; }
            if (s.mustClash)
            {
                kirukCtx = ctx; kirukEnd = Time.time + EmperorDuckMath.KirukWindow; flashT = 0.8f;
                SparkBurst.Spawn(transform.position + Vector3.up * 3.4f, Vector3.up, 60, 6f, new Color(0.35f, 0.65f, 1f));
                if (kirukTele) kirukTele.Hide(); kirukTele = TelegraphIndicator.Show(transform, Vector3.zero, 2.6f / Mathf.Max(0.01f, transform.localScale.x), EmperorDuckMath.KirukWindow, new Color(0.3f, 0.6f, 1f, 0.55f));
                Toast.Show("파란 코인이 빛난다 — 지금 합을 쳐라!"); return;
            }
            if (s.skillId == "EMP_SMITE") LightningFx.Strike(transform.position + fwd * 0.4f - transform.right * 1.1f + Vector3.up * 3.6f, 14f, 0.4f);
            else if (s.skillId == "EMP_HAMMER") LightningFx.Strike(transform.position + fwd * 2.4f, 10f, 0.3f);
            else if (s.skillId == "EMP_JUDGMENT")
                for (int k = 0; k < 9; k++) { float a = k * 40f * Mathf.Deg2Rad; float r = k == 0 ? 0f : Random.Range(2f, 6.5f); LightningFx.Strike(transform.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 16f, k == 0 ? 0.6f : 0.35f); }
        }

        /// <summary>예고를 직접 그림: "오"번"리"개"오"공"리"격 = 먹구름 + 첫 줄기(십자) 예고, 끼룩 천벌 = 파란 원.</summary>
        bool CustomTelegraph(SkillDefinition s)
        {
            if (s.skillId == "EMP_ORIBEON")
            {
                oriPos = transform.position; Vector3 f = transform.forward; f.y = 0; oriRot = Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward);
                if (oriStorm != null) oriStorm.Kill(); oriStorm = OribeonStorm.Begin(transform, oriPos, oriRot, TridentTip);
                TelegraphWave(0, s.windup + s.HitTime(0)); return true;
            }
            if (s.mustClash) { kirukTele = TelegraphIndicator.Show(transform, Vector3.zero, 2.6f / Mathf.Max(0.01f, transform.localScale.x), s.windup, new Color(0.3f, 0.6f, 1f, 0.45f)); return true; }
            return false;
        }
        Vector3 OriWorld(float x, float z) => oriPos + oriRot * new Vector3(x, 0f, z);
        /// <summary>낙뢰 줄기 예고: 선분마다 노란 직사각형(TelegraphIndicator.ShowLine — 줄기 시작점에 둔 받침).</summary>
        void TelegraphWave(int wave, float seconds)
        {
            foreach (var g in EmperorDuckMath.Pattern(wave))
            {
                Vector3 a = OriWorld(g.ax, g.az), b = OriWorld(g.bx, g.bz), d = b - a; d.y = 0; float len = d.magnitude; if (len < 0.1f) continue;
                var pv = new GameObject("OribeonLine").transform; pv.position = a + Vector3.up * 0.03f; pv.rotation = Quaternion.LookRotation(d / len);
                TelegraphIndicator.ShowLine(pv, len, EmperorDuckMath.PatternWidth, seconds, new Color(1f, 0.85f, 0.25f, 0.5f)); Destroy(pv.gameObject, seconds + 0.7f);
            }
        }
        /// <summary>삼지창 끝(오른 날개 뼈에 묶음 — 뼈가 없으면 기본 자세 자리).</summary>
        Vector3 TridentTip() => tipBone ? tipBone.TransformPoint(tipLocal) : transform.TransformPoint(TipRest);
        static readonly Vector3 TipRest = new Vector3(0.94f, 2.85f, 0.22f);   // build_emperor_duck.py 삼지창 가운데 날 끝(×S 1.24, Blender → Unity 좌우·앞뒤)
        /// <summary>코인 하나 = 삼지창 동작 하나 = 줄기 무리 하나: 0 내려찍기 → 십자 · 1 휘두르기 → 대각선(차례로) · 2 크게 → 별. 판정·연출은 OribeonStorm(줄기가 땅에 닿는 순간 ApplyHit), 다음 무리 예고.</summary>
        void OribeonWave(AttackContext ctx)
        {
            int stage = EmperorDuckMath.OriStage(ctx.coinIndex);
            if (oriStorm != null) oriStorm.Strike(ctx, exec.resolver, stats);
            ThirdPersonCamera.Shake(0.2f, 0.3f); flashT = stage == 2 ? 1.2f : 0.7f;
            var s = ctx.skill; int next = ctx.coinIndex + 1;
            if (next < exec.TotalCoins) TelegraphWave(EmperorDuckMath.OriStage(next), Mathf.Max(0.6f, Mathf.Max(s.attackInterval, s.HitTime(ctx.coinIndex) + s.activeWindow) - s.HitTime(ctx.coinIndex) + s.HitTime(next)));
        }

        /// <summary>평화: 플레이어 편(맞지 않음) · 보스바 끔 · 제자리.</summary>
        void Peace()
        {
            fighting = false; stats.team = Team.Player; ec.showBossBar = false;
            if (brain != null) { brain.aggroRange = 0f; brain.externalIdle = true; brain.home = null; }
        }
        /// <summary>대화에서 "시련을 받겠다" — 대화창이 닫히면 전투.</summary>
        public void RequestFight() { pendingFight = true; }
        void StartFight()
        {
            pendingFight = false; fighting = true; stats.team = Team.Enemy; ec.showBossBar = true; stats.ResetStats(); phase2 = false; usedJudgment = false; judgmentAt = -1f;
            ec.skills.Clear(); foreach (var id in Phase1) { var sk = SkillLibrary.Get(id); if (sk != null) ec.skills.Add(sk); }
            if (brain != null) { brain.personality = EnemyPersonality.Boss; brain.aggroRange = 30f; brain.externalIdle = false; brain.home = home; brain.leash = 14f; }
            Quests.AnnounceNow("⚡  뇌정의 시련 — 황제오리 콰과광  ⚡", "그러면 번개로 증명하오리!");
            ThirdPersonCamera.Shake(0.35f, 0.8f); LightningFx.Strike(transform.position, 18f, 0.6f); flashT = 1f;
            nextLine = Time.time + 9f; nextStrike = 0f; storm = 0; judgmentBonus = 0; Refresh(); nextKiruk = Time.time + EmperorDuckMath.KirukFirstAt; kirukCtx = null;
        }

        void Update()
        {
            if (flashT > 0f) { flashT -= Time.unscaledDeltaTime; flash.intensity = Mathf.Max(0f, flashT) * 9f * (Mathf.PerlinNoise(Time.unscaledTime * 30f, 3f) > 0.4f ? 1f : 0.2f); } else if (flash) flash.intensity = 0f;
            if (defeated || !stats.IsAlive) return;
            if (UIState.Paused) { if (anim != null) anim.updateMode = AnimatorUpdateMode.UnscaledTime; return; }
            if (anim != null) anim.updateMode = AnimatorUpdateMode.Normal;
            if (talking) talking = false;
            if (pendingFight) { StartFight(); return; }
            if (player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform;
                if (p.TryGetComponent(out playerStats)) playerStats.Damaged += OnPlayerDamaged; p.TryGetComponent(out playerStatus);
            }
            float d = Vector3.Distance(player.position, transform.position);
            if (!fighting) { PeaceUpdate(d); return; }
            if (playerStats != null && !playerStats.IsAlive) { EndTrialLost(); return; }
            if (EmperorJudgment.Running) return;   // 천벌 컷신 중
            // 끼룩 천벌(사용자 명세 — 반드시 합): 파란 코인이 빛나는 동안 합이 없으면 창이 닫히기 직전 「강제 합」 — 민미가 저절로 기본 공격을 휘둘러 합이 열림.
            //   연출은 합 판정이 끝난 뒤(OnClashEnded)에만. 휘두를 수 없으면(경직·감전 실패) 합 기권 = 패배로 처리.
            if (kirukCtx != null && !kirukCtx.clashed && !stats.InClash) { if (KirukForceTick()) return; }
            var kiruk = SkillLibrary.Get("EMP_KIRUK");
            if (kiruk != null && Time.time >= nextKiruk && !ec.Busy && !stats.InClash && d < EmperorDuckMath.KirukRange)
            { nextKiruk = Time.time + EmperorDuckMath.KirukCooldown; ec.Attack(kiruk, player); }
            // 2단계 「폭풍의 황제」
            if (!phase2 && stats.currentHealth <= stats.maxHealth * EmperorDuckMath.Phase2At)
            {
                phase2 = true; storm = Mathf.Max(storm, EmperorDuckMath.Phase2Floor); Refresh();
                foreach (var id in new[] { "EMP_STORM", "EMP_SMITE" }) { var k = SkillLibrary.Get(id); if (k != null && !ec.skills.Contains(k)) ec.skills.Add(k); }
                ec.moveSpeed *= 1.12f; var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.speed = ec.moveSpeed;
                Quests.AnnounceNow("2단계 — 폭풍의 황제", "콰과과광!!! 하늘이여, 짐의 분노를 내리라오리!"); ThirdPersonCamera.Shake(0.3f, 1f); flashT = 1.4f;
                LightningFx.Strike(transform.position + Vector3.up * 3.5f, 18f, 0.7f); nextStrike = Time.time + 2.5f;
            }
            if (phase2) StrikeUpdate();
            // 필살기(25%)
            var judgment = SkillLibrary.Get("EMP_JUDGMENT");
            if (!usedJudgment && judgment != null && stats.currentHealth <= stats.maxHealth * EmperorDuckMath.JudgmentAt)
            {
                if (judgmentAt < 0f) { judgmentAt = Time.time + 1.4f; Toast.Show("황제오리: 하늘이여… 천벌을 내리소서오리!!"); ThirdPersonCamera.Shake(0.25f, 1.3f); Play("Thunder"); }
                else if (Time.time >= judgmentAt && !ec.Busy && !stats.InClash) { ec.Attack(judgment, player); usedJudgment = true; }
            }
            // 황제의 일갈: 가까이서 휘두르면 막기(9초마다)
            if (!ec.Busy && !stats.Guarding && Time.time >= nextGuard && d < EmperorDuckMath.GuardRange && PlayerSwinging())
            { nextGuard = Time.time + EmperorDuckMath.GuardCooldown; counterArmed = true; ec.Guard(player, EmperorDuckMath.GuardSeconds); Toast.Show("황제오리: 무엄하다오리!"); }
            // 멀면 번개 깃 화살 먼저
            if (!ec.Busy && !stats.InClash && Time.time >= nextBolt)
            {
                var bolt = SkillLibrary.Get("EMP_BOLT");
                if (bolt != null && EmperorDuckMath.PreferBolt(d, exec.IsReady(bolt))) { nextBolt = Time.time + EmperorDuckMath.BoltCooldown; ec.Attack(bolt, player); }
            }
            if (Time.time >= nextLine) { nextLine = Time.time + Random.Range(11f, 16f); Toast.Show(Lines[Random.Range(0, Lines.Length)]); }
        }
        /// <summary>2단계 낙뢰: 7초마다 민미 위 하나 + 둘레 둘(예고 원 1.1초 뒤 번개 · 반경 안이면 피해 + 감전 1/1).</summary>
        void StrikeUpdate()
        {
            if (Time.time >= nextStrike && !stats.InClash)
            {
                nextStrike = Time.time + EmperorDuckMath.StrikeInterval; float ph = Random.Range(0f, 6.28f);
                for (int k = 0; k < EmperorDuckMath.StrikeCount; k++)
                {
                    var (ox, oz) = EmperorDuckMath.StrikeOffset(k, EmperorDuckMath.StrikeCount, ph); Vector3 at = player.position + new Vector3(ox, 0f, oz);
                    if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = h.position;
                    strikes.Add((at, Time.time + EmperorDuckMath.StrikeDelay, TelegraphIndicator.Show(null, at + Vector3.up * 0.05f, EmperorDuckMath.StrikeRadius, EmperorDuckMath.StrikeDelay, new Color(0.4f, 0.8f, 1f, 0.45f))));
                }
                Toast.Show("황제오리: 내려라, 낙뢰여!");
            }
            for (int i = strikes.Count - 1; i >= 0; i--)
            {
                var s = strikes[i]; if (Time.time < s.when) continue; strikes.RemoveAt(i); if (s.tele) s.tele.Hide();
                LightningFx.Strike(s.at, 16f, 0.4f);
                if (playerStats == null || !playerStats.IsAlive || playerStats.Invulnerable) continue;
                Vector3 dd = playerStats.transform.position - s.at; dd.y = 0;
                if (dd.magnitude > EmperorDuckMath.StrikeRadius) continue;
                playerStats.TakeDamage(stats.Attack * 1.1f, s.at + Vector3.up, dd.normalized * 4f);
                if (playerStatus != null) playerStatus.Apply(StatusType.Shock, new StatusAmount(1, 1));
            }
        }

        void PeaceUpdate(float d)
        {
            if (d < 9f)
            {
                ec.Hold(); Vector3 to = player.position - transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 3f * Time.deltaTime);
                if (JustLost && d < 7f) { JustLost = false; Talk(); return; }
                if (!greeted) { greeted = true; Play("Thunder"); flashT = 0.9f; LightningFx.Strike(transform.position - transform.right * 1.1f + Vector3.up * 3.6f, 12f, 0.3f); Toast.Show(TrialWon ? "황제오리: 오, 번개를 견딘 하프국의 사신이로구나오리." : "콰과광!!! …누구냐오리, 짐의 메인홀에 하프국 털 냄새를 풍기는 자는!"); }
                if (d < 6f) Interaction.Offer(this, d, "F   황제오리 콰과광에게 알현", Talk);
            }
            else
            {
                if ((transform.position - homePos).sqrMagnitude > 1f) { ec.Approach(home); return; }
                ec.Hold(); transform.rotation = Quaternion.Slerp(transform.rotation, homeRot, 2f * Time.deltaTime);
            }
        }
        void Talk()
        {
            var ui = UI.UIRoot.Instance; if (ui == null) return;
            if (ui.StartDialogue(EmperorDuckStory.Build(this))) { talking = true; ec.Hold(); Play("Talk"); }
        }
        public void Play(string state)
        {
            if (anim == null || anim.runtimeAnimatorController == null || !anim.HasState(0, Animator.StringToHash(state))) return;
            anim.CrossFadeInFixedTime(state, 0.15f);
            if (state == "Thunder") { flashT = 0.9f; SparkBurst.Spawn(transform.position + Vector3.up * 3.4f, Vector3.up, 40, 6f, LightningFx.Sky); ThirdPersonCamera.Shake(0.12f, 0.4f); }
        }
        /// <summary>민미가 시련 중 쓰러짐: 황제는 평화로 돌아가 제자리.</summary>
        void EndTrialLost()
        {
            foreach (var s in strikes) if (s.tele) s.tele.Hide(); strikes.Clear();
            Peace(); stats.ResetStats(); storm = 0; judgmentBonus = 0; Refresh(); greeted = true;
        }

        void OnDefeated()
        {
            defeated = true; fighting = false; foreach (var s in strikes) if (s.tele) s.tele.Hide(); strikes.Clear();
            Mark(TrialWonId); JustLost = true;
            Quests.AnnounceNow("뇌정의 시련을 견뎌 냈다!", "황제오리 콰과광이 털썩 주저앉았다");
            Toast.Show("황제오리: 콰… 콰과광… 오리…"); LightningFx.Strike(transform.position, 16f, 0.5f);
            if (kingdom != null) kingdom.RespawnEmperor(5f);
        }

        // ── 이야기에서 부르는 것(Story/EmperorDuckStory)
        static Inventory Bag => GameManager.Instance != null && GameManager.Instance.player != null && GameManager.Instance.player.TryGetComponent<Inventory>(out var inv) ? inv : null;
        public static bool HasItem(string id) { var b = Bag; return b != null && b.Count(id) > 0; }
        public static void Give(string id, int n = 1)
        {
            var b = Bag; if (b == null) return; int left = b.Add(id, n);
            if (left > 0) ItemPickup.Spawn(id, left, b.transform.position + b.transform.forward * 0.8f + Vector3.up * 0.4f, 2f);
            var d = ItemDatabase.Get(id); Toast.Show($"얻음 — {(d != null ? d.name : id)}");
        }
        public static bool Take(string id) { var b = Bag; return b != null && b.Remove(id, 1); }
        /// <summary>
        /// 승리 대화 끝 보상(드랍표 — docs/EMPEROR_DUCK.md):
        /// 처음 = 답신(퀘스트 중일 때) + 뇌황의 흰 깃 + 뇌황의 작은 금관 + 금빛 삼지창 조각 + 뇌운 결정 3.
        /// 재대결 = 뇌운 결정 2~3 + 삼지창 조각 35% + 흰 깃 15% + 맹약 뒤에는 폭풍 망토 10%(없을 때) · 아니면 푸른 바람병.
        /// </summary>
        public static void GrantVictory(bool first)
        {
            if (first)
            {
                if (Quests.Log.IsActive(Quests.QueenLetter) && !HasItem("emperor_reply")) Give("emperor_reply");
                Give("thunder_plume"); Give("thunder_crown"); Give("trident_shard"); Give("thunder_crystal", 3); Mark("emperor_first_reward");
                return;
            }
            Give("thunder_crystal", Random.Range(2, 4));
            bool any = false;
            if (Random.value < 0.35f) { Give("trident_shard"); any = true; }
            if (Random.value < 0.15f) { Give("thunder_plume"); any = true; }
            if (Quests.Log.IsDone(Quests.TriplePact) && !Owns("storm_cape") && Random.value < 0.1f) { Give("storm_cape"); any = true; }
            if (!any) Give("potion_blue", 1);
        }
        /// <summary>가방 + 장착 중인 것까지.</summary>
        public static bool Owns(string id)
        {
            var b = Bag; if (b == null) return false;
            if (b.Count(id) > 0 || b.equippedWeapon == id) return true;
            foreach (var a in b.armor) if (a == id) return true;
            foreach (var a in b.artifacts) if (a == id) return true;
            return false;
        }
        public static bool FirstRewardGiven => Quests.Log.IsDone("emperor_first_reward");
    }
}
