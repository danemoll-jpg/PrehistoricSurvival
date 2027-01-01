using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Prehistoric
{
    // The shape of a Maiopatagium, yours and the others: flat with the skin spread out in the air; arms and legs drawn in and the skin folded on the bark.
    public sealed class GlideBody : MonoBehaviour
    {
        public Transform model; public bool own; public bool Seen => seen; public float fold = 1, speed, stride, wind, turn; float f = 1; bool seen = true; readonly Dictionary<string, Transform> B = new Dictionary<string, Transform>(); readonly Dictionary<Transform, (Quaternion r, Vector3 s)> rest = new Dictionary<Transform, (Quaternion, Vector3)>(); Renderer[] rs; float seed;
        void Awake() { foreach (var x in model.GetComponentsInChildren<Transform>()) { B[x.name] = x; rest[x] = (x.localRotation, x.localScale); } rs = GetComponentsInChildren<Renderer>(); seed = Random.value * 9; if (own) { if (GameArgs.Value("-part") == "photo") own = false; else Bare(model.GetComponentInChildren<SkinnedMeshRenderer>()); Show(false); } }
        /// <summary>You look out of this head: it goes away with its whiskers, so that only your arms and your skin are in view.</summary>
        static void Bare(SkinnedMeshRenderer s)
        {
            var m = Instantiate(s.sharedMesh); var bp = m.bindposes; Vector3 At(string n) { for (int i = 0; i < s.bones.Length; i++) if (s.bones[i].name == n) return bp[i].inverse.MultiplyPoint3x4(Vector3.zero); return Vector3.zero; } Vector3 k = At("neck"), f = (k - At("chest")).normalized, r = At("armU.R") - At("armU.L"); float half = r.magnitude * .5f; r /= half * 2; var v = m.vertices; Vector3 a = At("armU.R"), h = At("hand.R"); float Side(Vector3 p) => Vector3.Dot(p - k, r); float Front(Vector3 p) => Vector3.Dot(p - k, f); float edge = half * 2.9f, a0 = Mathf.Abs(Side(a)), a1 = Mathf.Abs(Side(h)), f0 = Front(a), f1 = Front(h); var w = m.boneWeights; var b = s.bones; var outs = new bool[v.Length]; var fore = new bool[v.Length];
            for (int i = 0; i < v.Length; i++) { float x = Side(v[i]), l = Mathf.Abs(x), y = Front(v[i]), line = Mathf.Lerp(f0, f1, Mathf.InverseLerp(a0, a1, l)) + half * .32f; var n0 = b[w[i].boneIndex0].name; bool arm = n0.StartsWith("arm") || n0.StartsWith("hand") || n0.StartsWith("finger") || n0.StartsWith("thumb"); fore[i] = !arm && y > line - half * .45f || l < a1 * .9f && y > line; if (l < edge) { outs[i] = true; v[i] += r * (Mathf.Sign(x) * (edge - l)); } if ((!arm || l < a1 * .94f) && y > line) { outs[i] = true; v[i] += f * (line - y); } } /* what lies too far in is pushed to the edge, so that the edge is smooth */
            var t = m.triangles; var n = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (!fore[t[i]] && !fore[t[i + 1]] && !fore[t[i + 2]] && !(outs[t[i]] && outs[t[i + 1]] && outs[t[i + 2]])) { n.Add(t[i]); n.Add(t[i + 1]); n.Add(t[i + 2]); } m.vertices = v; m.triangles = n.ToArray(); s.sharedMesh = m;
        }
        /// <summary>Your own body is seen in the air only; on the bark it still throws its shadow.</summary>
        public void Show(bool b) { if (b == seen || rs == null) return; seen = b; foreach (var r in rs) r.shadowCastingMode = b ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; f = Mathf.MoveTowards(f, fold, dt * 4.5f); foreach (var r in rest) if (r.Key != model) { r.Key.localRotation = r.Value.r; r.Key.localScale = r.Value.s; } Vector3 up = transform.up, rt = transform.right, fw = transform.forward; float t = Time.time + seed, go = Mathf.Clamp01(speed / 8) * f, a = stride * 6.283f, w = (1 - f) * Mathf.Clamp01(wind / 60);
            foreach (var s in new[] { ".L", ".R" })
            {
                float k = B.TryGetValue("armU" + s, out var x) && Vector3.Dot(x.position - transform.position, rt) < 0 ? -1 : 1, step = Mathf.Sin(a + (k > 0 ? 0 : Mathf.PI)) * 20 * go, flut = Mathf.Sin(t * 31 + k) * 1.6f * w; Turn("armU" + s, up, -k * (38 * f) + k * -step - (own ? k * 20 * (1 - f) : 0)); /* your own arms reach a little further forward, where you can see them */ Turn("armU" + s, fw, flut - k * 9 * w); Turn("armL" + s, up, -k * 34 * f); Turn("hand" + s, up, k * 30 * f); Turn("legU" + s, up, k * 30 * f + k * -step); Turn("legL" + s, up, k * 28 * f); Turn("legU" + s, fw, flut - k * 5 * w); Turn("foot" + s, up, -k * 12 * f);
                if (B.TryGetValue("web" + s, out var web)) { web.localScale = rest[web].s * Mathf.Lerp(1, .32f, f); Turn("web" + s, fw, k * (5 * w + Mathf.Sin(t * 24 + k * 2) * 2.4f * w)); }
            }
            Turn("tail1", up, Mathf.Sin(t * 1.3f) * 7 - turn * .4f); Turn("tail2", up, Mathf.Sin(t * 1.3f - .8f) * 9 - turn * .4f); Turn("tail3", up, Mathf.Sin(t * 1.3f - 1.6f) * 11); Turn("head", up, turn + Mathf.Sin(t * .7f) * 12 * f * (own ? 0 : 1)); Turn("head", rt, -12 * (1 - f) + Mathf.Sin(t * 1.1f) * 5 * f); if (own && B.TryGetValue("head", out var h)) h.localScale = Vector3.one * .01f; if (own && B.TryGetValue("neck", out var nk)) nk.localScale = Vector3.one * .01f;
        }
        void Turn(string n, Vector3 axis, float deg) { if (deg != 0 && B.TryGetValue(n, out var x)) x.Rotate(axis, deg, Space.World); }
    }
}
