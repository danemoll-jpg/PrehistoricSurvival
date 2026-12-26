using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The tall grass: tufts placed once from the baked map of grass heights, drawn in bulk, close by with all their blades and further off with a few broad ones.
    public sealed class GrassField : MonoBehaviour
    {
        public Mesh[] near, far; /* same kinds in the same order: dry, dry, green, sedge */ public Material mat; public float step = 5.2f; const float Tile = 64; const int Max = 1023;
        sealed class Cell { public Bounds b; public Matrix4x4[][] m; } Cell[] cells; Matrix4x4[][] buf; int[] n; readonly Plane[] pl = new Plane[6]; static readonly int EyeId = Shader.PropertyToID("_PsEye"); public int Drawn { get; private set; }
        void Start()
        {
            var L = ValleyLand.I; var R = new System.Random(77); float F() => (float)R.NextDouble(); var map = new Dictionary<Vector2Int, List<Matrix4x4>[]>(); float x1 = L.x0 + (L.nx - 1) * L.cell, z1 = L.z0 + (L.nz - 1) * L.cell; int kinds = near.Length;
            for (float z = L.z0; z < z1; z += step) for (float x = L.x0; x < x1; x += step)
            {
                var p = new Vector3(x + F() * step, 0, z + F() * step); float h = L.Grass(p); if (h < 1.6f || F() > h * .22f) continue; p.y = ValleyLand.Y(p.x, p.z); float wet = -p.y; int k = p.y < -.3f ? 3 : p.y < 3.2f && F() < .8f || F() < .10f ? 2 : F() < .5f ? 0 : 1; if (p.y < -3.4f) continue; if (k == 3) h = Mathf.Max(h, 9 + F() * 5) + wet;
                var key = new Vector2Int(Mathf.FloorToInt(p.x / Tile), Mathf.FloorToInt(p.z / Tile)); if (!map.TryGetValue(key, out var l)) { map[key] = l = new List<Matrix4x4>[kinds]; for (int i = 0; i < kinds; i++) l[i] = new List<Matrix4x4>(); }
                float s = h / 10 * (.8f + .4f * F()); l[k].Add(Matrix4x4.TRS(p - Vector3.up * .3f, Quaternion.Euler(0, F() * 360, 0), new Vector3(Mathf.Max(.62f, s * .9f), s, Mathf.Max(.62f, s * .9f))));
            }
            var o = new List<Cell>(); foreach (var kv in map) { float lo = 1e9f, hi = -1e9f; var c = new Cell { m = new Matrix4x4[kinds][] }; for (int i = 0; i < kinds; i++) { c.m[i] = kv.Value[i].ToArray(); foreach (var m in c.m[i]) { lo = Mathf.Min(lo, m.m13); hi = Mathf.Max(hi, m.m13); } } c.b = new Bounds(); c.b.SetMinMax(new Vector3(kv.Key.x * Tile - 8, lo - 1, kv.Key.y * Tile - 8), new Vector3((kv.Key.x + 1) * Tile + 8, hi + 16, (kv.Key.y + 1) * Tile + 8)); o.Add(c); } cells = o.ToArray(); buf = new Matrix4x4[kinds * 2][]; for (int i = 0; i < buf.Length; i++) buf[i] = new Matrix4x4[Max]; n = new int[buf.Length];
        }
        void Flush(int i) { if (n[i] == 0) return; int k = near.Length; var rp = new RenderParams(mat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 5000) }; Graphics.RenderMeshInstanced(rp, i < k ? near[i] : far[i - k], 0, buf[i], n[i]); Drawn += n[i]; n[i] = 0; }
        void LateUpdate()
        {
            var c = Camera.main; if (!c || cells == null) return; Drawn = 0; Vector3 e = c.transform.position; Shader.SetGlobalVector(EyeId, new Vector4(e.x, e.y, e.z, 1)); GeometryUtility.CalculateFrustumPlanes(c, pl); int k = near.Length; float close = Quality.Low ? 110 : 190, end = Quality.Low ? 480 : 820;
            foreach (var q in cells) { float d = Mathf.Sqrt(q.b.SqrDistance(e)); if (d > end || !GeometryUtility.TestPlanesAABB(pl, q.b)) continue; int add = d < close ? 0 : k; for (int i = 0; i < k; i++) { var m = q.m[i]; int b = i + add, skip = d > 430 ? 2 : 1; for (int j = 0; j < m.Length; j += skip) { buf[b][n[b]++] = m[j]; if (n[b] == Max) Flush(b); } } } for (int i = 0; i < buf.Length; i++) Flush(i);
        }
        void OnDisable() => Shader.SetGlobalVector(EyeId, Vector4.zero);
    }
}
