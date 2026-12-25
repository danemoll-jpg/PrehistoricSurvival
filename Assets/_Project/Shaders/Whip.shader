// The whips cells swim with, and the ring of fine hairs round one: thin tubes that wave more towards the tip (uv.y 0 to 1).
Shader "PS/Whip"
{
    Properties { _Col("Colour",Color)=(.9,1,.92,.6) _Wave("Size, waves, speed, phase",Vector)=(.3,9,9,0) _Fade("Fade",Range(0,1))=1 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5"}
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"} ZWrite Off Cull Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "PSCommon.hlsl"
            half4 _Col; float4 _Wave; float _Fade;
            struct A { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float s:TEXCOORD2; };
            V vert(A i) { V o; float s = i.uv.y, a = _Wave.x * s * (0.35 + 0.65 * s), ph = s * _Wave.y - _Time.y * _Wave.z + _Wave.w; float3 p = i.v.xyz; p.x += sin(ph) * a; p.y += cos(ph * 0.83 + 1) * a * 0.45; o.wp = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.s = s; return o; }
            half4 frag(V i):SV_Target { float d = distance(i.wp, _WorldSpaceCameraPos); half3 v = (i.wp - _WorldSpaceCameraPos) / d; half r = 1 - abs(dot(normalize(i.n), v)); half a = _Col.a * (0.45 + 0.55 * r) * (1 - 0.5 * i.s) * saturate((d - 0.25) * 2) * exp(-max(0, d - 2) * _PsMurk.w * 1.15) * _Fade; half3 c = _Col.rgb * (_PsAmbTop.rgb * 0.4 + _MainLightColor.rgb * (0.20 + 0.25 * pow(saturate(dot(v, _MainLightPosition.xyz)), 4))); return half4(c * a, a); }
            ENDHLSL
        }
    }
}
