using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 민미 패닉(2026-12, 사용자 지정 — 규칙 Crafting/PanicMath):
    ///  · 정신력 -10 이하 = <b>떨어진 의욕</b>: 붉은 아래 화살표가 민미 둘레에서 천천히 가라앉음(침잠하는 느낌)
    ///  · 정신력 -30 에 닿으면 <b>몸부림</b> 5초: 이동·공격·회피·방어 불가(맞을 수 있음), 클립 Panic(없으면 Hit 되풀이) + 머리 위 어지러운 소용돌이
    ///    → 끝나면 정신력 0 으로 회복. 그동안 Active = true → PlayerController · CombatManager 가 멈춤.
    /// PlayerController.Awake 가 붙임.
    /// </summary>
    public class PanicController : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static event System.Action<bool> Changed;   // 몸부림 시작(true) / 끝(false)
        CharacterStats stats; SkillExecutor ex; DefenseController def; Animator anim; ParticleSystem arrows, swirl;
        float left, nextHit; bool hasClip;
        static Material mat; static Texture2D arrowTex, dotTex;

        void Awake()
        {
            stats = GetComponent<CharacterStats>(); ex = GetComponent<SkillExecutor>(); def = GetComponent<DefenseController>(); anim = GetComponentInChildren<Animator>();
            hasClip = anim != null && anim.runtimeAnimatorController != null && anim.HasState(0, Animator.StringToHash("Panic"));
            arrows = MakeArrows(); swirl = MakeSwirl();
        }
        void OnDisable() { if (Active) { Active = false; Changed?.Invoke(false); } }

        void Update()
        {
            if (stats == null || UIState.Paused) return;
            int s = stats.currentSanity;
            var em = arrows.emission; em.enabled = PanicMath.Demoralized(s) && !Active && stats.IsAlive;
            if (!Active)
            {
                if (stats.hasSanity && stats.IsAlive && PanicMath.Breakdown(s)) Begin();
                return;
            }
            if (!stats.IsAlive) { End(false); return; }
            left -= Time.deltaTime;
            if (!hasClip && anim != null && Time.time >= nextHit) { nextHit = Time.time + 0.55f; if (anim.HasState(0, Animator.StringToHash("Hit"))) anim.CrossFadeInFixedTime("Hit", 0.08f); }   // 몸부림 클립이 없으면 휘청 되풀이
            if (left <= 0f) End(true);
        }

        void Begin()
        {
            Active = true; left = PanicMath.BreakdownSeconds; nextHit = 0f;
            if (ex != null && ex.IsExecuting) ex.Interrupt();
            if (def != null && stats.Guarding) def.StopGuard(); stats.Guarding = false;
            if (hasClip) anim.CrossFadeInFixedTime("Panic", 0.15f);
            swirl.Play(); Toast.Show("정신력이 바닥났다! 민미가 몸부림친다…");
            ThirdPersonCamera.Shake(0.12f, 0.4f); Changed?.Invoke(true);
        }

        void End(bool recover)
        {
            Active = false; swirl.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (recover) { stats.ChangeSanity(-stats.currentSanity, "정신을 차렸다"); Toast.Show("민미가 정신을 차렸다 (정신력 0)"); }
            if (anim != null && anim.HasState(0, Animator.StringToHash("Locomotion"))) anim.CrossFadeInFixedTime("Locomotion", 0.2f);
            Changed?.Invoke(false);
        }

        // ── 연출(파티클 2개, 이 캐릭터에만) ──────────────────────────────
        ParticleSystem MakeArrows()
        {
            var go = new GameObject("DemoralizedArrows"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 1.2f;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 1.4f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.32f);
            m.startColor = new Color(0.95f, 0.18f, 0.15f, 0.9f); m.simulationSpace = ParticleSystemSimulationSpace.Local; m.maxParticles = 24;
            var e = ps.emission; e.rateOverTime = 7f; e.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.85f; sh.radiusThickness = 0f; sh.rotation = new Vector3(90, 0, 0);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(-0.7f); v.z = new ParticleSystem.MinMaxCurve(0f);
            var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, .35f, .3f), 0), new GradientColorKey(new Color(.55f, .05f, .08f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .25f), new GradientAlphaKey(0, 1) }); c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mat(ArrowTex()); r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play(); return ps;
        }
        ParticleSystem MakeSwirl()
        {
            var go = new GameObject("PanicSwirl"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 2.05f;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 0.9f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.55f, 0.95f, 0.95f), new Color(1f, 1f, 1f, 0.9f)); m.simulationSpace = ParticleSystemSimulationSpace.Local; m.maxParticles = 40;
            var e = ps.emission; e.rateOverTime = 30f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.38f; sh.radiusThickness = 0f; sh.rotation = new Vector3(90, 0, 0);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.orbitalY = new ParticleSystem.MinMaxCurve(7f); v.y = new ParticleSystem.MinMaxCurve(0.15f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mat(DotTex());
            return ps;
        }
        static Material Mat(Texture2D tex)
        {
            var sh = Shader.Find("Particles/Standard Unlit"); if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = new Material(sh) { mainTexture = tex };
            if (sh.name == "Particles/Standard Unlit") { m.SetFloat("_Mode", 2); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000; }
            return m;
        }
        /// <summary>아래를 가리키는 굵은 화살표(32px, 가장자리 부드럽게).</summary>
        static Texture2D ArrowTex()
        {
            if (arrowTex != null) return arrowTex;
            arrowTex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float u = (x + .5f) / 32f - .5f, v = (y + .5f) / 32f;   // v: 0 아래(화살촉) ~ 1 위
                float head = v < .5f ? Mathf.Clamp01((v * .9f - Mathf.Abs(u)) * 40f) : 0f;   // 아래 삼각형
                float shaft = v >= .42f && v < .95f ? Mathf.Clamp01((.11f - Mathf.Abs(u)) * 40f) : 0f;
                arrowTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(head, shaft)));
            }
            arrowTex.Apply(); return arrowTex;
        }
        static Texture2D DotTex()
        {
            if (dotTex != null) return dotTex;
            dotTex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float d = new Vector2(x - 7.5f, y - 7.5f).magnitude / 8f; dotTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d))); }
            dotTex.Apply(); return dotTex;
        }
    }
}
