// A sheet of flame that stands on the fire and turns to the eye. Colour of a corner: r seed, g strength, b how many tongues, a how much it leans apart at the top.
Shader "PS/Flame"
{
    Properties { _Bright("Brightness",Float)=5 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20"} ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "PSCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Bright;
            CBUFFER_END
            struct A { float4 v:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 cs:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; float z:TEXCOORD1; };
            float H(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float N(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(H(p), H(p + float3(1,0,0)), f.x), lerp(H(p + float3(0,1,0)), H(p + float3(1,1,0)), f.x), f.y), lerp(lerp(H(p + float3(0,0,1)), H(p + float3(1,0,1)), f.x), lerp(H(p + float3(0,1,1)), H(p + float3(1,1,1)), f.x), f.y), f.z); }
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(w); o.z = -TransformWorldToView(w).z; o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(V i):SV_Target
            {
                float x = i.uv.x, y = i.uv.y, s = i.c.r * 40, k = 0.8 + i.c.b * 2.4, t = _Time.y * 1.9;
                float n1 = N(float3(x * k + s, y * 1.7 * k - t, s)), n2 = N(float3(x * 2.6 * k + s, y * 3.4 * k - t * 1.9, s + 7)), n3 = N(float3(x * 6 * k + s, y * 6.5 * k - t * 3.1, s + 3));
                x += (n1 - 0.5) * 1.15 * y + (n2 - 0.5) * 0.45 * y;
                float w = 0.80 * pow(saturate(1 - y), 0.62) * smoothstep(-0.10, 0.16, y) + 0.001, d = 1 - abs(x) / w;
                float n = n1 * 0.45 + n2 * 0.35 + n3 * 0.20, v = d * (1.25 - y * 0.55) + (n - 0.55) * (0.9 + 1.9 * y);
                float a = smoothstep(0.05, 0.32, v) * smoothstep(0, 0.05, y) * smoothstep(1, 0.86, y); float hot = saturate(v * 0.95 - y * 0.42 + 0.10);
                half3 c = lerp(half3(0.62, 0.075, 0.008), half3(1.0, 0.27, 0.03), smoothstep(0.04, 0.34, hot)); c = lerp(c, half3(1.0, 0.60, 0.17), smoothstep(0.34, 0.86, hot)); c = lerp(c, half3(0.16, 0.12, 0.30), smoothstep(0.10, 0.0, y) * 0.6);
                float scene = LinearEyeDepth(SampleSceneDepth(i.cs.xy * (_ScreenParams.zw - 1)), _ZBufferParams); a *= saturate((scene - i.z) * 1.4 + 0.15) * saturate((i.z - 0.4) * 1.5) * i.c.g;
                return half4(c * (_Bright * (0.45 + hot)) * a, a * 0.62);
            }
            ENDHLSL
        }
    }
}
