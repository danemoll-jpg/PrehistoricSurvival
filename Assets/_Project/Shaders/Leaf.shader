// Every leaf, frond, moss tuft and fallen leaf: cards from one atlas, two sided, light shining through, moving in the wind.
// COLOR: r wind, g tint shade, b yellowing, a sky seen.
Shader "PS/Leaf"
{
    Properties { _MainTex("Atlas",2D)="white"{} _Cut("Cutoff",Range(0,1))=0.42 _Tint("Tint",Color)=(1,1,1,1) _Trans("Light through",Range(0,3))=1.3 _Part("Parts before the eye",Float)=0 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Cull Off
        HLSLINCLUDE
        #define PS_LEAF
        #include "PSCommon.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_TexelSize; half4 _Tint; half _Cut, _Trans, _Part;
        CBUFFER_END
        float _PsClear; // the owl looks through the leaves around it: how far out they thin (0 = not at all)
        struct A { float4 v:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:COLOR; };
        // tall grass bows to whoever stands in it: close to the eye it stays under the line of sight, further off it stands at full height
        float3 Pos(A i)
        {
            float3 p = TransformObjectToWorld(i.v.xyz); p += PsWindOffset(p, i.c.r);
            if (_Part > 0) { float3 o = TransformObjectToWorld(float3(0, 0, 0)), e = _PsEye.w > 0 ? _PsEye.xyz : _WorldSpaceCameraPos; float d = distance(o.xz, e.xz), top = max(1.2, e.y - 1.6 + d * 0.055 - o.y), h = p.y - o.y; p.y = o.y + min(h, top * (1 - exp(-h / top)) * 1.25); float2 off = (p.xz - e.xz); float m = max(length(off), 0.01); p.xz += off / m * saturate(1 - m / 4.5) * 2.2 * saturate(h / 5); }
            return p;
        }
        V vert(A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.wp = Pos(i); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; return o; }
        // a leaf right in front of the eye melts away instead of filling the picture
        void Near(V i) { float d = distance(i.wp, _WorldSpaceCameraPos); if (_PsClear > 1 && d < _PsClear && !(i.uv.x >= 0.75 && i.uv.y >= 0.5 && i.uv.y <= 0.75)) clip(max(0.07, (d / _PsClear - 0.35) / 0.65) - InterleavedGradientNoise(i.cs.xy, _Time.y * 60 % 8)); if (d < 1.0) clip((d - 0.45) / 0.55 - InterleavedGradientNoise(i.cs.xy, _Time.y * 60 % 8)); }
        half4 Tex(float2 uv)
        {   // keeps far leaves from thinning out as the mip level rises
            half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv); float2 d = fwidth(uv * _MainTex_TexelSize.zw); float mip = max(0, log2(max(d.x, d.y)));
            t.a *= 1 + mip * 0.22; clip(t.a - _Cut); return t;
        }
        half Moss(float2 uv) { return step(0.75, uv.x) * step(0.5, uv.y) * step(uv.y, 0.75); }
        // autumn, winter and fire take whole leaves, never moss, and little of what grows on the ground
        void Gone(float2 uv, half shade, float3 wp) { half h = frac(shade * 97.31), high = saturate((wp.y - 9) / 6); clip(h - _PsSeason.z * lerp(lerp(0.15, 0.45, _PsSeason2.y), 1.02, high) + Moss(uv) * 2); }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                Near(i); Gone(i.uv, i.c.g, i.wp); half4 t = Tex(i.uv); half3 c = t.rgb * _Tint.rgb * i.c.g; half moss = step(0.75, i.uv.x) * step(0.5, i.uv.y) * step(i.uv.y, 0.75); c *= lerp(1, half3(0.66, 0.82, 0.50) * lerp(0.25, 1.05, saturate((frac(i.uv.y * 4) - 0.03) * 2.6)), moss); half h = frac(i.c.g * 41.7), lum = dot(c, half3(0.3, 0.55, 0.15)); half3 fall = h > 0.6 ? half3(2.1, 0.62, 0.22) : half3(2.0, 1.25, 0.22); c = lerp(c, lum * fall, saturate(_PsSeason.x * (0.35 + h)) * (1 - 0.75 * moss));
                c = lerp(c, c * half3(0.95, 1.22, 0.75), _PsSeason2.x * (1 - moss)); c = lerp(c, half3(0.72, 0.78, 0.86) * (0.5 + 1.2 * lum), _PsSeason.y * i.c.a * lerp(0.42, 0.55, moss));
                half low = 1 - saturate((i.wp.y - 9) / 6), green = saturate((c.g - c.r) * 14); c = lerp(c, lum * half3(0.20, 0.19, 0.18), _PsSeason.w * (1 - low * green * _PsSeason2.y)); c = lerp(c, c * half3(0.95, 1.5, 0.6), _PsSeason2.y * low * green);
                c = lerp(c, c * half3(1.5, 1.05, 0.4), i.c.b);
                half3 n = normalize(i.n); n = front || moss > 0.5 ? n : -n;
                half3 tr = c * c * _Trans * half3(1.5, 1.6, 0.6) * (1 - 0.82 * moss);
                return PsLit(i.wp, i.cs, n, c, lerp(0.28 + 0.3 * _PsWet.x, 0.04, moss), 1, i.c.a, tr);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            #pragma multi_compile_instancing
            V sv(A i) { UNITY_SETUP_INSTANCE_ID(i); V o=(V)0; o.wp = Pos(i); o.cs = PsShadowClip(o.wp, 0); o.uv = i.uv; o.c = i.c; return o; }
            half4 sf(V i):SV_Target { Gone(i.uv, i.c.g, i.wp); clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - 0.35); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_instancing
            half4 df(V i):SV_Target { Near(i); Gone(i.uv, i.c.g, i.wp); Tex(i.uv); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_instancing
            half4 nf(V i, bool front:SV_IsFrontFace):SV_Target { Near(i); Gone(i.uv, i.c.g, i.wp); Tex(i.uv); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
