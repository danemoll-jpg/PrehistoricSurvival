// The headset: the texts and menus on a sheet in front of you (drawn over everything; the picture on it already carries its own opacity).
Shader "PS/VrPanel"
{
    Properties { _MainTex ("Sheet", 2D) = "black" {} _Show ("Show", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay+20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Show;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct B { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            B V(A i) { B o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 F(B i) : SV_Target { half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // the sheet keeps its opacity squared, and light adds up differently here than on a screen: make up for both, and for the eye's own brightness curve that comes after
                float a = 1 - pow(1 - sqrt(saturate(c.a)), 2.2); float2 e = min(i.uv, 1 - i.uv); return half4(c.rgb * 2, a) * (_Show * smoothstep(0, .022, min(e.x, e.y))); }
            ENDHLSL
        }
    }
}
