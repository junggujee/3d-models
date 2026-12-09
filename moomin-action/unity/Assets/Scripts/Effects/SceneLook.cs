using UnityEngine;
using UnityEngine.Rendering;

namespace MoominAction
{
    /// <summary>
    /// 야외 화면 톤 한 곳(그래픽 개선 Phase 2): 해 · 환경광(하늘/지평선/땅 3색) · 그림자 거리·해상도 · 대기 원근 안개 · 카메라 HDR + 톤 보정 후처리.
    /// - 밝고 쾌적한 야외 분위기는 유지하면서, 흰 건물·잔디가 하얗게 날아가지 않게(ACES 톤매핑) 하고 그늘이 새까맣지 않게(환경광) 함.
    /// - 장면에 한 번만 적용(GameManager.Start · TitleScreen). 바다 속 안개처럼 다른 스크립트가 잠깐 바꾸는 값은 그쪽이 저장·복구하므로 매 프레임 덮어쓰지 않음.
    /// - 후처리 셰이더: Resources/Shaders/MoominGrade.shader (없으면 후처리만 건너뜀).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SceneLook : MonoBehaviour
    {
        [Header("해")] public float sunIntensity = 1.05f; public Color sunColor = new Color(1f, 0.96f, 0.88f); public Vector3 sunEuler = new Vector3(42f, -32f, 0f);
        [Range(0, 1)] public float shadowStrength = 0.72f;
        [Header("환경광(그늘 밝기)")] public Color sky = new Color(0.58f, 0.66f, 0.78f), equator = new Color(0.52f, 0.54f, 0.50f), ground = new Color(0.34f, 0.31f, 0.26f);
        [Header("그림자")] public float shadowDistance = 85f; public int shadowCascades = 4;
        [Header("대기 원근(멀수록 하늘색으로 옅게)")] public bool fog = true; public Color fogColor = new Color(0.70f, 0.79f, 0.88f); public float fogStart = 70f, fogEnd = 950f;
        [Header("톤 보정")] public float exposure = 0.92f, saturation = 1.08f, contrast = 1.07f, warm = 0.035f, vignette = 0.16f, whitePoint = 4f;

        static Material mat; static readonly int pExp = Shader.PropertyToID("_Exposure"), pSat = Shader.PropertyToID("_Saturation"), pCon = Shader.PropertyToID("_Contrast"),
            pWarm = Shader.PropertyToID("_Warm"), pVig = Shader.PropertyToID("_Vignette"), pWhite = Shader.PropertyToID("_WhitePoint");
        public static bool GradeEnabled = true;   // 설정 메뉴에서 끌 수 있게(저사양)

        /// <summary>카메라에 붙이고 장면 조명을 맞춤(이미 있으면 그대로). outdoor=false 면 안개·해 각도는 건드리지 않음(실내 전용 장면용).</summary>
        public static SceneLook Ensure(Camera cam, bool outdoor = true)
        {
            if (cam == null) return null;
            if (!cam.TryGetComponent<SceneLook>(out var look)) { look = cam.gameObject.AddComponent<SceneLook>(); look.ApplyScene(outdoor); }
            return look;
        }

        public void ApplyScene(bool outdoor)
        {
            var cam = GetComponent<Camera>(); cam.allowHDR = true; if (cam.farClipPlane < 1500f) cam.farClipPlane = 1500f;
            var sun = RenderSettings.sun;
            if (sun == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                sun.intensity = sunIntensity; sun.color = sunColor; sun.shadows = LightShadows.Soft; sun.shadowStrength = shadowStrength;
                sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.35f; sun.shadowResolution = LightShadowResolution.VeryHigh;
                if (outdoor) sun.transform.rotation = Quaternion.Euler(sunEuler);
                RenderSettings.sun = sun;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
            RenderSettings.reflectionIntensity = 0.6f;   // 반사(하늘)가 흰 벽을 더 밝게 만드는 것 줄임
            QualitySettings.shadowDistance = shadowDistance; QualitySettings.shadowCascades = shadowCascades;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh; QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowCascade4Split = new Vector3(0.07f, 0.2f, 0.47f);   // 가까운 곳(캐릭터 주변) 그림자를 더 선명하게
            if (outdoor && fog) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = fogColor; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd; }
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!GradeEnabled || !Mat()) { Graphics.Blit(src, dst); return; }
            mat.SetFloat(pExp, exposure); mat.SetFloat(pSat, saturation); mat.SetFloat(pCon, contrast); mat.SetFloat(pWarm, warm); mat.SetFloat(pVig, vignette); mat.SetFloat(pWhite, whitePoint);
            Graphics.Blit(src, dst, mat);
        }

        static bool Mat()
        {
            if (mat != null) return true;
            var sh = Shader.Find("Hidden/MoominAction/Grade"); if (sh == null || !sh.isSupported) return false;
            mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; return true;
        }
    }
}
