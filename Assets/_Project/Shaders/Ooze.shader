// The bottom of the first sea and everything solid in it: slime, threads of green cells (uv.x counts them, uv.y = height for the sway), grains of sand as big as houses, bacteria.
Shader "PS/Ooze"
{
    Properties { _Tint("Tint",Color)=(1,1,1,1) _Smooth("Wet shine",Range(0,1))=.6 _Bump("Bumps",Float)=.5 _Scale("Bump size",Float)=.6 _Sway("Sway: size, speed, waves, phase",Vector)=(0,1,.15,0) _Links("Cells in a row",Float)=0 _Glass("Light through it",Range(0,1))=.2 _Glow("Shines",Range(0,4))=0 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint; half _Smooth, _Bump, _Scale; float4 _Sway; half _Links, _Glass, _Glow;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float2 uv:TEXCOORD2; float3 op:TEXCOORD3; };
        float3 Pos(A i) { float3 w = TransformObjectToWorld(i.v.xyz); if (_Sway.x > 0) { float a = _Sway.x * i.uv.y * i.uv.y, t = _Time.y * _Sway.y + _Sway.w; w.x += sin(t + w.x * _Sway.z + w.z * _Sway.z * 0.6 + i.uv.y * 2) * a; w.z += cos(t * 0.8 + w.z * _Sway.z) * a * 0.7; } return w; }
        V vert(A i) { V o; o.wp = Pos(i); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.op = i.v.xyz; return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            float H(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float N(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(H(p), H(p + float3(1,0,0)), f.x), lerp(H(p + float3(0,1,0)), H(p + float3(1,1,0)), f.x), f.y), lerp(lerp(H(p + float3(0,0,1)), H(p + float3(1,0,1)), f.x), lerp(H(p + float3(0,1,1)), H(p + float3(1,1,1)), f.x), f.y), f.z); }
            half4 frag(V i):SV_Target
            {
                half3 n = normalize(i.n), c = i.c.rgb * _Tint.rgb; float n0 = 0.5;
                if (_Bump > 0) { float3 p = i.op * _Scale; const float e = 0.12; n0 = N(p) * 0.62 + N(p * 3.1) * 0.38; float3 g = float3(N(p + float3(e,0,0)) * 0.62 + N((p + float3(e,0,0)) * 3.1) * 0.38, N(p + float3(0,e,0)) * 0.62 + N((p + float3(0,e,0)) * 3.1) * 0.38, N(p + float3(0,0,e)) * 0.62 + N((p + float3(0,0,e)) * 3.1) * 0.38) - n0; n = normalize(n - g / e * _Bump * 0.35); }
                c *= 0.62 + 0.76 * n0; if (_Links > 0) { float s = abs(frac(i.uv.x) - 0.5) * 2; c *= 1 - 0.55 * smoothstep(0.72, 1, s); c *= 0.85 + 0.35 * H(floor(i.uv.x) + 3); }
                half3 v = GetWorldSpaceNormalizeViewDir(i.wp); half4 o = PsLit(i.wp, i.cs, n, c, _Smooth, 1, i.c.a, 0); half r = pow(1 - saturate(dot(n, v)), 2.5), bk = pow(saturate(dot(-v, _MainLightPosition.xyz)), 3); o.rgb += c * _Glass * (r * (_PsAmbTop.rgb * 0.5 + _MainLightColor.rgb * 0.15) + bk * _MainLightColor.rgb * 0.5) + c * _Glow; return o;
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float4 sv(A i):SV_POSITION { return PsShadowClip(Pos(i), TransformObjectToWorldNormal(i.n)); }
            half4 sf():SV_Target { return 0; }
            ENDHLSL }
        Pass { Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i):SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            half4 nf(V i):SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
