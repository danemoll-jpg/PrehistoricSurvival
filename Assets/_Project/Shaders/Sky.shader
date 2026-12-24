Shader "PS/Sky"
{
    SubShader { Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
        Pass { HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "PSCommon.hlsl"
            half4 _SkyTop, _SkyLow, _SkySun; 
            struct V { float4 cs:SV_POSITION; float3 d:TEXCOORD0; };
            V v(float4 p:POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 f(V i):SV_Target { float3 d = normalize(i.d); float c = saturate(dot(d, _MainLightPosition.xyz));
                half3 s = lerp(_SkyLow.rgb, _SkyTop.rgb, pow(saturate(d.y), 0.6)); return half4(s + _SkySun.rgb * (pow(c, 900) * 12 + pow(c, 24) * 0.7 + pow(c, 5) * 0.25), 1); }
            ENDHLSL } }
}
