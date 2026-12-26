// Charcoal and ochre on a cave wall: darkens the rock under it, and appears along the drawn line. Texture: r how much pigment, g where along the line (0..1), b ochre instead of charcoal.
Shader "PS/Pigment"
{
    Properties { _MainTex("Drawing",2D)="black"{} _Show("Drawn so far",Range(0,1.1))=0 _Coal("Charcoal",Color)=(.045,.04,.04,1) _Ochre("Ochre",Color)=(.36,.055,.04,1) }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60"} ZWrite Off Cull Off Offset -1,-1 Blend DstColor Zero
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "PSCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Coal, _Ochre; float _Show;
            CBUFFER_END
            struct V { float4 cs:SV_POSITION; float2 uv:TEXCOORD0; float3 wp:TEXCOORD1; };
            V vert(float4 v:POSITION, float2 uv:TEXCOORD0) { V o; o.wp = TransformObjectToWorld(v.xyz); o.cs = TransformWorldToHClip(o.wp); o.uv = uv; return o; }
            half4 frag(V i):SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); float2 q = i.wp.xy * 3.1 + i.wp.zz * float2(2.3, 0.7); half grain = 0.72 + 0.56 * PsNoise2(q * 2.3) * PsNoise2(q * 0.7 + 3);
                half on = saturate((_Show * 1.06 - t.g) * 16); half a = saturate(pow(t.r, 0.62) * on * grain * 1.45); return half4(lerp(half3(1, 1, 1), lerp(_Coal.rgb, _Ochre.rgb, t.b), a), 1);
            }
            ENDHLSL
        }
    }
}
