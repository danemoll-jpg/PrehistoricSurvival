// Bark, wood, nest and forest floor on the generated meshes. Textures are laid along the branch (local frame per vertex):
// TANGENT = across-axis X (world), UV1 = along-axis (world), UV0 = position in that frame. COLOR: r moss, g inside wood, b nest, a sky seen.
Shader "PS/Surface"
{
    Properties
    {
        _BaseA("Base",2D)="grey"{} _BaseN("Base normal",2D)="bump"{} _MossA("Moss",2D)="grey"{} _MossN("Moss normal",2D)="bump"{}
        _InA("Inside",2D)="grey"{} _InN("Inside normal",2D)="bump"{} _NestA("Nest",2D)="grey"{} _NestN("Nest normal",2D)="bump"{}
        _Scale("Tiles per unit: base, moss, inside, nest", Vector)=(0.22,0.3,0.2,0.2)
        _Tint("Tint",Color)=(1,1,1,1) _MossTint("Moss tint",Color)=(1,1,1,1) _World("Laid straight in the world (things that never move)",Float)=0 _Wrap("Bark wrapped round the trunk: how many times",Float)=0
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        TEXTURE2D(_BaseA); TEXTURE2D(_BaseN); TEXTURE2D(_MossA); TEXTURE2D(_MossN); TEXTURE2D(_InA); TEXTURE2D(_InN); TEXTURE2D(_NestA); TEXTURE2D(_NestN);
        SAMPLER(sampler_BaseA);
        CBUFFER_START(UnityPerMaterial)
        float4 _Scale; half4 _Tint, _MossTint; half _World, _Wrap;
        CBUFFER_END
        struct A { float4 v:POSITION; float3 n:NORMAL; float4 t:TANGENT; half4 c:COLOR; float4 l:TEXCOORD0; float3 ax:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; half3 n:TEXCOORD1; half3 x:TEXCOORD2; half3 ax:TEXCOORD3; float4 l:TEXCOORD4; half4 c:COLOR; };
        V vert(A i)
        {
            UNITY_SETUP_INSTANCE_ID(i);
            V o; o.wp = TransformObjectToWorld(i.v.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n);
            o.x = TransformObjectToWorldDir(i.t.xyz); o.ax = TransformObjectToWorldDir(i.ax); o.l = i.l; o.c = i.c; return o;
        }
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

            void One(TEXTURE2D(a), TEXTURE2D(nm), float2 uv, float near, half3 T, half3 B, half w, inout half4 col, inout half3 nn)
            {
                float2 dx = ddx(uv), dy = ddy(uv);
                half4 c = SAMPLE_TEXTURE2D_GRAD(a, sampler_BaseA, uv, dx, dy);
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(nm, sampler_BaseA, uv, dx, dy));
                if (near > 0.01)
                {   // close up: the same texture again, five times finer, so there is still detail a few centimetres from the eye
                    float2 u2 = uv * 5.3 + 0.37;
                    half4 d = SAMPLE_TEXTURE2D_GRAD(a, sampler_BaseA, u2, dx * 5.3, dy * 5.3); half3 dn = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(nm, sampler_BaseA, u2, dx * 5.3, dy * 5.3));
                    c.rgb *= lerp(1, 0.5 + d.a, near * 0.75); c.a = lerp(c.a, d.a, near * 0.3); n.xy += dn.xy * near * 0.75;
                }
                col += c * w; nn += (T * n.x + B * n.y) * w;
            }
            void Layer(TEXTURE2D(a), TEXTURE2D(nm), float3 l, float s, float near, half3 w, half3 X, half3 Y, half3 Z, out half4 col, out half3 nn)
            {
                col = 0; nn = 0; float3 p = l * s;
                [branch] if (w.x > 0.03) One(a, nm, p.yz, near, Y, Z, w.x, col, nn);
                [branch] if (w.y > 0.03) One(a, nm, p.xz, near, X, Z, w.y, col, nn);
                [branch] if (w.z > 0.03) One(a, nm, p.xy, near, X, Y, w.z, col, nn);
            }
            // bark with a drawn pattern goes round the trunk like a sleeve, so that no pattern ever crosses another
            void Sleeve(float3 l, half3 X, half3 Y, half3 Z, out half4 c, out half3 nn)
            {
                float a = atan2(l.y, l.x) / 6.2831853, b = frac(a); float2 uv = float2(a * _Wrap, l.z * _Scale.x), dx = ddx(uv), dy = ddy(uv); float bx = ddx(b) * _Wrap, by = ddy(b) * _Wrap; if (abs(bx) + abs(by) < abs(dx.x) + abs(dy.x)) { dx.x = bx; dy.x = by; }
                c = SAMPLE_TEXTURE2D_GRAD(_BaseA, sampler_BaseA, uv, dx, dy); half3 n = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BaseN, sampler_BaseA, uv, dx, dy)); half2 r = normalize(l.xy + 1e-4); nn = (Y * r.x - X * r.y) * n.x + Z * n.y;
            }
            half4 frag(V i) : SV_Target
            {
                if (_World > 0.5) { i.ax = half3(0, 1, 0); i.x = half3(1, 0, 0); i.l = float4(i.wp.x, -i.wp.z, i.wp.y, 1); }
                half3 N = normalize(i.n), Z = normalize(i.ax), X = normalize(i.x - Z * dot(i.x, Z)), Y = cross(Z, X);
                half3 w = abs(half3(dot(N, X), dot(N, Y), dot(N, Z))); w = pow(w, 6); w /= w.x + w.y + w.z; w = saturate(w - 0.03); w /= w.x + w.y + w.z;
                float dist = distance(i.wp, _WorldSpaceCameraPos), near = saturate(1.4 - dist / 22);
                half4 c = 0; half3 n = 0; half sm = 0.12;
                [branch] if (i.c.g < 0.98) { [branch] if (_Wrap > 0.5) Sleeve(i.l.xyz, X, Y, Z, c, n); else Layer(_BaseA, _BaseN, i.l.xyz, _Scale.x, near, w, X, Y, Z, c, n); c.rgb *= _Tint.rgb; }
                [branch] if (i.c.g > 0.02)
                { half4 c2; half3 n2; Layer(_InA, _InN, i.l.xyz, _Scale.z, near, w, X, Y, Z, c2, n2); half k = saturate((i.c.g + (c2.a - c.a) * 0.4 - 0.5) * 4 + 0.5); c = lerp(c, c2, k); n = lerp(n, n2, k); }
                [branch] if (i.c.b > 0.02)
                { half4 c2; half3 n2; Layer(_NestA, _NestN, i.wp.xzy, _Scale.w, near, half3(0, 0, 1), half3(1, 0, 0), half3(0, 0, 1), half3(0, 1, 0), c2, n2); half k = saturate((i.c.b + (c2.a - c.a) * 0.5 - 0.5) * 5 + 0.5); c = lerp(c, c2, k); n = lerp(n, n2, k); }
                [branch] if (i.c.r > 0.02)
                { half4 c2; half3 n2; Layer(_MossA, _MossN, i.l.xyz, _Scale.y, near, w, X, Y, Z, c2, n2); c2.rgb *= _MossTint.rgb; half k = saturate((i.c.r + (c2.a - c.a) * 0.45 - 0.5) * 5 + 0.5); c = lerp(c, c2, k); n = lerp(n, n2, k); sm = lerp(sm, 0.05, k); }
                half tone = i.l.w * lerp(0.62, 1.38, SAMPLE_TEXTURE2D(_BaseA, sampler_BaseA, i.l.yz * _Scale.x * 0.13 + i.l.x * 0.01).a); c.rgb *= tone;
                half3 nn = normalize(N + n * 1.15);
                half ao = lerp(0.35, 1, c.a);
                half out0 = saturate(i.c.a * 1.6 - 0.15) * (1 - saturate(i.c.b * 2)); half lum = dot(c.rgb, half3(0.3, 0.55, 0.15)); c.rgb = lerp(c.rgb, lum * half3(0.30, 0.28, 0.27) + half3(0.10, 0.10, 0.10) * saturate(nn.y) * _PsSeason2.y, _PsSeason.w * out0);
                half fr = _PsSeason.y * out0 * smoothstep(0.25, 0.85, nn.y + (c.a - 0.5) * 0.7); c.rgb = lerp(c.rgb, half3(0.62, 0.68, 0.76), fr * 0.72); sm = lerp(sm, 0.3, fr);
                half wet = _PsWet.x * i.c.a; c.rgb *= 1 - 0.35 * wet; sm = lerp(sm, 0.72, wet * (0.4 + 0.6 * (1 - c.a)));
                return PsLit(i.wp, i.cs, nn, c.rgb, sm, ao, i.c.a, 0);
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
            float4 sv(A i):SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return PsShadowClip(TransformObjectToWorld(i.v.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 sf():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_instancing
            half4 df(V i):SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_instancing
            half4 nf(V i):SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
