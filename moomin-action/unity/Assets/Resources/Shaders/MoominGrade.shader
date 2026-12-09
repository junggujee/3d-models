// 화면 톤 보정(기본 파이프라인 후처리, 패키지 없이): 노출 → ACES 톤매핑(흰색이 하얗게 날아가지 않게 부드럽게 눌러 줌)
// → 색온도 · 채도 · 대비 → 아주 약한 비네트. Effects/SceneLook.cs 가 카메라 OnRenderImage 에서 씀. HDR 카메라 권장.
Shader "Hidden/MoominAction/Grade"
{
    Properties
    {
        _MainTex ("화면", 2D) = "white" {}
        _Exposure ("노출", Float) = 0.9
        _Saturation ("채도", Float) = 1.08
        _Contrast ("대비", Float) = 1.06
        _Warm ("색온도(+ 따뜻)", Float) = 0.04
        _Vignette ("비네트", Float) = 0.18
        _WhitePoint ("흰색 기준(이 밝기가 순백)", Float) = 4.0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Exposure, _Saturation, _Contrast, _Warm, _Vignette, _WhitePoint;

            // Narkowicz 의 ACES 근사(밝은 값을 부드럽게 눌러 디테일 보존)
            float3 Aces(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float4 src = tex2D(_MainTex, i.uv);
                float3 c = src.rgb;
                #if defined(UNITY_COLORSPACE_GAMMA)
                c = GammaToLinearSpace(c);
                #endif
                c *= _Exposure;
                c = Aces(c) / Aces(float3(_WhitePoint, _WhitePoint, _WhitePoint));     // 흰색 기준 밝기가 1 에 닿게(그 아래 밝은 흰 벽은 0.8~0.95 로 눌려 결이 보임)
                c *= float3(1.0 + _Warm, 1.0 + _Warm * 0.25, 1.0 - _Warm);            // 색온도
                float l = dot(c, float3(0.2126, 0.7152, 0.0722));
                c = lerp(l.xxx, c, _Saturation);                                        // 채도
                c = saturate((c - 0.18) * _Contrast + 0.18);                            // 중간 회색 기준 대비
                float2 d = i.uv - 0.5; c *= 1.0 - _Vignette * smoothstep(0.25, 0.85, dot(d, d) * 2.2);
                #if defined(UNITY_COLORSPACE_GAMMA)
                c = LinearToGammaSpace(c);
                #endif
                return float4(c, src.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
