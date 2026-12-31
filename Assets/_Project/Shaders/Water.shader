// The river's surface, from above (the far bank mirrored in it) and from below (a round window to the sky, a silver roof round it).
// The murk itself is in Mist.shader; this only lays the reflections over it.
Shader "PS/Water"
{
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50"} ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "PSCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            half4 _PsSkyTop, _PsSkyLow, _MistSun, _MistSky; float4 _MistP; float4 _PsRings[10]; // rings: x, z, age, strength
            struct V { float4 cs:SV_POSITION; float3 wp:TEXCOORD0; };
            V vert(float4 v:POSITION) { V o; o.wp = TransformObjectToWorld(v.xyz); o.cs = TransformWorldToHClip(o.wp); return o; }
            // whole-number hash: the old one could jump along a cell's edge far from the middle of the map, which cut bright dashes into the surface
            float Wh(int2 p) { uint2 q = uint2(p) * uint2(1597334673u, 3812015801u); return float((q.x ^ q.y) * 1597334673u) * (1.0 / 4294967295.0); }
            float Wv(float2 x) { float2 fl = floor(x), f = x - fl; int2 i = int2(fl); f = f * f * (3 - 2 * f); return lerp(lerp(Wh(i), Wh(i + int2(1, 0)), f.x), lerp(Wh(i + int2(0, 1)), Wh(i + int2(1, 1)), f.x), f.y); }
            float Hgt(float2 p, float t) { float2 f = float2(0, -t * 0.9); return Wv(p * 0.32 + f * 0.32) * 1.5 + Wv(p * 0.9 + f + float2(t * 0.4, 0)) * 0.55 + Wv(p * 2.6 + f * 1.7 - float2(t * 0.8, 0)) * 0.16 + (_PsSea.x > 0 ? Wv(p * 0.05 + float2(t * 0.10, t * 0.22)) * 24 + Wv(p * 0.13 - float2(t * 0.25, t * 0.1)) * 8 : 0); }
            half3 Normal(float2 p, float dist)
            {
                float t = _Time.y, e = 0.12 + dist * 0.004; float h = Hgt(p, t); float2 g = float2(Hgt(p + float2(e, 0), t) - h, Hgt(p + float2(0, e), t) - h) / e * 0.055;
                for (int i = 0; i < 10; i++) { float4 r = _PsRings[i]; if (r.w <= 0) continue; float2 q = p - r.xy; float l = length(q) + 1e-3, w = l - r.z * 7; g += q / l * cos(w * 2.6) * exp(-w * w * 0.35) * r.w * exp(-r.z * 1.3) * 0.5; }
                return normalize(half3(-g.x, 1, -g.y));
            }
            half3 SkyAt(float3 d) { float c = saturate(dot(d, _MainLightPosition.xyz)); return lerp(_PsSkyLow.rgb, _PsSkyTop.rgb, pow(saturate(d.y), 0.6)) + _MainLightColor.rgb * (pow(c, 700) * 10 + pow(c, 24) * 0.2); }
            half3 Mirror(float3 p, float3 r, float2 px)
            {
                float j = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))), t = 0.4 + j * 0.8; half3 sky = SkyAt(r); half3 haze = _MistSky.rgb * 1.1 + _MistSun.rgb * 0.18; sky = lerp(sky, haze, saturate(1 - r.y * 2.2) * 0.75);
                for (int i = 0; i < 26; i++)
                {
                    float3 q = p + r * t; float4 c = TransformWorldToHClip(q); if (c.w <= 0) break; float2 uv = c.xy / c.w * float2(0.5, 0.5 * _ProjectionParams.x) + 0.5; if (any(abs(uv - 0.5) > 0.5)) break;
                    float sd = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), over = c.w - sd;
                    if (over > 0 && over < t * 0.35 + 1.5) { float fade = saturate((0.5 - abs(uv.x - 0.5)) * 9) * saturate((0.5 - abs(uv.y - 0.5)) * 9); half3 s = SampleSceneColor(uv); s = lerp(s, haze, 1 - exp(-_MistP.x * 0.8 * (t + sd * 0.3))); return lerp(sky, s, fade); }
                    t *= 1.27;
                }
                return sky;
            }
            half4 frag(V i):SV_Target
            {
                float3 o = _WorldSpaceCameraPos, d = i.wp - o; float dist = length(d); d /= dist; half3 n = Normal(i.wp.xz, dist); half calm = saturate(1 - dist / (260 + 1300 * _PsSea.x)); n = normalize(lerp(half3(0, 1, 0), n, 0.25 + 0.75 * calm));
                float2 uv = i.cs.xy * (_ScreenParams.zw - 1); float behind = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - i.cs.w;
                if (o.y > _PsWater.x)
                {
                    half c = saturate(dot(-d, n)); half F = 0.022 + 0.978 * pow(1 - c, 5); float3 r = reflect(d, n); r.y = abs(r.y) + 0.004; r = normalize(r); half3 m = Mirror(i.wp, r, i.cs.xy);
                    half sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.wp)); half3 h = normalize(_MainLightPosition.xyz - d); m += _MainLightColor.rgb * sh * pow(saturate(dot(n, h)), 900) * 6; m = lerp(m, _MistSky.rgb * 1.1 + _MistSun.rgb * 0.18, 1 - exp(-_MistP.x * 0.8 * dist));
                    return half4(m * (1 - _PsSea.y), F * saturate(behind * 3 + 0.15));
                }
                // from below: past about 49 degrees everything is mirrored
                n = -n; half c = saturate(dot(-d, n)); half k = 1 - 1.777 * (1 - c * c); half F = k <= 0 ? 1 : saturate(0.03 + pow(1 - sqrt(k), 4)); 
                half fade = exp(-dist * _PsMurk.w * 0.9); half3 deep = _PsMurk.rgb * (_PsAmbTop.rgb * 0.42 + _MistSun.rgb * 0.12); float2 rp = (i.wp.xz + n.xz * 5) * lerp(1, 0.22, _PsSea.x); half rip = Wv(mul(float2x2(0.80, 0.60, -0.60, 0.80), rp) * 0.95 + _Time.y * 0.7) * Wv(mul(float2x2(0.45, -0.89, 0.89, 0.45), rp) * 0.37 - _Time.y * 0.3);
                half3 roof = deep * (0.75 + 2.1 * rip); half3 rim = _MainLightColor.rgb * _PsMurk.rgb * smoothstep(-0.12, 0.02, k) * smoothstep(0.3, 0.02, k) * 0.5; return half4(lerp(deep, roof + rim, fade), F * smoothstep(lerp(0.02, 0.004, _PsSea.x), lerp(0.45, 0.10, _PsSea.x), fade)); // far away the murk already drawn behind it takes over
            }
            ENDHLSL
        }
    }
}
