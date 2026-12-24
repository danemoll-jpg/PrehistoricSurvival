// Food, creatures and other moving things: normal textured models, lit like the world. _Vis (sky seen) is set per object by SkyProbe.cs.
Shader "PS/Prop"
{
    Properties { _MainTex("Colour",2D)="white"{} [Normal]_Nrm("Normal",2D)="bump"{} _Rough("Roughness",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Smooth("Smoothness scale",Range(0,1))=0.8 _Vis("Sky seen",Range(0,1))=1 _Glow("Highlight",Range(0,1))=0 _Swim("Bend: size, waves, speed, phase",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Nrm); TEXTURE2D(_Rough);
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint; half _Smooth, _Vis, _Glow; float4 _Swim;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; half4 t:TEXCOORD2; float2 uv:TEXCOORD3; };
        V vert(A i) { V o; if (_Swim.x > 0) i.v.x += sin(_Time.y * _Swim.z + _Swim.w + i.v.z * _Swim.y) * _Swim.x * saturate(0.6 - i.v.z); o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.uv = i.uv; return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 frag(V i):SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Tint.rgb; half r = SAMPLE_TEXTURE2D(_Rough, sampler_MainTex, i.uv).g;
                half3 nt = UnpackNormal(SAMPLE_TEXTURE2D(_Nrm, sampler_MainTex, i.uv)), N = normalize(i.n), T = normalize(i.t.xyz), B = cross(N, T) * i.t.w;
                half3 n = normalize(T * nt.x + B * nt.y + N * nt.z);
                half4 o = PsLit(i.wp, i.cs, n, c, saturate(1 - r) * _Smooth, 1, _Vis, 0);
                half rim = pow(1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(i.wp))), 2.5); o.rgb += _Glow * rim * half3(1.0, 0.85, 0.5) * 0.6; return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float4 sv(A i):SV_POSITION { return PsShadowClip(TransformObjectToWorld(i.v.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 sf():SV_Target { return 0; }
            ENDHLSL
        }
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
