// Small things in the air: dust, flakes, ash, falling leaves (_Leaf 1) lit by the sky; embers (_Fire 1) and flames (_Fire 2) shine by themselves.
Shader "PS/Mote"
{
    Properties { _Leaf("Leaf shape",Float)=0 _Fire("Shines",Float)=0 _Grain("Size of the tongues",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)]_Dst("Blend",Float)=10 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"} ZWrite Off Cull Off Blend SrcAlpha [_Dst]
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "PSCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Leaf, _Fire, _Dst, _Grain;
            CBUFFER_END
            struct A { float4 v:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 cs:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; float z:TEXCOORD1; float3 wp:TEXCOORD2; };
            float H(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float N(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(H(p), H(p + float3(1,0,0)), f.x), lerp(H(p + float3(0,1,0)), H(p + float3(1,1,0)), f.x), f.y), lerp(lerp(H(p + float3(0,0,1)), H(p + float3(1,0,1)), f.x), lerp(H(p + float3(0,1,1)), H(p + float3(1,1,1)), f.x), f.y), f.z); }
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.v.xyz); o.wp = w; o.cs = TransformWorldToHClip(w); o.z = -TransformWorldToView(w).z; o.uv = i.uv * 2 - 1; o.c = i.c; return o; }
            half4 frag(V i):SV_Target
            {
                float d = dot(i.uv, i.uv), a = saturate(1 - d); a *= a; half3 c = i.c.rgb;
                if (_Leaf > 0.5) { float2 p = i.uv; float w = 0.55 * (1 - p.y * p.y); a = saturate((w - abs(p.x)) * 8); c *= 0.75 + 0.5 * smoothstep(0.0, 0.05, abs(p.x)); }
                if (_Fire > 1.5) { float3 q = i.wp * _Grain * float3(0.34, 0.15, 0.34) - float3(0, _Time.y * 2.6, 0); float n = N(q) * 0.62 + N(q * 2.7) * 0.38; a = smoothstep(0.30, 0.62, n * (0.45 + 0.9 * a)) * saturate(a * 4); c *= 5 * (0.5 + n); } else if (_Fire > 0.5) c *= 12; else c *= _PsAmbTop.rgb * 0.28 + _MainLightColor.rgb * 0.10;
                float scene = LinearEyeDepth(SampleSceneDepth(i.cs.xy * (_ScreenParams.zw - 1)), _ZBufferParams); a *= saturate((scene - i.z) / (_Fire > 0.5 ? 2.0 : 0.15)) * saturate((i.z - 0.35) * 2);
                return half4(c, a * saturate(i.c.a));
            }
            ENDHLSL
        }
    }
}
