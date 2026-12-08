using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 낙뢰 한 줄기(황제오리 — 뇌정 강림 · 폭풍의 황제 낙뢰 · 천벌): 하늘에서 땅까지 꺾인 빛줄기(LineRenderer 두 겹: 하늘색 겉 + 흰 심) + 번쩍이는 점광원 + 불티.
    /// 0.35초 동안 깜빡이며 사라짐. 재질은 정적 캐시(Sprites/Default) — 연출마다 ParticleSystem 을 만들지 않고 불티는 SparkBurst 하나로.
    /// </summary>
    public class LightningFx : MonoBehaviour
    {
        static Material outer, core; LineRenderer a, b; Light flash; float t, baseW; const float Dur = 0.35f;
        public static readonly Color Sky = new Color(0.45f, 0.85f, 1f);
        public static void Strike(Vector3 ground, float height = 14f, float width = 0.35f) => Bolt(ground + Vector3.up * height, ground, width);
        /// <summary>from → to 로 꺾인 번개 한 줄기(천벌 컷신의 고리 → 민미처럼 비스듬히도). light = 점광원(한꺼번에 많이 칠 땐 일부만), sparks = 불티 수, tint = 겉색(없으면 하늘색).</summary>
        public static void Bolt(Vector3 from, Vector3 to, float width = 0.35f, bool light = true, int sparks = 26, Color? tint = null, float shake = 0.08f)
        {
            if (outer == null) { outer = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.5f, 0.86f, 1f, 0.85f) }; core = new Material(Shader.Find("Sprites/Default")) { color = Color.white }; }
            var go = new GameObject("Lightning"); go.transform.position = to; var fx = go.AddComponent<LightningFx>(); fx.baseW = width;
            int n = 9; var pts = new Vector3[n]; float jag = Mathf.Clamp(Vector3.Distance(from, to) * 0.045f, 0.2f, 0.7f);
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); Vector3 p = Vector3.Lerp(from, to, u); if (i > 0 && i < n - 1) p += new Vector3(Random.Range(-jag, jag), Random.Range(-jag, jag) * 0.4f, Random.Range(-jag, jag)); pts[i] = p; }
            fx.a = Line(go, outer, pts, width); fx.b = Line(new GameObject("Core"), core, pts, width * 0.35f); fx.b.transform.SetParent(go.transform, true);
            if (tint.HasValue) { fx.a.startColor = fx.a.endColor = tint.Value; }
            if (light)
            {
                fx.flash = new GameObject("Flash").AddComponent<Light>(); fx.flash.transform.SetParent(go.transform, false); fx.flash.transform.localPosition = Vector3.up * 1.5f;
                fx.flash.type = LightType.Point; fx.flash.color = tint ?? Sky; fx.flash.range = 12f; fx.flash.intensity = 6f;
            }
            if (sparks > 0) SparkBurst.Spawn(to + Vector3.up * 0.2f, Vector3.up, sparks, 5f, tint ?? Sky);
            if (shake > 0f) ThirdPersonCamera.Shake(shake, 0.18f);
        }
        static LineRenderer Line(GameObject g, Material m, Vector3[] pts, float w)
        {
            var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.positionCount = pts.Length; l.SetPositions(pts); l.sharedMaterial = m; l.widthMultiplier = w;
            l.numCapVertices = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; return l;
        }
        void Update()
        {
            t += Time.deltaTime; float k = 1f - t / Dur; if (k <= 0f) { Destroy(gameObject); return; }
            bool on = Mathf.PerlinNoise(t * 40f, 0f) > 0.3f; float w = on ? k : k * 0.4f;
            if (a) a.widthMultiplier = Mathf.Max(0.02f, baseW * w); if (b) b.widthMultiplier = baseW * 0.35f * w; if (flash) flash.intensity = 6f * w;
        }
    }
}
