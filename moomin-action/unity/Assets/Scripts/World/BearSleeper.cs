using UnityEngine;
using UnityEngine.AI;

namespace MoominAction
{
    /// <summary>
    /// 곰곰이의 동굴 마지막 방의 곰곰이(SleepyBear + EnemyCombatController.ConfigureBearBoss — 중간 보스).
    ///  · 잠: 짚더미 위에 옆으로 누워 쿨쿨(몸이 천천히 오르내림 · 머리 위 Z z z) · 플레이어 편(맞지 않음) · 보스바 끔 · F 대화(Story/BearStory)
    ///  · "겨울잠을 방해하지 마라 곰 자야한다 곰" → 다시 잠듦 → 선택지 "곰을 흔들어 깨운다" → 대화가 닫히면 전투(보스바 · 문장 Bear)
    ///  · "곰곰이를 쓰다듬기"(싸우기 전 잠든 곰 · 싸운 뒤 지친 곰 각각 한 번) → 곰꿀(bear_honey)
    ///  · 플레이어가 동굴을 나가거나 40m 넘게 멀어지면 체력을 채우고 다시 잠듦. 쓰러지면 기존 곰 드롭 → 지친 곰곰이(tired) → 10분 뒤 새로(BearCave.RespawnSeconds).
    /// </summary>
    [RequireComponent(typeof(EnemyCombatController))]
    public class BearSleeper : MonoBehaviour
    {
        EnemyCombatController ec; EnemyBrain brain; CharacterStats stats; NavMeshAgent agent; Animator anim;
        BearCave cave; Vector3 bed; Quaternion bedRot; Transform homeT, player, zzz; TextMesh[] zs;
        Quaternion visRot; Vector3 visPos, visScale;
        bool sleeping, talking, pendingFight, fighting, defeated, petted;
        public bool Tired { get; private set; }
        public bool Petted => petted;
        float nextLine;
        static readonly string[] Lines = { "곰곰이: 잠 깨운 값은 비싸다 곰!", "곰곰이: 으르르… 꿀 냄새도 안 나는데 왜 깨웠냐 곰!", "곰곰이: 한 대 맞고 같이 자자 곰!", "곰곰이: 하아암… 졸려서 더 세다 곰!" };

        public void Setup(BearCave c, Vector3 at, Quaternion rot, bool tired = false)
        {
            Tired = tired;
            cave = c; bed = at; bedRot = rot; ec = GetComponent<EnemyCombatController>(); brain = GetComponent<EnemyBrain>(); stats = GetComponent<CharacterStats>();
            agent = GetComponent<NavMeshAgent>(); anim = GetComponentInChildren<Animator>();
            ec.ConfigureBearBoss(); stats.epithet = tired ? "기진맥진" : "동굴 깊은 곳의 잠꾸러기";   // 기존 곰곰이 중간 보스 그대로
            int pl = Experience.Instance != null ? Experience.Instance.level : 1; ec.SetLevel(Mathf.Max(4, pl));
            homeT = new GameObject("BearBed").transform; homeT.SetPositionAndRotation(bed, bedRot); homeT.SetParent(c.transform, true);
            if (ec.visual != null) { visRot = ec.visual.localRotation; visPos = ec.visual.localPosition; visScale = ec.visual.localScale; }
            MakeZzz();
            if (!tired) stats.Died += OnDefeated;
            Sleep(true);
            if (tired) { foreach (var col in GetComponents<Collider>()) col.enabled = false; if (agent != null) agent.enabled = false; }
        }

        /// <summary>잠: 편 · 보스바 · 생각 끔, 체력 채움, 짚더미 자리로, 옆으로 누움.</summary>
        void Sleep(bool warp)
        {
            fighting = false; pendingFight = false; sleeping = true; stats.team = Team.Player; ec.showBossBar = false; stats.ResetStats();
            if (brain != null) { brain.aggroRange = 0f; brain.externalIdle = true; brain.home = null; }
            if (warp) { if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(bed); else transform.position = bed; transform.rotation = bedRot; }
            LieDown(true);
        }
        void LieDown(bool on)
        {
            var v = ec.visual; if (v == null || v == transform) return;
            if (anim != null) anim.speed = on ? 0.35f : 1f;
            if (zzz != null) zzz.gameObject.SetActive(on);
            v.localRotation = visRot; v.localPosition = visPos; v.localScale = visScale;
            if (!on) return;
            v.localRotation = Quaternion.AngleAxis(84f, Vector3.forward) * visRot;                     // 옆으로 눕기
            var rs = v.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            v.position += Vector3.up * (transform.position.y - b.min.y - 0.05f);                        // 바닥에 닿게
        }
        void MakeZzz()
        {
            zzz = new GameObject("Zzz").transform; zzz.SetParent(transform, false);
            Font f = null; try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { } if (f == null) try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            zs = new TextMesh[3];
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Z"); g.transform.SetParent(zzz, false); var t = g.AddComponent<TextMesh>(); t.text = i == 0 ? "Z" : "z"; t.fontSize = 64; t.characterSize = 0.05f + 0.02f * (2 - i);
                t.anchor = TextAnchor.MiddleCenter; t.color = new Color(0.85f, 0.92f, 1f); if (f != null) { t.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
                zs[i] = t;
            }
        }
        void AnimZzz()
        {
            if (zzz == null || !zzz.gameObject.activeSelf) return;
            var cam = Camera.main; float s = transform.lossyScale.y;
            for (int i = 0; i < zs.Length; i++)
            {
                float k = (Time.time * 0.45f + i / 3f) % 1f;
                zs[i].transform.position = transform.position + Vector3.up * (1.0f * s + k * 1.6f) + transform.right * (0.6f + Mathf.Sin(k * 6f + i) * 0.3f);
                if (cam != null) zs[i].transform.rotation = Quaternion.LookRotation(zs[i].transform.position - cam.transform.position);
                var c = zs[i].color; c.a = Mathf.Sin(k * Mathf.PI); zs[i].color = c;
            }
            if (ec.visual != null) ec.visual.localScale = visScale * (1f + 0.035f * Mathf.Sin(Time.time * 1.6f));   // 쿨쿨 숨
        }

        public void RequestFight() { if (!Tired) pendingFight = true; }
        /// <summary>쓰다듬기 — 곰이 기분 좋아서 곰꿀을 내줌(이 곰곰이한테서 한 번).</summary>
        public bool Pet()
        {
            if (petted) return false; petted = true;
            var gm = GameManager.Instance; if (gm == null || gm.player == null || !gm.player.TryGetComponent<Inventory>(out var inv)) return false;
            int left = inv.Add("bear_honey", 1, silent: true); if (left > 0) ItemPickup.Spawn("bear_honey", left, transform.position + Vector3.up);
            Quests.AnnounceNow("곰꿀을 얻었다!", "곰곰이가 기분 좋게 그르릉거린다");
            SparkBurst.Spawn(transform.position + Vector3.up * 1.2f, Vector3.up, 24, 3f, new Color(1f, 0.7f, 0.25f));
            return true;
        }
        void StartFight()
        {
            pendingFight = false; sleeping = false; fighting = true; LieDown(false);
            stats.team = Team.Enemy; ec.showBossBar = true;
            if (brain != null) { brain.personality = EnemyPersonality.Boss; brain.aggroRange = 22f; brain.externalIdle = false; brain.home = homeT; brain.leash = 30f; }
            if (anim != null && anim.HasState(0, Animator.StringToHash("Windup"))) anim.CrossFadeInFixedTime("Windup", 0.1f);
            ThirdPersonCamera.Shake(0.3f, 0.6f); SparkBurst.Spawn(transform.position + Vector3.up * 1.5f, Vector3.up, 30, 5f, new Color(1f, 0.8f, 0.4f));
            Quests.AnnounceNow("겨울잠을 깨웠다!", "잠꾸러기 곰들의 대장 곰곰이"); Toast.Show("곰곰이: 으르르르… 겨울잠을 깨운 녀석은 용서 못 한다 곰!!"); nextLine = Time.time + 9f;
        }
        void OnDefeated()
        {
            defeated = true; if (zzz != null) zzz.gameObject.SetActive(false); cave?.BearDefeated();
            Toast.Show("곰곰이: 곰… 졌다 곰… 이제 진짜 겨울잠 잔다 곰… 쿠울…");
        }

        void Update()
        {
            if (defeated || !stats.IsAlive) return;
            if (talking) { if (!UIState.Paused) talking = false; else return; }
            if (UIState.Paused) return;
            if (pendingFight) { StartFight(); return; }
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            float d = Vector3.Distance(player.position, transform.position);
            if (fighting)
            {
                if (d > 40f || !BearCave.Inside(player.position)) { Sleep(true); return; }
                if (Time.time >= nextLine) { nextLine = Time.time + Random.Range(10f, 15f); Toast.Show(Lines[Random.Range(0, Lines.Length)]); }
                return;
            }
            ec.Hold(); AnimZzz();
            if (d < 5.5f * Mathf.Max(1f, transform.lossyScale.y * 0.6f)) Interaction.Offer(this, d, Tired ? "F   지친 곰곰이 살펴보기" : "F   곰곰이 살펴보기", Talk);
        }
        void Talk()
        {
            var ui = UI.UIRoot.Instance; if (ui == null) return;
            if (ui.StartDialogue(Tired ? BearStory.Tired(this) : BearStory.Sleeping(this))) talking = true;
        }
        void OnDestroy() { if (homeT != null) Destroy(homeT.gameObject); }
    }
}
