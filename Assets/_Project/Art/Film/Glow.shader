// Two amber eyes in the dark: a soft round light with a narrow bright middle, added to what is behind it. Only used by the promo film.
Shader "PS/Glow"
{
    Properties { [HDR] _Color ("Colour", Color) = (3, 1.6, .3, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target { float d = length(i.uv); float core = smoothstep(.42, .22, d), halo = pow(saturate(1 - d), 3); return half4(_Color.rgb * (core + halo * .22), 1); }
            ENDHLSL
        }
    }
}
