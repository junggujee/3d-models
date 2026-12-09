// 들판 꾸미기(잔디 다발 · 들꽃): 알파 컷아웃 + 바람 흔들림(위쪽만, 정점 색 a = 흔들림 세기) + 안개 + 그림자 받음/드리움.
// 노멀은 위로 고정(납작한 풀잎이 뒷면에서 새까매지지 않게). World/FieldDressing.cs 가 씀.
Shader "MoominAction/Grass"
{
    Properties
    {
        _MainTex ("그림", 2D) = "white" {}
        _Color ("색", Color) = (1, 1, 1, 1)
        _Cutoff ("잘라낼 알파", Range(0, 1)) = 0.45
        _Wind ("바람 세기", Float) = 0.12
        _WindSpeed ("바람 빠르기", Float) = 1.3
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff vertex:vert addshadow
        #pragma target 3.0
        sampler2D _MainTex; fixed4 _Color; float _Wind, _WindSpeed;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void vert(inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float s = sin(_Time.y * _WindSpeed + w.x * 0.21 + w.z * 0.17) + 0.4 * sin(_Time.y * _WindSpeed * 2.3 + w.x * 0.6);
            float3 off = float3(0.8, 0, 0.5) * s * _Wind * v.color.a;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, off);
            v.normal = mul((float3x3)unity_WorldToObject, float3(0, 1, 0));
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb * IN.color.rgb; o.Alpha = c.a;
        }
        ENDCG
    }
    Fallback "Legacy Shaders/Transparent/Cutout/VertexLit"
}
