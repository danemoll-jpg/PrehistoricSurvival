// The headset: what fills the whole view. _Cover: an even colour (black between scenes, the dark behind a menu); _Edge: a colour from the sides (hurt, danger); _Tunnel: how far the comfort ring is closed.
Shader "PS/VrCover"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Cover, _Edge; float _Tunnel;
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct B { float4 p : SV_POSITION; float3 v : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            B V(A i) { B o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.v = i.p.xyz; return o; }
            half4 F(B i) : SV_Target
            {
                float3 d = normalize(i.v); float a = degrees(acos(clamp(d.z, -1, 1)));
                float4 c = float4(_Edge.rgb, 1) * (_Edge.a * smoothstep(20, 52, a)); float k = _Tunnel * smoothstep(lerp(60, 26, _Tunnel), lerp(74, 46, _Tunnel), a); c = c * (1 - k) + float4(0, 0, 0, k);
                return half4(c * (1 - _Cover.a) + float4(_Cover.rgb, 1) * _Cover.a);
            }
            ENDHLSL
        }
    }
}
