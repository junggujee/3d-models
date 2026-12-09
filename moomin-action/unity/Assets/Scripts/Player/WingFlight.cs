using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 「민미 날개」 비행(베타 클리어 보상 — 장신구 칸에 끼우면). 규칙·수치 = Crafting/FlightMath.
    ///  · V = 날아오르기(땅 위 · 물 밖에서만, 2.2m 훌쩍) / 나는 중 V = 내려앉기(땅에 닿을 때까지 천천히 · 바다 위면 퐁당 → 헤엄)
    ///  · 카메라 기준 WASD · Space 위로 · 왼쪽 Ctrl 아래로 · Shift 빨리(기력) · 땅에 닿은 채 Ctrl = 바로 내려앉기
    ///  · 높이 제한: 발밑 땅/바다 + 60m · 바다 위는 수면 + 0.8m 아래로 안 내려감
    ///  · 나는 동안 PlayerController · CombatManager · PlayerSwim 은 멈춤(헤엄과 같은 방식 — Active). 공격·구르기 없음
    ///  · 몸은 Swim(앞으로 날기) · SwimIdle(떠 있기) 클립 + 앞으로 기울임 · 날개(Wing_L/Wing_R, 원점 = 경첩)는 캐릭터 앞 방향 축으로 퍼덕임(FlightMath.FlapAngle) — 땅에서도 살짝 숨쉬듯
    ///  · 날개를 빼거나 연출 · 대화 잠금(InputAdapter.Locked)이 걸리면 그 자리에서 내려앉기
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class WingFlight : MonoBehaviour
    {
        static WingFlight inst;
        public static bool Active => inst != null && inst.Flying;
        public bool Flying { get; private set; }

        CharacterController cc; PlayerController pc; PlayerSwim swim; Inventory inv; CharacterStats stats; Stamina stamina; Animator anim; Transform model, cam;
        Quaternion modelRot; float pitch, flapT, speed01, scanT, featherT; bool landing, equipped, hinted; string playing = ""; int groundMask;
        readonly List<(Transform t, Quaternion rest, float side)> wings = new();

        void Awake()
        {
            inst = this; cc = GetComponent<CharacterController>(); pc = GetComponent<PlayerController>(); swim = GetComponent<PlayerSwim>(); inv = GetComponent<Inventory>();
            stats = GetComponent<CharacterStats>(); stamina = GetComponent<Stamina>(); anim = GetComponentInChildren<Animator>();
            if (anim != null) { model = anim.transform; modelRot = model.localRotation; }
            groundMask = ~0; foreach (var n in new[] { "Player", "Enemy", "Pet" }) { int l = LayerMask.NameToLayer(n); if (l >= 0) groundMask &= ~(1 << l); }
        }
        void OnDestroy() { if (inst == this) inst = null; }

        bool CanTakeOff(out string why)
        {
            why = null;
            if (stats != null && (!stats.IsAlive || stats.InClash)) return false;
            if (swim != null && swim.InWater) { why = "물속에서는 날개가 젖어 날 수 없어 — 물 밖으로 나가자"; return false; }
            if (swim != null && swim.OnBoat) return false;
            if (Fishing.Active || WhaleBalloonRide.Busy || TurtleShipEncounter.Busy || WhaleSeaRelease.Playing) return false;
            return true;
        }

        void Update()
        {
            if (UIState.Paused) return;
            if ((scanT -= Time.deltaTime) <= 0f) { scanT = 0.5f; equipped = inv != null && inv.IsEquipped(FlightMath.WingsId); ScanWings(); }
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (!Flying)
            {
                if (!InputAdapter.FlyTogglePressed()) return;
                if (!equipped) { if (EmperorDuck.Owns(FlightMath.WingsId)) Toast.Show("「민미 날개」를 장신구 칸에 끼우면 V 로 날 수 있어요"); return; }
                if (!CanTakeOff(out var why)) { if (why != null) Toast.Show(why); return; }
                TakeOff(); return;
            }
            if (!equipped || (stats != null && (!stats.IsAlive || stats.InClash)) || InputAdapter.Locked) { landing = true; }
            if (InputAdapter.FlyTogglePressed()) { landing = !landing; if (landing) Toast.Show("내려앉는 중…"); }
            Fly();
        }

        void TakeOff()
        {
            Flying = true; landing = false; flapT = 0f; pc?.CancelRoll(); if (stats != null) stats.Guarding = false;
            cc.Move(Vector3.up * FlightMath.TakeoffLift);
            SparkBurst.Spawn(transform.position + Vector3.up * 0.9f, Vector3.up, 18, 3f, new Color(1f, 0.97f, 0.9f));
            FlightDust.Dust(transform.position);
            if (!hinted) { hinted = true; Toast.Show("훨훨! — WASD 날기 · Space 위로 · Ctrl 아래로 · Shift 빨리 · V 내려앉기"); }
        }

        void Fly()
        {
            Vector2 mv = InputAdapter.Move();
            Vector3 f = cam ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : transform.forward, r = cam ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : transform.right;
            Vector3 dir = f * mv.y + r * mv.x; if (dir.sqrMagnitude > 1f) dir.Normalize();
            bool fast = InputAdapter.SprintHeld() && dir.sqrMagnitude > 0.01f && stamina != null && stamina.Current > 1f; if (fast) stamina.Drain(FlightMath.FastDrain);
            float sp = (fast ? FlightMath.FastSpeed : FlightMath.Speed) * (stats != null ? 1f + stats.equipMoveSpeed : 1f);
            float vy = landing ? -FlightMath.LandSpeed : InputAdapter.SwimUpHeld() ? FlightMath.ClimbSpeed : InputAdapter.SwimDownHeld() ? -FlightMath.ClimbSpeed : Mathf.Sin(Time.time * 2.4f) * 0.25f;   // 가만히 있으면 둥실둥실
            Vector3 p = transform.position;
            float ground = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 400f, groundMask, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NaN;
            float sea = Ocean.Exists ? Ocean.SurfaceAt(p) : float.NaN;
            float lowest = FlightMath.Floor(ground, sea);
            if (landing && !float.IsNegativeInfinity(lowest) && p.y <= lowest + 0.05f) { Land(); return; }   // 바다 위에서 내려앉기 → 퐁당(PlayerSwim 이 받음)
            vy = FlightMath.ClampVertical(p.y, vy, Time.deltaTime, ground, sea);
            if (landing && !float.IsNegativeInfinity(lowest)) vy = Mathf.Min(vy, -FlightMath.LandSpeed * 0.5f);
            cc.Move((dir * sp + Vector3.up * vy) * Time.deltaTime);
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
            if (cc.isGrounded && (landing || vy < -0.1f)) { Land(); return; }
            speed01 = Mathf.MoveTowards(speed01, dir.magnitude * (fast ? 1f : 0.6f), 3f * Time.deltaTime);
            Play(speed01 > 0.2f ? "Swim" : "SwimIdle", fast ? 1.5f : 1f);
            pitch = Mathf.Lerp(pitch, speed01 * 55f - (vy > 1f ? 15f : 0f), 5f * Time.deltaTime);
            if (model != null) model.localRotation = Quaternion.AngleAxis(pitch, Vector3.right) * modelRot;
            if ((featherT -= Time.deltaTime) <= 0f) { featherT = fast ? 0.12f : 0.35f; SparkBurst.Spawn(p + Vector3.up * 1.0f - transform.forward * 0.4f, -transform.forward, 2, 1.2f, new Color(1f, 0.95f, 0.85f)); }
        }

        void Land()
        {
            Flying = false; landing = false; speed01 = 0f; pitch = 0f;
            if (model != null) model.localRotation = modelRot;
            pc?.ResetFall();
            if (anim != null && anim.runtimeAnimatorController != null && anim.HasState(0, Animator.StringToHash("Locomotion"))) anim.CrossFadeInFixedTime("Locomotion", 0.2f);
            if (anim != null) anim.speed = 1f; playing = "";
            FlightDust.Dust(transform.position);
        }

        void Play(string state, float speed)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.speed = speed; if (playing == state) return;
            if (!anim.HasState(0, Animator.StringToHash(state))) return;
            playing = state; anim.CrossFadeInFixedTime(state, 0.3f);
        }

        // ── 날개 퍼덕임(Equip_minmi_wings_* 아래 Wing_L · Wing_R)
        void ScanWings()
        {
            bool stale = wings.Count == 0; foreach (var w in wings) if (w.t == null) stale = true;
            if (!stale) return;
            wings.Clear(); if (!equipped) return;
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (!(t.name.StartsWith("Wing_L") || t.name.StartsWith("Wing_R"))) continue;
                float side = Mathf.Sign(Vector3.Dot(t.position - transform.position, transform.right)); if (side == 0f) side = t.name.StartsWith("Wing_R") ? 1f : -1f;
                wings.Add((t, t.localRotation, side));
            }
        }
        void LateUpdate()
        {
            if (wings.Count == 0) return;
            float dt = Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime * 0.3f;   // 메뉴(캐릭터 시트) 중엔 천천히
            flapT += dt; float a = FlightMath.FlapAngle(flapT, Flying, speed01);
            foreach (var (t, rest, side) in wings)
            {
                if (t == null) continue;
                t.localRotation = rest; t.Rotate(transform.forward, a * side, Space.World);   // 오른쪽 날개는 +, 왼쪽은 − 로 돌려야 끝이 위로
            }
        }
    }

    /// <summary>날아오르기 · 내려앉기 먼지(작은 흰 가루 고리).</summary>
    static class FlightDust
    {
        public static void Dust(Vector3 at)
        {
            for (int i = 0; i < 6; i++) { float ang = i * Mathf.PI / 3f; SparkBurst.Spawn(at + new Vector3(Mathf.Cos(ang), 0.1f, Mathf.Sin(ang)) * 0.4f, new Vector3(Mathf.Cos(ang), 0.3f, Mathf.Sin(ang)), 3, 1.6f, new Color(0.95f, 0.93f, 0.88f)); }
        }
    }
}
