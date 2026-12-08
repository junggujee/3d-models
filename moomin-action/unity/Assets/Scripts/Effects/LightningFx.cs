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
        public static void Strike(Vector3 ground, float height = 14f, float width = 0.35f)
        {
            if (outer == null) { outer = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.5f, 0.86f, 1f, 0.85f) }; core = new Material(Shader.Find("Sprites/Default")) { color = Color.white }; }
            var go = new GameObject("Lightning"); go.transform.position = ground; var fx = go.AddComponent<LightningFx>(); fx.baseW = width;
            int n = 9; var pts = new Vector3[n]; Vector3 top = ground + Vector3.up * height;
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); Vector3 p = Vector3.Lerp(top, ground, u); if (i > 0 && i < n - 1) p += new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f)); pts[i] = p; }
            fx.a = Line(go, outer, pts, width); fx.b = Line(new GameObject("Core"), core, pts, width * 0.35f); fx.b.transform.SetParent(go.transform, true);
            fx.flash = new GameObject("Flash").AddComponent<Light>(); fx.flash.transform.SetParent(go.transform, false); fx.flash.transform.localPosition = Vector3.up * 1.5f;
            fx.flash.type = LightType.Point; fx.flash.color = Sky; fx.flash.range = 12f; fx.flash.intensity = 6f;
            SparkBurst.Spawn(ground + Vector3.up * 0.2f, Vector3.up, 26, 5f, Sky); ThirdPersonCamera.Shake(0.08f, 0.18f);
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
