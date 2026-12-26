// Many small silver fish drawn at once; each bends as it swims, and flashes when its side catches the light.
Shader "PS/Fish"
{
    Properties { _MainTex("Colour",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Bend("Bend: size, waves, speed",Vector)=(0.055,7,15,0) }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #pragma target 4.5
        #pragma multi_compile_instancing
        #include "PSCommon.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint; float4 _Bend;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half h:TEXCOORD3; };
        V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); float id = 0;
            #if defined(UNITY_INSTANCING_ENABLED)
            id = unity_InstanceID;
            #endif
            i.v.x += sin(_Time.y * _Bend.z + id * 1.7 + i.v.z * _Bend.y) * _Bend.x * saturate(0.35 - i.v.z); o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.h = frac(id * 0.618); return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 frag(V i):SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb; half g = dot(c, half3(0.3, 0.55, 0.15)); c = lerp(c, g * half3(0.95, 1.05, 1.12) * 1.35, 0.7) * _Tint.rgb * (0.8 + 0.45 * i.h); half3 n = normalize(i.n);
                half4 o = PsLit(i.wp, i.cs, n, c, 0.62, 1, 1, 0); half3 v = GetWorldSpaceNormalizeViewDir(i.wp), h = normalize(v + _MainLightPosition.xyz + half3(0, 0.6, 0)); o.rgb += PsSunk(_MainLightColor.rgb * pow(saturate(dot(n, h)), 26) * 0.45, i.wp, half3(0, 1, 0)); return o;
            }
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
