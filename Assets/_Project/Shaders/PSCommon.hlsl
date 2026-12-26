#ifndef PS_COMMON
#define PS_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// set every frame by Daylight.cs
half4 _PsAmbTop, _PsAmbMid, _PsAmbLow, _PsBounce; // sky light from above, the side, below; warm light bounced around inside hollows
float4 _PsWind;   // xz direction, w strength
half4 _PsSeason, _PsSeason2; // autumn, frost, share of leaves gone, burnt; spring, the year after
half4 _PsWet;     // x = how wet everything is

float4 _PsWater;  // the river: height of its surface, how fast light fades, strength of the moving light patterns, 1 = there is water (0 in the forest)
float4 _PsSea;    // x = 1 in the open sea: longer waves, wider nets of light
half4 _PsMurk;    // colour of the murk, density
float PsHash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 17.13); }
float PsNoise2(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(PsHash(i), PsHash(i + float2(1, 0)), f.x), lerp(PsHash(i + float2(0, 1)), PsHash(i + float2(1, 1)), f.x), f.y); }
// bright nets of light that ripples throw on the bottom
half PsCaustic(float2 p, float t)
{
    float2 q = fmod(abs(p) + 31.4, 6.2831853) - 250.0, i = q; float c = 1;
    for (int n = 0; n < 4; n++) { float a = t * (1.0 - 3.5 / (n + 1.0)); i = q + float2(cos(a - i.x) + sin(a + i.y), sin(a - i.y) + cos(a + i.x)); c += 1.0 / length(float2(q.x / (sin(i.x + a) / 0.005), q.y / (cos(i.y + a) / 0.005))); }
    c = 1.17 - pow(c / 4, 1.4); return saturate(pow(abs(c), 8.0));
}
half3 PsSunk(half3 rgb, float3 wpos, half3 n)
{
    float dep = _PsWater.x - wpos.y; if (_PsWater.w < 0.5 || dep <= 0) return rgb;
    float3 L = _MainLightPosition.xyz; float2 q = wpos.xz - L.xz / max(L.y, 0.35) * dep; half c = PsCaustic(q * lerp(0.42, 0.15, _PsSea.x), _Time.y * 0.55) * saturate(n.y * 0.8 + 0.35) * exp(-dep * lerp(0.05, 0.014, _PsSea.x));
    return rgb * exp(-dep * _PsWater.y * lerp(half3(1.35, 1.0, 1.7), half3(3.4, 1.0, 0.4), _PsSea.x)) /* clear sea: red goes first, blue stays */ * (0.72 + c * _PsWater.z);
}
half3 PsAmbient(half3 n) { return n.y > 0 ? lerp(_PsAmbMid.rgb, _PsAmbTop.rgb, n.y) : lerp(_PsAmbMid.rgb, _PsAmbLow.rgb, -n.y); }

// vis = share of the sky this point can see (baked per vertex, or probed for moving things)
half4 PsLit(float3 wpos, float4 cs, half3 n, half3 albedo, half smooth, half ao, half vis, half3 trans)
{
    InputData d = (InputData)0;
    d.positionWS = wpos; d.positionCS = cs; d.normalWS = normalize(n); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(wpos);
    d.shadowCoord = TransformWorldToShadowCoord(wpos); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs); d.shadowMask = 1;
    d.bakedGI = PsAmbient(d.normalWS);
    half3 bounce = albedo * _PsBounce.rgb * saturate(1 - vis) * ao;
    #if defined(PS_LEAF)
    Light l = GetMainLight(d.shadowCoord, wpos, 1);
    half back = saturate(dot(-d.normalWS, l.direction)); half see = pow(saturate(dot(-d.viewDirectionWS, l.direction)), 6);
    bounce += trans * l.color * l.shadowAttenuation * (back * 0.75 + see * 0.9);
    bounce += trans * _PsAmbTop.rgb * vis * 0.35;
    #endif
    half4 lit = UniversalFragmentPBR(d, albedo, 0, 0, smooth, ao * vis, bounce, 1); lit.rgb = PsSunk(lit.rgb, wpos, d.normalWS); return lit;
}

float4 _PsEye; // the player's eye (w = 1), for the grass: the same in the shadow pass
float3 PsWindOffset(float3 p, float w)
{
    float t = _Time.y, ph = dot(p.xz, _PsWind.xy) * 0.05;
    float gust = 0.55 + 0.45 * sin(t * 0.5 - ph * 1.7);
    float s = sin(t * 1.6 - ph * 6 + p.y * 0.05) * gust, f = sin(t * 6.3 + p.x * 1.7 + p.z * 2.3) * 0.18 * gust;
    return float3(_PsWind.x * s + f, f * 0.7 + abs(s) * -0.15, _PsWind.y * s - f) * (w * _PsWind.w);
}

float3 _LightDirection;
float4 PsShadowClip(float3 wpos, float3 n)
{
    float4 cs = TransformWorldToHClip(ApplyShadowBias(wpos, n, _LightDirection));
    #if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
    #else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return cs;
}
#endif
