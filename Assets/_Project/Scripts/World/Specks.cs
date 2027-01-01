using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // What you eat: tiny living specks that drift with the water, in swarms or out of the mud.
    public sealed class Specks : MonoBehaviour
    {
        public static Specks I { get; private set; } public Mesh mesh; public Material mat; public int Count => L.Count; public int Eaten; struct S { public Vector3 p, v; public float life, ph, size; } readonly List<S> L = new List<S>(); readonly Matrix4x4[] M = new Matrix4x4[500]; void Awake() => I = this; void OnEnable() => I = this;
        public void Clear() => L.Clear(); public void Add(Vector3 p, Vector3 v, float life) { if (L.Count < 500) L.Add(new S { p = p, v = v, life = life, ph = Random.Range(0, 6.28f), size = Random.Range(.55f, 1.1f) }); } public void Swarm(Vector3 c, float r, int n) { for (int i = 0; i < n; i++) Add(c + Vector3.Scale(Random.insideUnitSphere, new Vector3(r, r * .55f, r)), Vector3.zero, 1e6f); }
        /// <summary>The middle of the nearest swarm, for the mark on the screen.</summary>
        public Vector3? Near(Vector3 p, float skip = 0) { Vector3 b = Vector3.zero; float m = 1e9f; foreach (var s in L) { float d = (s.p - p).sqrMagnitude; if (d < m && d >= skip * skip) { m = d; b = s.p; } } if (m > 1e8f) return null; Vector3 c = Vector3.zero; int n = 0; foreach (var s in L) if ((s.p - b).sqrMagnitude < 100) { c += s.p; n++; } return c / n; }
        void Update()
        {
            float dt = Time.deltaTime; var P = Fry.I; if (!P) return; Vector3 m = P.Pos + P.Look * .9f; float t = Time.time; int n = 0; for (int i = L.Count - 1; i >= 0; i--) { var s = L[i]; s.life -= dt; if (s.life < 0) { L.RemoveAt(i); continue; } s.v *= 1 - dt * .5f; s.p += (s.v + new Vector3(Mathf.Sin(t * .7f + s.ph), Mathf.Sin(t * .9f + s.ph * 2) * .6f, Mathf.Cos(t * .6f + s.ph)) * .5f) * dt; float b = River.I.Bed(s.p.x, s.p.z) + .5f; if (s.p.y < b) s.p.y = b; Vector3 d = m - s.p; float q = d.magnitude; if (q < 3.4f && !P.Locked) s.p += d / Mathf.Max(q, .1f) * (dt * 17); if (q < .9f && !P.Locked) { Eaten++; L.RemoveAt(i); continue; } L[i] = s; }
            foreach (var s in L) { if (n >= 500) break; float k = s.size * Mathf.Clamp01(s.life); M[n++] = Matrix4x4.TRS(s.p, Quaternion.Euler(s.ph * 50 + Mathf.Sin(t * 5 + s.ph) * 20, s.ph * 99 + t * 20, 0), Vector3.one * k); } if (n > 0) { var rp = new RenderParams(mat) { worldBounds = new Bounds(m, Vector3.one * 900), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }; Graphics.RenderMeshInstanced(rp, mesh, 0, M, n); }
        }
    }
}
