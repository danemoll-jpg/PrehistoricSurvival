// Fur in shells: the same skinned mesh drawn once per layer (one material per layer, _Shell 0..1), strands cut out by a noise in the texture's own space.
// Vertex colour r = how long the fur is there (0 on bare toes and nose).
Shader "PS/Fur"
{
    Properties { _MainTex("Colour",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Shell("Layer",Range(0,1))=0 _Len("Length",Float)=0.05 _Dens("Strands",Float)=420 _Vis("Sky seen",Range(0,1))=1 _Comb("Comb",Vector)=(0,-0.5,-0.6,0) }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint; float4 _Comb; half _Shell, _Vis; float _Len, _Dens;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 c:COLOR; };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half f:TEXCOORD3; };
        V vert(A i) { V o; o.n = TransformObjectToWorldNormal(i.n); float3 comb = TransformObjectToWorldDir(_Comb.xyz) * length(_Comb.xyz); o.wp = TransformObjectToWorld(i.v.xyz) + (o.n + comb * _Shell) * (_Shell * _Len * i.c.r); o.cs = TransformWorldToHClip(o.wp); o.uv = i.uv; o.f = i.c.r; return o; }
        float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        void Strand(V i, out half tone)
        {
            tone = 1; if (_Shell < 0.001) { tone = lerp(1, 0.5, i.f); return; } clip(i.f - 0.03);
            float2 p = i.uv * _Dens, g = floor(p), f = frac(p) - 0.5; float r = h2(g), len = 0.35 + 0.65 * r; float2 o = (float2(h2(g + 7), h2(g + 13)) - 0.5) * 0.5;
            float w = (1 - _Shell / len) * 0.62; clip(w - length(f - o)); tone = (0.5 + 0.62 * _Shell) * (0.8 + 0.4 * h2(g + 3));
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 frag(V i):SV_Target
            {
                half tone; Strand(i, tone); half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Tint.rgb * tone; half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.wp);
                half4 o = PsLit(i.wp, i.cs, n, c, 0.0, lerp(0.55, 1, _Shell), _Vis, 0); Light l = GetMainLight(TransformWorldToShadowCoord(i.wp));
                o.rgb += c * l.color * l.shadowAttenuation * pow(1 - saturate(dot(n, v)), 3) * saturate(dot(-v, l.direction) * 0.6 + 0.4) * _Shell * 0.3; return o; // the sun shining through the tips
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float4 sv(A i):SV_POSITION { if (_Shell > 0.001) return float4(2, 2, 2, 1); return PsShadowClip(TransformObjectToWorld(i.v.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 sf():SV_Target { return 0; }
            ENDHLSL }
        Pass { Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i):SV_Target { half t; Strand(i, t); return i.cs.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            half4 nf(V i):SV_Target { half t; Strand(i, t); return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
