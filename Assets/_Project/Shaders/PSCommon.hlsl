#ifndef PS_COMMON
#define PS_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// set every frame by Daylight.cs
half4 _PsAmbTop, _PsAmbMid, _PsAmbLow, _PsBounce; // sky light from above, the side, below; warm light bounced around inside hollows
float4 _PsWind;   // xz direction, w strength
half4 _PsSeason, _PsSeason2; // autumn, frost, share of leaves gone, burnt; spring, the year after
half4 _PsWet;     // x = how wet everything is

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
    return UniversalFragmentPBR(d, albedo, 0, 0, smooth, ao * vis, bounce, 1);
}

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
