using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 서릿발의 반란 난전의 아군(World/RebellionBattle 이 만듦): 탈출한 돌고래 · 간수 하프 · 여왕 근위병.
    ///  · 팀 Player CharacterStats + Pet 레이어 콜라이더 → 반란군(적) 공격이 맞음(플레이어 공격은 같은 팀이라 안 맞음)
    ///  · 가장 가까운 반란군(FindFoe)에게 달려가(돌고래 = 통통 뛰기, 하프 = 종종걸음) 박치기 · 몸통 박치기 — 피해·간격 = RebellionMath.AllyDamage/Interval
    ///  · 체력이 0 이면 쓰러짐 → 잠시 뒤 반란군에게 끌려감(사라짐) = Fell
    ///  · Leave(출구): 이긴 뒤 바다 쪽 문으로 신나게 몰려가 사라짐
    /// NavMesh 없이 움직임(땅은 아래로 쏜 레이, 벽은 앞으로 쏜 레이로 옆으로 비킴) — 돌고래 죄수(DolphinPrisoner)와 같은 방식.
    /// </summary>
    public class SkirmishAlly : MonoBehaviour
    {
        public static readonly List<SkirmishAlly> All = new();
        /// <summary>둘레에서 가장 가까운 살아 있는 반란군(장군 포함) — RebellionBattle 이 정함.</summary>
        public static System.Func<Vector3, CharacterStats> FindFoe;
        public RebellionMath.Ally kind; public CharacterStats Stats { get; private set; }
        public bool Down { get; private set; }
        public event System.Action<SkirmishAlly> Fell;
        Animator anim; CharacterStats foe; float nextLook, nextAttack, strikeAt = -1f, hopPhase, speed, reach, squash, leaveUntil = -1f;
        Vector3 baseScale, exit, home; bool hopper, leaving; int groundMask; float nextCheer;

        public void Setup(RebellionMath.Ally k, string name, int level)
        {
            kind = k; home = transform.position; hopper = k == RebellionMath.Ally.Dolphin; baseScale = transform.localScale;
            anim = GetComponentInChildren<Animator>(); speed = hopper ? 2.4f : 2.8f; reach = hopper ? 1.25f : 1.35f;
            nextAttack = Time.time + Random.Range(0.3f, 1.5f);
            groundMask = ~0; foreach (var n in new[] { "Player", "Enemy", "Pet" }) { int l = LayerMask.NameToLayer(n); if (l >= 0) groundMask &= ~(1 << l); }
            int pet = LayerMask.NameToLayer("Pet");
            if (pet >= 0) foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = pet;
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (!(c is CapsuleCollider)) c.enabled = false;   // NPC 의 CharacterController 등(우리가 직접 움직임)
            if (GetComponent<CapsuleCollider>() == null)                                                    // 돌고래 프리팹은 몸길이 캡슐이 이미 있음 — 그대로
            {
                var cap = gameObject.AddComponent<CapsuleCollider>(); float s = Mathf.Max(0.01f, transform.lossyScale.y);
                cap.height = 1.0f / s; cap.radius = 0.32f / s; cap.center = Vector3.up * 0.5f / s;
            }
            var rb = GetComponent<Rigidbody>(); if (rb == null) rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            Stats = GetComponent<CharacterStats>(); if (Stats == null) Stats = gameObject.AddComponent<CharacterStats>();
            Stats.team = Team.Player; Stats.displayName = name; Stats.hasSanity = false; Stats.attribute = SkillAttribute.Black;
            Stats.level = Mathf.Max(1, level); Stats.maxHealth = RebellionMath.AllyHealth(k, Stats.level); Stats.currentHealth = Stats.maxHealth; Stats.invulnerableTime = 0.2f;
            Stats.Damaged += OnHurt; Stats.Died += OnDied;
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Play(string s, float fade = 0.1f) { if (anim != null && anim.runtimeAnimatorController != null && anim.HasState(0, Animator.StringToHash(s))) anim.CrossFadeInFixedTime(s, fade); }
        string moving;
        /// <summary>걷기/서기: 조랭하프·고래 애니메이터는 Idle/Walk 상태 대신 Speed 로 섞는 Locomotion 블렌드 트리(MoominSetup) — 그 밖(Laugh 등)은 상태 이름.</summary>
        void Loop(string s)
        {
            if (moving == s) return; moving = s; if (anim == null) return;
            bool loco = s == "Walk" || s == "Idle";
            if (HasParam("Speed")) anim.SetFloat("Speed", s == "Walk" ? 1f : 0f);
            if (loco) Play("Locomotion", 0.15f); else Play(s, 0.15f);
            anim.speed = s == "Walk" ? 1.5f : 1f;
        }
        bool HasParam(string n) { if (anim == null || anim.runtimeAnimatorController == null) return false; foreach (var p in anim.parameters) if (p.name == n) return true; return false; }

        void Update()
        {
            if (UIState.Paused) { if (anim != null) anim.updateMode = AnimatorUpdateMode.UnscaledTime; return; }
            if (anim != null) anim.updateMode = AnimatorUpdateMode.Normal;
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 3f);
            if (Down) return;
            if (leaving) { Leaving(); return; }
            if (strikeAt > 0f && Time.time >= strikeAt) Strike();
            if (Time.time >= nextLook || foe == null || !foe.IsAlive) { nextLook = Time.time + 0.5f; foe = FindFoe != null ? FindFoe(transform.position) : null; }
            if (foe == null || !foe.IsAlive) { Cheer(); return; }
            Vector3 to = foe.transform.position - transform.position; to.y = 0; float d = to.magnitude;
            float want = reach + (foe.TryGetComponent<CharacterController>(out var fc) ? fc.radius : 0.35f) * foe.transform.lossyScale.x;
            if (d > want) MoveToward(foe.transform.position, speed);
            else
            {
                Face(foe.transform.position); Settle();
                if (Time.time >= nextAttack && strikeAt < 0f)
                {
                    nextAttack = Time.time + RebellionMath.AllyInterval(kind) * Random.Range(0.85f, 1.2f); strikeAt = Time.time + 0.33f;
                    moving = null; if (anim != null) anim.speed = 1f; Play(hopper ? "Attack1" : Random.value < 0.5f ? "Yes" : "No");
                }
            }
            Separate();
        }
        void Strike()
        {
            strikeAt = -1f; if (foe == null || !foe.IsAlive) return;
            Vector3 to = foe.transform.position - transform.position; to.y = 0; if (to.magnitude > reach + 1.2f) return;
            Vector3 hit = foe.transform.position + Vector3.up * 0.7f - to.normalized * 0.3f;
            float dmg = RebellionMath.AllyDamage(kind, Stats.level);
            foe.LoseHealth(dmg, "고래 박치기"); foe.AddStagger(dmg * RebellionMath.AllyStaggerRatio);   // 피해만 — 반란군은 박치기에 움찔하지 않음(움찔하면 고래 떼에 꼼짝 못 함)
            transform.position += to.normalized * 0.15f; squash = 1f;
            SparkBurst.Spawn(hit, -to.normalized + Vector3.up, 6, 3f, hopper ? new Color(0.55f, 0.82f, 1f) : new Color(1f, 0.85f, 0.5f));
        }
        /// <summary>노릴 병사가 없음(장군만 남음) — 제자리로 물러나 민미를 응원(돌고래 = 콩콩, 하프 = 웃음).</summary>
        void Cheer()
        {
            Vector3 d = home - transform.position; d.y = 0;
            if (d.magnitude > 1.2f) { MoveToward(home, speed); Separate(); return; }
            if (Time.time >= nextCheer) { nextCheer = Time.time + Random.Range(2.5f, 5f); moving = null; Play(hopper ? "Spout" : "Laugh"); }
            Idle();
        }
        void Idle()
        {
            Settle(); if (hopper) { hopPhase = 0f; SnapGround(0f); } else Loop("Idle");
        }
        void Settle() { if (!hopper) { if (moving == "Walk") Loop("Idle"); } else SnapGround(Mathf.Max(0f, Mathf.Sin(hopPhase)) * 0.06f); transform.localScale = Vector3.Scale(baseScale, Squash()); }
        Vector3 Squash() => new Vector3(1f + 0.12f * squash, 1f - 0.16f * squash, 1f + 0.06f * squash);

        void MoveToward(Vector3 at, float spd)
        {
            Vector3 dir = at - transform.position; dir.y = 0; if (dir.sqrMagnitude < 0.0001f) return; dir.Normalize();
            Vector3 chest = transform.position + Vector3.up * 0.5f;
            if (Physics.Raycast(chest, dir, out var wall, 0.7f, groundMask, QueryTriggerInteraction.Ignore) && Vector3.Angle(wall.normal, Vector3.up) > 50f)
                dir = Quaternion.Euler(0, (GetInstanceID() & 1) == 0 ? 70f : -70f, 0) * dir;
            Face(transform.position + dir);
            if (hopper)
            {
                hopPhase += Time.deltaTime * Mathf.PI / 0.34f; float up = Mathf.Abs(Mathf.Sin(hopPhase));
                transform.position += dir * spd * (0.4f + up) * Time.deltaTime; SnapGround(up * 0.3f);
                transform.localScale = Vector3.Scale(baseScale, new Vector3(1f - 0.06f * up, 1f + 0.1f * up, 1f));
            }
            else
            {
                transform.position += dir * spd * Time.deltaTime; SnapGround(0f); Loop("Walk");
                transform.localScale = Vector3.Scale(baseScale, Squash());
            }
        }
        void SnapGround(float lift)
        {
            Vector3 p = transform.position;
            if (Physics.Raycast(new Vector3(p.x, p.y + 1.5f, p.z), Vector3.down, out var h, 4f, groundMask, QueryTriggerInteraction.Ignore)) p.y = h.point.y + lift;
            transform.position = p;
        }
        void Separate()
        {
            foreach (var o in All)
            {
                if (o == this || o.Down) continue;
                Vector3 d = transform.position - o.transform.position; d.y = 0; float m = d.magnitude;
                if (m < 0.75f && m > 0.001f) transform.position += d / m * (0.75f - m) * 0.5f;
            }
        }
        void Face(Vector3 at) { Vector3 f = at - transform.position; f.y = 0; if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), 10f * Time.deltaTime); }

        void OnHurt(float amount, Vector3 at, Vector3 knock)
        {
            squash = 1f; strikeAt = -1f; if (Stats.IsAlive) { moving = null; Play(hopper ? "Hit" : "Surprised"); }
            Vector3 k = knock; k.y = 0; if (k.sqrMagnitude > 0.01f) transform.position += Vector3.ClampMagnitude(k, 1f) * 0.25f;
        }
        void OnDied()
        {
            Down = true; moving = null; Play(hopper ? "Death" : "Sad");
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
            Toast.Show(hopper ? $"{Stats.displayName}: 끼룩…! (반란군에게 붙잡혔다)" : $"{Stats.displayName}: 크윽… 여기까지인가…");
            StartCoroutine(Dragged());
            Fell?.Invoke(this);
        }
        System.Collections.IEnumerator Dragged()
        {
            float t = 0f; while (t < 1.6f) { if (!UIState.Paused) t += Time.deltaTime; yield return null; }
            SparkBurst.Spawn(transform.position + Vector3.up * 0.5f, Vector3.up, 10, 2.5f, new Color(0.7f, 0.85f, 1f));
            Destroy(gameObject);
        }

        /// <summary>이긴 뒤: 출구 쪽으로 몰려가 사라짐(돌고래 = 통통 신나게).</summary>
        public void Leave(Vector3 to, float delay)
        {
            if (Down) return; leaving = true; exit = to; leaveUntil = Time.time + delay + 10f; nextAttack = Time.time + delay;
            SparkBurst.Spawn(transform.position + Vector3.up * 0.5f, Vector3.up, 6, 2f, new Color(0.6f, 0.85f, 1f));
        }
        void Leaving()
        {
            if (Time.time < nextAttack) { if (hopper) { hopPhase += Time.deltaTime * Mathf.PI / 0.3f; SnapGround(Mathf.Abs(Mathf.Sin(hopPhase)) * 0.35f); } else Loop("Laugh"); return; }
            Vector3 d = exit - transform.position; d.y = 0;
            if (d.magnitude < 1.2f || Time.time >= leaveUntil)
            {
                SparkBurst.Spawn(transform.position + Vector3.up * 0.4f, Vector3.up, 8, 2.5f, new Color(0.5f, 0.8f, 1f)); Destroy(gameObject); return;
            }
            MoveToward(exit, speed * 1.2f); Separate();
        }
    }
}
