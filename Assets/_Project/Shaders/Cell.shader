// A living cell: a thin glassy skin, grains drifting inside, and up to 12 round things in it (_In: place and size, _InC: colour), found by ray in the cell's own space.
// The skin wobbles, stretches an arm towards something (_Reach) and pinches in two (_Split, along x). _Inside 1: your own cell, seen from within.
Shader "PS/Cell"
{
    Properties { _Body("Body",Color)=(.6,.8,.7,.2) _Rim("Skin",Color)=(.9,1,.9,.8) _Wob("Wobble: size, waves, speed, seed",Vector)=(.05,2,1,0) _Reach("Arm: direction and length, where it starts (cosine)",Vector)=(0,0,0,.84) _Split("Pinch",Range(0,1))=0 _Fade("Fade",Range(0,1))=1 _Grain("Grains",Float)=1 _Inside("Seen from inside",Float)=0 [Enum(UnityEngine.Rendering.CullMode)]_Cull("Cull",Float)=2 [Enum(UnityEngine.Rendering.CompareFunction)]_Test("Test",Float)=4 }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"} ZWrite Off Cull [_Cull] ZTest [_Test] Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "PSCommon.hlsl"
            half4 _Body, _Rim; float4 _Wob, _Reach; float _Split, _Fade, _Grain, _Inside, _Cull, _Test; float4 _In[12]; half4 _InC[12]; float _InN;
            struct A { float4 v:POSITION; };
            struct V { float4 cs:SV_POSITION; float3 op:TEXCOORD0; float3 wp:TEXCOORD1; half3 n:TEXCOORD2; };
            float H(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float N(float3 x) { float3 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(H(p), H(p + float3(1,0,0)), f.x), lerp(H(p + float3(0,1,0)), H(p + float3(1,1,0)), f.x), f.y), lerp(lerp(H(p + float3(0,0,1)), H(p + float3(1,0,1)), f.x), lerp(H(p + float3(0,1,1)), H(p + float3(1,1,1)), f.x), f.y), f.z); }
            float3 Shape(float3 d)
            {
                float t = _Time.y * _Wob.z + _Wob.w; float w = sin(d.x * _Wob.y + t) * sin(d.y * _Wob.y * 1.3 - t * 0.8 + 1) + 0.6 * sin(d.z * _Wob.y * 1.9 + t * 1.3 + d.x * 2); float3 p = d * (1 + _Wob.x * w);
                float l = length(_Reach.xyz); if (l > 0.001) { float3 r = _Reach.xyz / l; float k = saturate(dot(d, r)); p += r * l * (0.88 * smoothstep(_Reach.w, _Reach.w + (1 - _Reach.w) * 0.55, k) + 0.12 * smoothstep(_Reach.w, 1, k)); }
                if (_Split > 0) { float s = _Split; p.x = p.x * (1 + 0.35 * s) + sign(p.x) * s * 0.35 * smoothstep(0, 0.5, abs(p.x)); p.yz *= 1 - s * 0.93 * exp(-p.x * p.x * 7); }
                return p;
            }
            V vert(A i)
            {
                V o; float3 d = normalize(i.v.xyz), a = normalize(cross(d, abs(d.y) < 0.9 ? float3(0,1,0) : float3(1,0,0))), b = cross(d, a); const float e = 0.03; float3 p = Shape(d), pa = Shape(normalize(d + a * e)), pb = Shape(normalize(d + b * e)); float3 n = normalize(cross(pa - p, pb - p)); if (dot(n, d) < 0) n = -n;
                o.op = p; o.wp = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(n); return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 vw = i.wp - _WorldSpaceCameraPos; float dist = length(vw); vw /= dist; float3 ro = TransformWorldToObject(_WorldSpaceCameraPos), rd = normalize(i.op - ro), L = _MainLightPosition.xyz; half3 n = normalize(i.n); half3 sun = _MainLightColor.rgb, amb = _PsAmbTop.rgb;
                float ndv = saturate(abs(dot(n, vw))), rim = pow(1 - ndv, 2.2), start = 0, edge = 0; half shade = saturate(dot(n, L) * 0.5 + 0.5);
                if (_Inside > 0.5) { float3 f = TransformWorldToObjectDir(-UNITY_MATRIX_V[2].xyz); edge = smoothstep(0.13, 0.62, 1 - saturate(dot(rd, f))); rim = edge; } else start = max(0, length(i.op - ro));
                half3 back = pow(saturate(dot(vw, L)), 5) * sun * 0.16; half3 light = amb * 0.34 + sun * (0.10 + 0.13 * shade) + back;
                // the round things inside
                half4 acc = 0; float near = 1e9; float3 bp = 0, bn = 0; int bi = -1; for (int k = 0; k < (int)_InN; k++) { float3 c = _In[k].xyz; float r = _In[k].w; if (r <= 0) continue; float3 oc = ro - c; float b = dot(oc, rd), q = b * b - dot(oc, oc) + r * r; if (q <= 0) continue; float t = -b - sqrt(q); if (t < start * 0.98 || t > near) { if (t > near || -b + sqrt(q) < start) continue; } near = t; bi = k; bp = ro + rd * t; bn = (bp - c) / r; }
                if (bi >= 0) { float nd = saturate(dot(bn, -rd)); half3 wn = normalize(TransformObjectToWorldNormal(bn)); half s = saturate(dot(wn, L) * 0.5 + 0.5); half3 c = _InC[bi].rgb; float speck = N(bp * 26 + bi * 7); c *= 0.72 + 0.5 * speck; acc.rgb = c * (amb * 0.30 + sun * 0.30 * s) + pow(1 - nd, 3) * c * sun * 0.18; acc.rgb += c * _InC[bi].a * step(1.001, _InC[bi].a); acc.a = saturate(_InC[bi].a) * smoothstep(0, 0.35, nd); acc.rgb *= acc.a; }
                // grains, sampled at a few depths
                float g = 0; float thick = _Inside > 0.5 ? 0.9 : 2 * ndv; if (_Grain > 0) for (int s = 0; s < 4; s++) { float3 q3 = (i.op - rd * (_Inside > 0.5 ? s * 0.13 : 0) + rd * (_Inside > 0.5 ? 0 : (s + 0.5) * 0.25 * thick)); q3 = q3 * 7.5 + float3(0, _Time.y * 0.12, s * 5 + _Wob.w); float3 id = floor(q3); float h1 = H(id), h2 = H(id + 17.3), h3 = H(id + 41.7); float3 c3 = 0.5 + (float3(h1, h2, h3) - 0.5) * 0.5; float rr = 0.07 + 0.16 * h2 * h2; g += step(0.35, h3) * smoothstep(rr, rr * 0.55, distance(frac(q3), c3)); }
                g = saturate(g * 0.5) * _Grain * (_Inside > 0.5 ? edge : 1);
                half ba = _Body.a * (_Inside > 0.5 ? edge : 0.45 + 0.75 * ndv); half3 body = _Body.rgb * light; half4 o; o.rgb = acc.rgb * (1 - ba) + body * ba; o.a = acc.a * (1 - ba) + ba;
                half ga = g * 0.42; o.rgb = o.rgb * (1 - ga) + _Rim.rgb * light * 1.25 * ga; o.a = o.a * (1 - ga) + ga;
                half ra = saturate(rim * _Rim.a); half line2 = _Inside > 0.5 ? 0 : smoothstep(0.30, 0.17, ndv) * smoothstep(0.02, 0.12, ndv); ra = saturate(ra + line2 * 0.35 * _Rim.a); o.rgb = o.rgb * (1 - ra) + _Rim.rgb * light * 1.5 * ra; o.a = o.a * (1 - ra) + ra;
                float3 h = normalize(L - vw); float sp = pow(saturate(dot(n, h)), 130) + 0.12 * pow(saturate(dot(n, h)), 14); if (_Inside < 0.5) o.rgb += sun * sp * 0.40;
                float fog = _Inside > 0.5 ? 1 : exp(-max(0, dist - 2) * _PsMurk.w * 1.15); return o * (fog * _Fade);
            }
            ENDHLSL
        }
    }
}
