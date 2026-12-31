// The skin of a griffinfly's wing: see-through, dark veins, light shining through, a glint when the sun is right.
Shader "PS/Wing"
{
    Properties { _MainTex("Skin and veins",2D)="white"{} _Vis("Sky seen",Range(0,1))=1 _Tint("Tint",Color)=(1,1,1,1) }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "PSCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; half _Vis;
            CBUFFER_END
            struct A { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; }; struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V vert(A i) { V o; o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i, bool f:SV_IsFrontFace):SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint; half3 n = normalize(i.n) * (f ? 1 : -1), v = GetWorldSpaceNormalizeViewDir(i.wp); Light l = GetMainLight(TransformWorldToShadowCoord(i.wp)); half d = abs(dot(n, l.direction)); half3 h = normalize(l.direction + v);
                half3 c = t.rgb * (PsAmbient(half3(0, 1, 0)) * 0.6 * _Vis + l.color * l.shadowAttenuation * (0.25 + 0.75 * d) * 0.32); half g = pow(saturate(abs(dot(n, h))), 90) * l.shadowAttenuation; half rim = pow(1 - saturate(abs(dot(n, v))), 3); c += l.color * g * 0.6 + _PsAmbTop.rgb * rim * 0.12 * _Vis; return half4(c, saturate(t.a + (g * 0.7 + rim * 0.12) * step(0.02, t.a)));
            }
            ENDHLSL
        }
    }
}
