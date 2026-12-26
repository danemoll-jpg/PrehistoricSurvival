using UnityEngine;

namespace Prehistoric
{
    // The valley of the Australopithecus and Dinofelis chapters (Hadar, 3.2 million years ago): a river with fig trees, a marsh, open country with grass as tall as you, and the cat's rocks.
    // Where trees and rocks stand, how high the grass is, and where things to eat are. The ground itself is in River.cs.
    public sealed class ValleyLand : MonoBehaviour
    {
        public static ValleyLand I { get; private set; }
        /// <summary>A tree to climb: where you stand at the trunk, where you sit, which way you look from there, and the figs within reach.</summary>
        [System.Serializable] public struct Perch { public Vector3 foot, seat, look; public Vector3 trunk; public Vector3[] figs; public bool home; }
        public enum Kind { FallenFig, Root, Sedge, Eggs, Termites } [System.Serializable] public struct Spot { public Kind kind; public Vector3 at; }
        public Vector3[] hard; /* x, z, radius */ public Perch[] perches; public Spot[] spots; public Vector3[] stones; public float[] grass; public int nx, nz; public float x0, z0, cell; public Vector3 home, field, marsh, mound, rocks, den, denLook, far; public Vector2 lo, hi; /* only where there are cliffs and a cave: how far it is to the nearest wall, below 0 inside the rock */ public float[] open; public int ox, oz; public float oc; public Vector2 o0;
        void Awake() => I = this; void OnEnable() => I = this;
        /// <summary>How high the grass stands here, in units; 0: none.</summary>
        public float Grass(Vector3 p) { float u = (p.x - x0) / cell, v = (p.z - z0) / cell; int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); if (i < 0 || j < 0 || i >= nx - 1 || j >= nz - 1) return 0; u -= i; v -= j; int k = i + j * nx; return Mathf.Lerp(Mathf.Lerp(grass[k], grass[k + 1], u), Mathf.Lerp(grass[k + nx], grass[k + nx + 1], u), v); }
        /// <summary>0..1: how much of something this high is hidden by the grass between here and there.</summary>
        public float Hidden(Vector3 feet, float tall, Vector3 from) { Vector3 d = from - feet; d.y = 0; float m = d.magnitude; d /= Mathf.Max(m, .1f); float g = 0; for (int i = 0; i < 3; i++) g += Mathf.Min(Grass(feet + d * Mathf.Min(m * .8f, i * 6)), 14); return Mathf.Clamp01(g / 3 / Mathf.Max(tall, .1f)); }
        public static float Y(float x, float z) => River.I.Bed(x, z); public static Vector3 On(Vector3 p) { p.y = Y(p.x, p.z); return p; }
        public float Open(float x, float z) { float u = Mathf.Clamp((x - o0.x) / oc, 0, ox - 1.001f), v = Mathf.Clamp((z - o0.y) / oc, 0, oz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = i + j * ox; return Mathf.Lerp(Mathf.Lerp(open[k], open[k + 1], u), Mathf.Lerp(open[k + ox], open[k + ox + 1], u), v); } bool Walls => open != null && open.Length > 0; Vector3 OutOf(Vector3 p) { float e = oc * .7f; Vector3 g = new Vector3(Open(p.x + e, p.z) - Open(p.x - e, p.z), 0, Open(p.x, p.z + e) - Open(p.x, p.z - e)); return g.sqrMagnitude > 1e-6f ? g.normalized : Vector3.right; }
        public Vector3 On2(Vector3 p) => On(Keep(p, 4)); public bool Free(Vector3 p, float r) { if (Walls && Open(p.x, p.z) < r) return false; foreach (var o in hard) { float x = p.x - o.x, z = p.z - o.y, m = o.z + r; if (x * x + z * z < m * m) return false; } return p.x > lo.x + r && p.x < hi.x - r && p.z > lo.y + r && p.z < hi.y - r && River.I.Depth(p) < 2.5f; }
        /// <summary>Turns a direction so that it leads round trunks, rocks and deep water.</summary>
        public Vector3 Round(Vector3 me, Vector3 g, float wide)
        {
            Vector3 push = Vector3.zero; foreach (var o in hard) { float x = me.x - o.x, z = me.z - o.y, r = o.z + wide, m = r + 14; if (x * x + z * z > m * m) continue; Vector3 q = new Vector3(x, 0, z); float d = Mathf.Max(q.magnitude, .01f), f = Mathf.Clamp01((m - d) / 14); if (Vector3.Dot(-q / d, g) < -.2f && d > r) continue; Vector3 s = Vector3.Cross(Vector3.up, q / d); if (Vector3.Dot(s, g) < 0) s = -s; push += s * (f * 1.5f) + q / d * (f * (d < r ? 1.6f : .25f)); }
            if (Walls) { float w = Open(me.x + g.x * 9, me.z + g.z * 9) - wide; if (w < 9) { Vector3 o = OutOf(me + g * 9), s = Vector3.Cross(Vector3.up, o); if (Vector3.Dot(s, g) < 0) s = -s; if (Vector3.Dot(o, g) < .3f) push += (s * 1.5f + o * (w < 0 ? 1.4f : .3f)) * Mathf.Clamp01((9 - w) / 9); } }
            var R = River.I; Vector3 a = me + g * 14; if (R.Depth(a) > 2.2f) { Vector3 out2 = -R.Deeper(a, 10); Vector3 s = Vector3.Cross(Vector3.up, out2); if (Vector3.Dot(s, g) < 0) s = -s; push += out2 * 1.1f + s * .9f; }
            g += push; g.y = 0; return g.sqrMagnitude > 1e-4f ? g.normalized : Vector3.forward;
        }
        /// <summary>Keeps a body out of trunks, rocks, deep water and the end of the world.</summary>
        public Vector3 Keep(Vector3 p, float wide, float wade = 4)
        {
            foreach (var o in hard) { float x = p.x - o.x, z = p.z - o.y, r = o.z + wide, m = x * x + z * z; if (m < r * r) { m = Mathf.Max(Mathf.Sqrt(m), .01f); p.x = o.x + x / m * r; p.z = o.y + z / m * r; } }
            if (Walls) for (int i = 0; i < 4; i++) { float d = Open(p.x, p.z) - wide; if (d >= 0) break; p += OutOf(p) * Mathf.Min(-d + .02f, 6); }
            var R = River.I; for (int i = 0; i < 3 && R.Depth(p) > wade; i++) p -= R.Deeper(p, 5) * (R.Depth(p) - wade) * .8f; p.x = Mathf.Clamp(p.x, lo.x, hi.x); p.z = Mathf.Clamp(p.z, lo.y, hi.y); return p;
        }
        /// <summary>A place in high grass at about this distance, out of somebody's sight if possible.</summary>
        public Vector3 Cover(Vector3 of, float near, float far2, Vector3 notToward, float need = 6)
        { Vector3 best = of + Vector3.right * far2; float bs = -1e9f; for (int i = 0; i < 60; i++) { float a = Random.value * 6.283f, r = Random.Range(near, far2); Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), p = of + d * r; if (!Free(p, 8)) continue; float s = Mathf.Min(Grass(p), need + 2) * 2 - Vector3.Dot(d, notToward) * 6 + Random.value * 4; if (s > bs) { bs = s; best = p; } } return On(best); }
    }
}
