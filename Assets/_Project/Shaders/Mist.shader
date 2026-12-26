// Mist with real shafts of light: marches through the sun's shadow map at half size, then lays it over the picture.
Shader "Hidden/PS/Mist"
{
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline"} ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #include "PSCommon.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        half4 _MistSun, _MistSky; float4 _MistP, _MistQ; // P: density, height falloff, ground y, sun glow g; Q: march length, far density, frame, noise
        float3 World(float2 uv, out float raw)
        {
            raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = raw * 2 - 1;
            #endif
            return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
        }
        ENDHLSL
        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            float H(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(H(i), H(i + float3(1,0,0)), f.x), lerp(H(i + float3(0,1,0)), H(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(H(i + float3(0,0,1)), H(i + float3(1,0,1)), f.x), lerp(H(i + float3(0,1,1)), H(i + float3(1,1,1)), f.x), f.y), f.z); }
            half4 frag(Varyings i):SV_Target
            {
                float raw; float3 w = World(i.texcoord, raw), o = _WorldSpaceCameraPos, d = w - o; float len = length(d); d /= len;
                len = min(len, 1400);
                // the river: how much of this ray runs through water, and is that the near or the far part
                float wet = 0; bool under = false;
                if (_PsWater.w > 0.5) { under = o.y < _PsWater.x; float tw = abs(d.y) > 1e-5 ? (_PsWater.x - o.y) / d.y : -1; if (tw < 0) tw = 1e9; if (under) wet = min(len, tw); else if (tw < len) { wet = len - tw; len = tw; } }
                float end = min(len, _MistQ.x);
                float2 px = i.positionCS.xy + 5.588238 * fmod(_MistQ.z, 32); float j = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
                Light sun = GetMainLight(); float c = dot(d, sun.direction), g = _MistP.w;
                float ph = (1 - g * g) / pow(max(1 + g * g - 2 * g * c, 1e-3), 1.5) * 0.3 + 0.16;
                const int N = 28; float3 sum = 0; float T = 1, prev = 0; float3 sd = sun.direction; sd.y = max(sd.y, 0.3); float sunny = saturate(sun.direction.y * 3);
                if (under)
                {
                    float we = min(wet, 5.0 / _PsMurk.w);
                    for (int s = 0; s < N; s++)
                    {
                        float f = (s + j) / N, t = we * f * f, nxt = we * ((s + 1.0) / N) * ((s + 1.0) / N), dt = nxt - prev; prev = nxt; float3 p = o + d * t; float dep = _PsWater.x - p.y;
                        float dens = _PsMurk.w * (0.65 + 0.7 * Noise(p * 0.09 + float3(0, _Time.y * 0.05, _Time.y * 0.15))); float2 q = p.xz + sd.xz / sd.y * dep; q *= lerp(1, 0.16, _PsSea.x); // where this light came in through the surface
                        float ray = PsNoise2(q * 0.55 + _Time.y * 0.35) * PsNoise2(q * 0.21 - _Time.y * 0.22); ray = saturate(ray * 3.2 - 0.55); half sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                        float a = 1 - exp(-dens * dt), lit = exp(-dep * _PsWater.y * 1.2); sum += T * a * lit * (_MistSun.rgb * _PsMurk.rgb * (ph * sh * ray * 2.4 + 0.10) + _PsMurk.rgb * _PsAmbTop.rgb * 0.42); T *= 1 - a;
                    }
                    float air = len - wet; if (air > 0) { float a = 1 - exp(-_MistP.x * 0.7 * air); sum += T * a * (_MistSun.rgb * ph * 0.3 + _MistSky.rgb); T *= 1 - a; }
                    return half4(sum, T);
                }
                for (int s = 0; s < N; s++)
                {
                    float f = (s + j) / N, t = end * f * f; float nxt = end * ((s + 1.0) / N) * ((s + 1.0) / N), dt = nxt - prev; prev = nxt;
                    float3 p = o + d * t;
                    float dens = _MistP.x * exp(-max(0, p.y - _MistP.z) * _MistP.y);
                    dens *= 0.45 + 1.1 * Noise(p * 0.035 + float3(_Time.y * 0.12, 0, _Time.y * 0.07));
                    half sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    float a = 1 - exp(-dens * dt);
                    sum += T * a * (_MistSun.rgb * ph * sh + _MistSky.rgb); T *= 1 - a;
                }
                if (len > end)
                {   // past the shadow map: plain haze
                    float a = 1 - exp(-_MistQ.y * (len - end)); sum += T * a * (_MistSun.rgb * ph * 0.42 + _MistSky.rgb * 1.15); T *= 1 - a;
                }
                if (wet > 0) { float a = 1 - exp(-_PsMurk.w * wet), dep = wet * abs(d.y); sum += T * a * exp(-dep * _PsWater.y * 0.6) * _PsMurk.rgb * (_MistSun.rgb * 0.16 * sunny + _PsAmbTop.rgb * 0.38); T *= 1 - a; }
                return half4(sum, T);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Lay" Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i):SV_Target
            {
                float d0 = LinearEyeDepth(SampleSceneDepth(i.texcoord), _ZBufferParams); float2 px = _BlitTexture_TexelSize.xy; half4 s = 0; float ws = 0;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                { float2 u = i.texcoord + float2(x, y) * px; float d = LinearEyeDepth(SampleSceneDepth(u), _ZBufferParams); float w = exp(-abs(d - d0) / (0.06 * d0 + 0.05)) * (x == 0 && y == 0 ? 2 : 1) + 1e-4;
                  s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, u, 0) * w; ws += w; }
                return s / ws;
            }
            ENDHLSL
        }
    }
}
