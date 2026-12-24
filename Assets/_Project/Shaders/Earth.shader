// Dry ground that can be dug into: sand, cracked mud, gravel, stone and (after the rains) green on top; layered red and grey-green earth inside.
// vertex: colour r cracked, g where green will grow, b gravel, a sky seen; uv x = depth under the old surface (only where dug), y = stone.
Shader "PS/Earth"
{
    Properties { _SandA("Sand",2D)="grey"{} _SandN("Sand n",2D)="bump"{} _DryA("Cracked",2D)="grey"{} _DryN("Cracked n",2D)="bump"{} _StoneA("Gravel",2D)="grey"{} _StoneN("Gravel n",2D)="bump"{} _GreenA("Green",2D)="grey"{} _GreenN("Green n",2D)="bump"{} _EarthA("Earth",2D)="grey"{} _EarthN("Earth n",2D)="bump"{} _RockA("Rock",2D)="grey"{} _RockN("Rock n",2D)="bump"{} }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        TEXTURE2D(_SandA); TEXTURE2D(_SandN); TEXTURE2D(_DryA); TEXTURE2D(_DryN); TEXTURE2D(_StoneA); TEXTURE2D(_StoneN); TEXTURE2D(_GreenA); TEXTURE2D(_GreenN); TEXTURE2D(_EarthA); TEXTURE2D(_EarthN); TEXTURE2D(_RockA); TEXTURE2D(_RockN); SAMPLER(sampler_SandA); float4 _PsGrown; // x: how green the land is, y: how wet the ground is all over
        CBUFFER_START(UnityPerMaterial)
        float _Unused;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 uv:TEXCOORD0; };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:COLOR; };
        V vert(A i) { V o; o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; return o; }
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
            void L(TEXTURE2D(a), TEXTURE2D(b), float2 uv, float2 dx, float2 dy, float near, out half4 c, out half3 n)
            {
                c = SAMPLE_TEXTURE2D_GRAD(a, sampler_SandA, uv, dx, dy); n = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(b, sampler_SandA, uv, dx, dy));
                if (near > 0.01) { float2 u = uv * 5.3 + 0.31; half4 d = SAMPLE_TEXTURE2D_GRAD(a, sampler_SandA, u, dx * 5.3, dy * 5.3); c.rgb *= lerp(1, 0.55 + 0.9 * d.a, near * 0.6); c.a = lerp(c.a, d.a, near * 0.25); n.xy += UnpackNormal(SAMPLE_TEXTURE2D_GRAD(b, sampler_SandA, u, dx * 5.3, dy * 5.3)).xy * near * 0.4; }
            }
            // one texture laid on from whichever side it faces, two where they meet
            void Tri(TEXTURE2D(a), TEXTURE2D(b), float3 p, float3 px, float3 py, half3 N, float s, float near, out half4 c, out half3 wn)
            {
                half3 w = pow(abs(N), 5); w /= w.x + w.y + w.z; c = 0; wn = 0; half4 k; half3 t;
                if (w.y > 0.03) { L(a, b, p.xz * s, px.xz * s, py.xz * s, near, k, t); c += k * w.y; wn += w.y * half3(t.x, t.z * sign(N.y), t.y); }
                if (w.x > 0.03) { L(a, b, p.zy * s, px.zy * s, py.zy * s, near, k, t); c += k * w.x; wn += w.x * half3(t.z * sign(N.x), t.y, t.x); }
                if (w.z > 0.03) { L(a, b, p.xy * s, px.xy * s, py.xy * s, near, k, t); c += k * w.z; wn += w.z * half3(t.x, t.y, t.z * sign(N.z)); }
                wn = normalize(wn + N * 0.35);
            }
            half4 frag(V i):SV_Target
            {
                float dist = distance(i.wp, _WorldSpaceCameraPos), near = saturate(1.4 - dist / 13); float3 p = i.wp, px = ddx(p), py = ddy(p); half3 N = normalize(i.n); half big = PsNoise2(p.xz * 0.045), wob = PsNoise2(p.xz * 0.13 + 9) + 0.5 * PsNoise2(p.xz * 0.6) - 0.75; float above = p.y - _PsWater.x; if (_PsWater.w < 0.5) above = 99;
                half in_ = saturate(i.uv.x * 2.2), rock = saturate((i.uv.y + wob * 0.25 - 0.5) * 5 + 0.5) * (1 - in_); half4 c = 0; half3 n = N;
                if (in_ < 0.99 && rock < 0.99)
                {
                    float2 q = p.xz + p.y * float2(0.25, 0.2), dx = px.xz + px.y * float2(0.25, 0.2), dy = py.xz + py.y * float2(0.25, 0.2); half4 c2; half3 t, t2; L(_SandA, _SandN, q * 0.060, dx * 0.060, dy * 0.060, near, c, t); c.rgb *= lerp(half3(0.80, 0.82, 0.90), half3(1.12, 1.05, 0.96), big);
                    #define MIX(w, ta, tb, s, h) { half ww = (w); if (ww > 0.02) { L(ta, tb, q * (s), dx * (s), dy * (s), near, c2, t2); half k = saturate((ww + (c2.a - c.a) * h - 0.5) * 4 + 0.5); c = lerp(c, c2, k); t = lerp(t, t2, k); } }
                    { half4 was = c; half dry = i.c.r + wob * 0.35; MIX(dry, _DryA, _DryN, 0.048, 0.3) c.rgb *= lerp(1, half3(1.06, 0.88, 0.74), saturate(dry)); }
                    MIX(i.c.b + wob * 0.2, _StoneA, _StoneN, 0.085, 0.5)
                    half gr = saturate(_PsGrown.x * 1.5 - 0.5 + (i.c.g - 0.5) + wob * 0.5) * saturate(_PsGrown.x * 3); if (gr > 0.02) { half3 was = c.rgb; MIX(gr, _GreenA, _GreenN, 0.18, 0.4) half gk = saturate(c.g * 1.6 - c.r * 1.5) * gr; c.rgb = lerp(c.rgb, c.rgb * half3(0.95, 0.62, 0.8) + was * 0.10, saturate(gk * 6)); }
                    half3 T = normalize(cross(N, half3(0, 0, 1))), B = cross(N, T); n = normalize(-T * t.x + B * t.y + N * max(t.z, 0.3));
                }
                half ao = 0.6 + 0.4 * c.a;
                if (rock > 0.01) { half4 r; half3 rn; Tri(_RockA, _RockN, p, px, py, N, 0.055, near, r, rn); r.rgb *= 0.8 + 0.4 * big; c = lerp(c, r, rock); n = normalize(lerp(n, rn, rock)); }
                half moist = 0;
                if (in_ > 0.01)
                {   // the cut earth: red and grey-green beds, one above the other, damp further down
                    half4 e; half3 en; Tri(_EarthA, _EarthN, p, px, py, N, 0.16, near, e, en); float y = p.y * 0.42 + 0.9 * PsNoise2(p.xz * 0.07) + 0.12 * PsNoise2(p.xz * 0.9 + p.y * 2); half bed = PsNoise2(float2(floor(y) * 3.7, 2.3)), edge = saturate(abs(frac(y) - 0.5) * 12 - 5);
                    half3 tone = bed < 0.33 ? half3(1.22, 0.92, 0.80) : bed < 0.62 ? half3(1.30, 1.10, 0.92) : bed < 0.82 ? half3(0.88, 0.98, 0.92) : half3(1.42, 1.32, 1.12); e.rgb *= tone * 1.35 * (1 - 0.18 * edge); moist = saturate(i.uv.x * 0.10 - 0.25) * 0.6; c = lerp(c, e, in_); n = normalize(lerp(n, en, in_)); ao = lerp(ao, 0.45 + 0.55 * e.a, in_);
                }
                half wet = max(saturate(1 - (above + wob * 1.1) / 1.9), max(moist, _PsWet.x * 0.85 * (1 - in_ * 0.4))); wet = max(wet, _PsGrown.y * 0.55); half film = above > 0 ? saturate(wet * 1.3 - 0.35) : 0; c.rgb *= lerp(1, half3(0.50, 0.47, 0.45), wet); half sm = lerp(0.08, 0.72, film * saturate(1.15 - c.a * 0.6));
                half4 o = PsLit(p, i.cs, n, c.rgb, sm, ao, i.c.a, 0);
                // eyes used to the dark, and whiskers: what is close in a tunnel can always be made out
                half dark = in_ * saturate(1 - i.c.a * 1.6); if (dark > 0.01) { half3 vd = normalize(_WorldSpaceCameraPos - p); o.rgb += c.rgb * ao * ao * (0.25 + 0.75 * saturate(dot(n, vd))) * dark * (3.0 * exp(-dist * 0.17) + 0.22) * half3(1.0, 1.02, 1.0); }
                return o;
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0 Cull Off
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
