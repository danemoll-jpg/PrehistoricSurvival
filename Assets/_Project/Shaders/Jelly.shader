// A comb jelly: clear as glass, seen only at its rim, with eight rows of tiny combs that flash in all colours.
Shader "PS/Jelly"
{
    Properties { _Col("Colour",Color)=(.55,.8,.85,1) }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"} ZWrite Off Cull Back Blend One OneMinusSrcAlpha
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "PSCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Col;
            CBUFFER_END
            struct A { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V vert(A i) { V o; float s = 1 + 0.06 * sin(_Time.y * 1.4 + i.v.y * 0.8); i.v.xz *= s; o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float3 d = _WorldSpaceCameraPos - i.wp; float l = length(d); half rim = pow(1 - saturate(dot(normalize(i.n), d / l)), 2.2); half3 light = _PsAmbTop.rgb * 0.5 + _MainLightColor.rgb * 0.16;
                half row = smoothstep(0.10, 0.03, abs(frac(i.uv.x * 8) - 0.5)) * smoothstep(0.03, 0.15, i.uv.y) * smoothstep(0.95, 0.75, i.uv.y), comb = 0.55 + 0.45 * sin(i.uv.y * 150 - _Time.y * 9); half3 rainbow = 0.5 + 0.5 * cos(6.283 * (i.uv.y * 2.3 - _Time.y * 0.55 + half3(0, 0.33, 0.67)));
                half3 c = _Col.rgb * light * (0.05 + rim * 0.75) + rainbow * row * comb * light * 1.5; half fog = exp(-l * _PsMurk.w * 1.1); return half4(c * fog, (0.06 + rim * 0.30 + row * 0.25) * fog);
            }
            ENDHLSL
        }
    }
}
