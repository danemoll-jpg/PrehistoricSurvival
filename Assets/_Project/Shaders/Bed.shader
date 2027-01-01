// The river's bed and banks: mud, gravel, fallen leaves and green growth by vertex colour (r green, g leaves, b gravel, a sky seen);
// what the falling water leaves behind is first dark and shining, then dries and cracks.
Shader "PS/Bed"
{
    Properties { _MudA("Mud",2D)="grey"{} _MudN("Mud n",2D)="bump"{} _StoneA("Gravel",2D)="grey"{} _StoneN("Gravel n",2D)="bump"{} _LeafA("Litter",2D)="grey"{} _LeafN("Litter n",2D)="bump"{} _GreenA("Green",2D)="grey"{} _GreenN("Green n",2D)="bump"{} _DryA("Cracked",2D)="grey"{} _DryN("Cracked n",2D)="bump"{} _Scale("Tiles per unit",Vector)=(0.08,0.10,0.10,0.2) _Steep("Steep banks seen from the side",Float)=0 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        TEXTURE2D(_MudA); TEXTURE2D(_MudN); TEXTURE2D(_StoneA); TEXTURE2D(_StoneN); TEXTURE2D(_LeafA); TEXTURE2D(_LeafN); TEXTURE2D(_GreenA); TEXTURE2D(_GreenN); TEXTURE2D(_DryA); TEXTURE2D(_DryN); SAMPLER(sampler_MudA); float4 _PsSnow; /* x: how much snow lies, y: its glitter */ float4 _PsDry; // x: how far the water has fallen since it was high, y: how hot and dry the day is
        CBUFFER_START(UnityPerMaterial)
        float4 _Scale; float _Steep;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; half4 c:COLOR; };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; };
        V vert(A i) { V o; o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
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
            void L(TEXTURE2D(a), TEXTURE2D(b), float2 uv, float near, out half4 c, out half3 n)
            {
                float2 dx = ddx(uv), dy = ddy(uv); c = SAMPLE_TEXTURE2D_GRAD(a, sampler_MudA, uv, dx, dy); n = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(b, sampler_MudA, uv, dx, dy));
                if (near > 0.01) { float2 u = uv * 4.7 + 0.31; half4 d = SAMPLE_TEXTURE2D_GRAD(a, sampler_MudA, u, dx * 4.7, dy * 4.7); c.rgb *= lerp(1, 0.55 + 0.9 * d.a, near * 0.6); c.a = lerp(c.a, d.a, near * 0.25); n.xy += UnpackNormal(SAMPLE_TEXTURE2D_GRAD(b, sampler_MudA, u, dx * 4.7, dy * 4.7)).xy * near * 0.6; }
            }
            #define SNH(p) (PsNoise2((p) * float2(0.10, 0.34)) * 1.5 + PsNoise2((p) * float2(0.5, 1.3)) * 0.42 * saturate(1.4 - dist / 60) + PsNoise2((p) * 3.1) * 0.10 * near)
            half4 frag(V i):SV_Target
            {
                float dist = distance(i.wp, _WorldSpaceCameraPos), near = saturate(1.4 - dist / 16); float2 p = i.wp.xz + i.wp.y * float2(0.4, 0.3); half flat = 1; if (_Steep > 0.5) { half3 an = abs(normalize(i.n)); flat = saturate((an.y - 0.84) * 9) * saturate((-0.6 - i.wp.y) * 1.3); if (an.y < 0.74 + 0.08 * (PsNoise2(i.wp.xz * 0.9) - 0.5)) p = an.x > an.z ? i.wp.zy : i.wp.xy; } half wob = PsNoise2(i.wp.xz * 0.13) + 0.5 * PsNoise2(i.wp.xz * 0.6) - 0.75; float above = i.wp.y - _PsWater.x;
                half4 c, c2; half3 n, n2; L(_MudA, _MudN, p * _Scale.x, near, c, n); c.rgb *= 0.86 + 0.28 * PsNoise2(i.wp.xz * 0.05);
                #define MIX(w, ta, tb, s, h) { half ww = (w); if (ww > 0.02) { L(ta, tb, p * (s), near, c2, n2); half k = saturate((ww + (c2.a - c.a) * h - 0.5) * 5 + 0.5); c = lerp(c, c2, k); n = lerp(n, n2, k); } }
                half dry = saturate((above - 1.2 - wob * 1.6) * 0.5) * saturate(-i.wp.y * 0.5 + 1.2) * saturate(_PsDry.x * 0.3) * flat; MIX(dry, _DryA, _DryN, 0.045, 0.3)
                MIX(i.c.b, _StoneA, _StoneN, _Scale.y, 0.5) MIX(i.c.g, _LeafA, _LeafN, _Scale.z, 0.4) { half3 was = c.rgb; MIX(i.c.r, _GreenA, _GreenN, _Scale.w, 0.4) half gk = saturate(c.g * 1.6 - c.r * 1.5) * saturate(i.c.r * 1.5); c.rgb = lerp(c.rgb, c.rgb * half3(0.95, 0.62, 0.8) + was * 0.12, saturate(gk * 6)); }
                half snow = 0; if (_PsSnow.x > 0.01) { float2 q = float2(i.wp.x * 0.8 + i.wp.z * 0.6, i.wp.z * 0.8 - i.wp.x * 0.6); snow = saturate((_PsSnow.x * 1.9 - 0.75 + wob * 0.9 - i.c.g * 1.6 - (1 - saturate(i.c.a * 1.9 - 0.25)) * 2.2 - (c.a - 0.4) * 0.7 * (1.3 - _PsSnow.x)) * 3) * saturate((normalize(i.n).y - 0.60) * 5) * saturate(above * 2.5 - 0.4);
                    if (snow > 0.01) { 
                    float e = 0.12 + dist * 0.006; float h0 = SNH(q); half2 g = half2(SNH(q + float2(e, 0)) - h0, SNH(q + float2(0, e)) - h0) / e * 0.42; g = half2(g.x * 0.8 - g.y * 0.6, g.x * 0.6 + g.y * 0.8); n = normalize(lerp(n, half3(-g.x, -g.y, 1), snow)); c.rgb = lerp(c.rgb, half3(0.47, 0.52, 0.59) * (0.93 + 0.09 * h0), snow); c.a = lerp(c.a, 1, snow); } }
                half N1 = 0; half3 N = normalize(i.n), T = normalize(cross(N, half3(0, 0, 1))), B = cross(N, T); half3 nn = normalize(-T * n.x + B * n.y + N * max(n.z, 0.3));
                half wet = saturate(1 - (above + wob * 1.2) / 2.4), film = above > 0 ? saturate(wet * 1.4 - (1 - c.a) * 0.0) * (1 - dry) : 0; c.rgb *= lerp(1, 0.52, wet * (1 - dry * 0.6) * (1 - snow)); half sm = lerp(lerp(0.12, 0.34, snow), 0.86, film * (1 - snow) * saturate(1.15 - c.a * 0.55));
                // a thin green-brown coat on whatever lies under water for long
                half slime = saturate(-above * 0.3) * saturate(PsNoise2(i.wp.xz * 0.22 + 7) * 1.7 - 0.5) * saturate(N.y); c.rgb = lerp(c.rgb, half3(0.075, 0.088, 0.026) * (0.6 + c.a), slime * 0.65);
                half4 o4 = PsLit(i.wp, i.cs, nn, c.rgb, sm, 0.6 + 0.4 * c.a, i.c.a, 0); if (snow > 0.5 && dist < 90) { float2 f = floor(i.wp.xz * 9); float h1 = PsHash(f * 1.31 + 5), tw = frac(h1 * 57 + dot(normalize(_WorldSpaceCameraPos - i.wp), half3(7, 3, 9))); o4.rgb += _MainLightColor.rgb * MainLightRealtimeShadow(TransformWorldToShadowCoord(i.wp)) * step(0.985, h1) * step(0.72, tw) * _PsSnow.y * saturate(1.2 - dist / 75) * 0.6; } return o4;
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float4 sv(A i):SV_POSITION { return PsShadowClip(TransformObjectToWorld(i.v.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 sf():SV_Target { return 0; }
            ENDHLSL }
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
