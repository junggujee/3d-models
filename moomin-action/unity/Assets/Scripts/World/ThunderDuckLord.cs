using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 천상국 영주 「콰르릉 대공」(천둥번개 오리 — blender/build_thunder_duck.py → Models/ThunderDuck.fbx, 프리팹 Resources/Npc/ThunderDuck).
    /// 영주의 거처 벽난로 앞에 서서 플레이어를 바라봄 · F 대화(Story/ThunderDuckStory) · 가끔 홀을 치켜들며 번개(빛 번쩍 + 노란 불꽃 + "콰르릉!").
    /// </summary>
    public class ThunderDuckLord : MonoBehaviour
    {
        public static ThunderDuckLord Current { get; private set; }
        Animator anim; Transform player; Quaternion home; bool talking, greeted; float nextIdle, flashT; Light flash;
        public void Setup(SkyKingdom k)
        {
            Current = this; home = transform.rotation; anim = GetComponentInChildren<Animator>();
            if (!TryGetComponent<CapsuleCollider>(out _)) { var c = gameObject.AddComponent<CapsuleCollider>(); c.center = new Vector3(0, 1f, 0); c.radius = 0.65f; c.height = 2f; }
            Seaside.GlowLamps(gameObject);
            flash = new GameObject("BoltFlash").AddComponent<Light>(); flash.transform.SetParent(transform, false); flash.transform.localPosition = new Vector3(-0.7f, 2.2f, 0.2f);
            flash.type = LightType.Point; flash.color = new Color(1f, 0.95f, 0.55f); flash.range = 14f; flash.intensity = 0f;
        }
        void OnDestroy() { if (Current == this) Current = null; }
        public void Play(string state)
        {
            if (anim == null || anim.runtimeAnimatorController == null || !anim.HasState(0, Animator.StringToHash(state))) return;
            anim.CrossFadeInFixedTime(state, 0.15f);
            if (state == "Thunder") { flashT = 0.9f; SparkBurst.Spawn(transform.position + Vector3.up * 2.6f, Vector3.up, 40, 6f, new Color(1f, 0.92f, 0.35f)); ThirdPersonCamera.Shake(0.12f, 0.4f); }
        }
        void Update()
        {
            if (flashT > 0f) { flashT -= Time.unscaledDeltaTime; flash.intensity = Mathf.Max(0f, flashT) * 9f * (Mathf.PerlinNoise(Time.unscaledTime * 30f, 0f) > 0.4f ? 1f : 0.2f); } else if (flash) flash.intensity = 0f;
            if (UIState.Paused) { if (anim != null) anim.updateMode = AnimatorUpdateMode.UnscaledTime; return; }
            if (anim != null) anim.updateMode = AnimatorUpdateMode.Normal;
            if (talking) talking = false;
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            float d = Vector3.Distance(player.position, transform.position);
            if (d < 7f)
            {
                Vector3 to = player.position - transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 3f * Time.deltaTime);
                if (!greeted) { greeted = true; Play("Thunder"); Toast.Show("콰르릉!! …누구냐꽥, 내 번개 앞에 선 털복숭이는!"); }
                Interaction.Offer(this, d, "F   콰르릉 대공과 이야기", Talk);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, home, 2f * Time.deltaTime);
                if (Time.time >= nextIdle) { nextIdle = Time.time + Random.Range(9f, 15f); Play(Random.value < 0.35f ? "Thunder" : "Laugh"); }
            }
        }
        void Talk()
        {
            var ui = UI.UIRoot.Instance; if (ui == null) return;
            if (ui.StartDialogue(ThunderDuckStory.Greet(this))) { talking = true; Play("Talk"); }
        }
    }
}
