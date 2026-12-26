using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Prehistoric.EditorTools
{
    // Trees, limbs and logs as one smooth solid each (a distance field), turned into meshes with surface nets. Bark furrows, roots, forks and the
    // hollow are real shape, not only texture. 1 unit = 10 cm everywhere in this game.
    public static class Nz
    {
        static readonly int[] P = Make();
        static int[] Make() { var r = new System.Random(66); var a = new int[512]; for (int i = 0; i < 256; i++) a[i] = i; for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } for (int i = 0; i < 256; i++) a[256 + i] = a[i]; return a; }
        static float G(int h, float x, float y, float z) { h &= 15; float u = h < 8 ? x : y, v = h < 4 ? y : h == 12 || h == 14 ? x : z; return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v); }
        public static float N(float x, float y, float z)
        {
            int X = (int)Math.Floor(x), Y = (int)Math.Floor(y), Z = (int)Math.Floor(z); x -= X; y -= Y; z -= Z; X &= 255; Y &= 255; Z &= 255;
            float u = x * x * x * (x * (x * 6 - 15) + 10), v = y * y * y * (y * (y * 6 - 15) + 10), w = z * z * z * (z * (z * 6 - 15) + 10);
            int A = P[X] + Y, AA = P[A] + Z, AB = P[A + 1] + Z, B = P[X + 1] + Y, BA = P[B] + Z, BB = P[B + 1] + Z;
            float L(float t, float a, float b) => a + t * (b - a);
            return L(w, L(v, L(u, G(P[AA], x, y, z), G(P[BA], x - 1, y, z)), L(u, G(P[AB], x, y - 1, z), G(P[BB], x - 1, y - 1, z))),
                        L(v, L(u, G(P[AA + 1], x, y, z - 1), G(P[BA + 1], x - 1, y, z - 1)), L(u, G(P[AB + 1], x, y - 1, z - 1), G(P[BB + 1], x - 1, y - 1, z - 1))));
        }
        public static float N(Vector3 p, float f) => N(p.x * f, p.y * f, p.z * f);
        public static float Fbm(Vector3 p, float f) => N(p, f) + .5f * N(p, f * 2.1f) + .25f * N(p, f * 4.3f);
    }

    public sealed class Branch
    {
        public Vector3[] p, X, Y, Z; public float[] r, s; public float furrow = .28f, freq = .55f, moss = .6f, lump = .5f; public Vector3 mn, mx;
        public Branch(Vector3[] pts, float[] rad, int sub = 8)
        {
            int n = (pts.Length - 1) * sub + 1; p = new Vector3[n]; r = new float[n]; s = new float[n]; X = new Vector3[n]; Y = new Vector3[n]; Z = new Vector3[n];
            Vector3 At(int i) => i < 0 ? 2 * pts[0] - pts[1] : i >= pts.Length ? 2 * pts[^1] - pts[^2] : pts[i];
            for (int i = 0; i < n; i++)
            {
                int k = Mathf.Min(i / sub, pts.Length - 2); float t = i / (float)sub - k; Vector3 a = At(k - 1), b = At(k), c = At(k + 1), d = At(k + 2);
                p[i] = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); r[i] = Mathf.Lerp(rad[k], rad[k + 1], t * t * (3 - 2 * t));
                if (i > 0) s[i] = s[i - 1] + (p[i] - p[i - 1]).magnitude;
            }
            Vector3 x = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 z = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; if (i == 0) x = Mathf.Abs(z.y) > .9f ? Vector3.right : Vector3.Cross(Vector3.up, z).normalized;
                x = (x - z * Vector3.Dot(x, z)).normalized; X[i] = x; Z[i] = z; Y[i] = Vector3.Cross(z, x);
            }
            mn = mx = p[0]; for (int i = 0; i < n; i++) { mn = Vector3.Min(mn, p[i] - Vector3.one * r[i]); mx = Vector3.Max(mx, p[i] + Vector3.one * r[i]); }
        }
        public float Dist(Vector3 q, out int seg, out float t)
        {
            float best = 1e9f; seg = 0; t = 0;
            for (int i = 0; i < p.Length - 1; i++)
            { Vector3 ab = p[i + 1] - p[i], aq = q - p[i]; float u = Mathf.Clamp01(Vector3.Dot(aq, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)); float d = (aq - ab * u).magnitude - (r[i] + (r[i + 1] - r[i]) * u); if (d < best) { best = d; seg = i; t = u; } }
            return best;
        }
        public void Local(Vector3 q, int i, float t, out Vector3 l, out Vector3 x, out Vector3 z)
        {
            x = Vector3.Lerp(X[i], X[i + 1], t).normalized; z = Vector3.Lerp(Z[i], Z[i + 1], t).normalized; Vector3 y = Vector3.Cross(z, x), d = q - Vector3.Lerp(p[i], p[i + 1], t);
            l = new Vector3(Vector3.Dot(d, x), Vector3.Dot(d, y), Mathf.Lerp(s[i], s[i + 1], t) + Vector3.Dot(d, z));
        }
        public float BoxDist(Vector3 q) { Vector3 d = Vector3.Max(Vector3.Max(mn - q, q - mx), Vector3.zero); return d.magnitude; }
        public Vector3 At(float f, out float rad) { float u = Mathf.Clamp01(f) * (p.Length - 1); int i = Mathf.Min((int)u, p.Length - 2); rad = Mathf.Lerp(r[i], r[i + 1], u - i); return Vector3.Lerp(p[i], p[i + 1], u - i); }
    }

    public sealed class Solid
    {
        public string name; public List<Branch> b = new List<Branch>(); public float blend = 1.6f;
        public Func<Vector3, float> hollow; // distance to the empty space inside (negative in it), or null
        public Func<Vector3, float> extra;  // more solid to blend in (the lip round the opening), or null
        public Func<Vector3, float> nest;   // 0..1 how much nest lining, or null

        public static float SMin(float a, float c, float k) { float h = Mathf.Max(k - Mathf.Abs(a - c), 0) / k; return Mathf.Min(a, c) - h * h * k * .25f; }
        public Branch Add(Vector3[] p, float[] r, float moss = .6f, float furrow = .28f) { var x = new Branch(p, r) { moss = moss, furrow = furrow }; b.Add(x); return x; }

        public float Rough(Vector3 q) { float d = 1e9f; foreach (var x in b) if (x.BoxDist(q) < d) d = Mathf.Min(d, x.Dist(q, out _, out _)); return d; }
        public float D(Vector3 q, List<Branch> near, out int id, out float inside)
        {
            float d = 1e9f, best = 1e9f; id = 0; int seg = 0; float t = 0;
            for (int i = 0; i < near.Count; i++) { float e = near[i].Dist(q, out int s, out float u); d = i == 0 ? e : SMin(d, e, blend); if (e < best) { best = e; id = i; seg = s; t = u; } }
            var br = near[id]; br.Local(q, seg, t, out var l, out _, out _);
            if (extra != null) d = SMin(d, extra(q), 1.8f);
            float size = Mathf.Clamp01(Mathf.Lerp(br.r[seg], br.r[seg + 1], t) / 4f), f = br.freq;
            if (d < 3f && d > -4f)
            {   // furrows: ridges running along the branch, broken here and there; then broad lumps
                float wob = Nz.N(l * .12f, 1) * 1.6f; float a = 1 - Mathf.Abs(Nz.N(l.x * f + wob, l.y * f + wob, l.z * f * .10f)) * 2.4f, c = 1 - Mathf.Abs(Nz.N(l.x * f * 2.3f, l.y * f * 2.3f + 9, l.z * f * .2f)) * 2.2f;
                d += br.furrow * (.35f + .65f * size) * (Mathf.Max(a, 0) * .8f + Mathf.Max(c, 0) * .35f - .4f); d -= br.lump * size * Nz.Fbm(q, .11f);
            }
            inside = 0;
            if (hollow != null) { float h = -hollow(q); if (h > d - .5f) inside = Mathf.Clamp01((h - d + .5f) / 1f); d = -SMin(-d, -h, .7f); }
            return d;
        }

        struct Vtx { public Vector3 p, n; public int id; public float inside; }

        /// <summary>Meshes the part of the solid inside the box, in pieces about <paramref name="piece"/> units wide.</summary>
        public List<Mesh> Build(Vector3 mn, Vector3 mx, float cell, float piece = 42)
        {
            const int B = 20; int nx = Mathf.CeilToInt((mx.x - mn.x) / (cell * B)), ny = Mathf.CeilToInt((mx.y - mn.y) / (cell * B)), nz = Mathf.CeilToInt((mx.z - mn.z) / (cell * B));
            var parts = new MeshBits[nx * ny * nz];
            Parallel.For(0, parts.Length, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { int x = i % nx, y = i / nx % ny, z = i / nx / ny; parts[i] = Block(mn + new Vector3(x, y, z) * (cell * B), cell, B); });
            var groups = new Dictionary<Vector3Int, MeshBits>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null || parts[i].tri.Count == 0) continue; int x = i % nx, y = i / nx % ny, z = i / nx / ny; float w = cell * B; var k = new Vector3Int((int)(x * w / piece), (int)(y * w / piece), (int)(z * w / piece));
                if (!groups.TryGetValue(k, out var g)) groups[k] = g = new MeshBits(); g.Append(parts[i]);
            }
            var o = new List<Mesh>(); foreach (var g in groups) o.Add(g.Value.ToMesh($"{name} {g.Key.x} {g.Key.y} {g.Key.z}")); return o;
        }

        MeshBits Block(Vector3 o, float c, int B)
        {
            int S = B + 3; float half = c * (B + 2) * .87f; Vector3 mid = o + Vector3.one * (c * B * .5f);
            float far = half + 3f; var near = new List<Branch>(); foreach (var x in b) if (x.BoxDist(mid) < far + blend && x.Dist(mid, out _, out _) < far + blend) near.Add(x);
            if (near.Count == 0) return null; float rough = 1e9f; foreach (var x in near) rough = Mathf.Min(rough, x.Dist(mid, out _, out _));
            if (rough < -far - blend && hollow == null) return null;
            var g = new float[S * S * S]; var ids = new int[S * S * S]; var ins = new float[S * S * S]; bool pos = false, neg = false;
            for (int z = 0; z < S; z++) for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            { int i = x + S * (y + S * z); g[i] = D(o + new Vector3(x - 1, y - 1, z - 1) * c, near, out ids[i], out ins[i]); if (g[i] < 0) neg = true; else pos = true; }
            if (!pos || !neg) return null;
            int C = B + 2; var vi = new int[C * C * C]; var vs = new List<Vtx>();
            for (int z = 0; z < C; z++) for (int y = 0; y < C; y++) for (int x = 0; x < C; x++)
            {
                int ci = x + C * (y + C * z); vi[ci] = -1; int m = 0; Vector3 sum = Vector3.zero; int cnt = 0;
                float V(int a) => g[x + (a & 1) + S * (y + (a >> 1 & 1) + S * (z + (a >> 2)))];
                for (int a = 0; a < 8; a++) if (V(a) < 0) m |= 1 << a; if (m == 0 || m == 255) continue;
                for (int a = 0; a < 8; a++) for (int e = 1; e < 8; e <<= 1) { if ((a & e) != 0) continue; int q = a | e; if ((m >> a & 1) == (m >> q & 1)) continue; float va = V(a), vb = V(q), t = va / (va - vb);
                    sum += Vector3.Lerp(new Vector3(a & 1, a >> 1 & 1, a >> 2), new Vector3(q & 1, q >> 1 & 1, q >> 2), t); cnt++; }
                Vector3 u = sum / cnt; float L(float a, float d, float t) => a + (d - a) * t;
                Vector3 n = new Vector3(L(L(V(1) - V(0), V(3) - V(2), u.y), L(V(5) - V(4), V(7) - V(6), u.y), u.z), L(L(V(2) - V(0), V(3) - V(1), u.x), L(V(6) - V(4), V(7) - V(5), u.x), u.z), L(L(V(4) - V(0), V(5) - V(1), u.x), L(V(6) - V(2), V(7) - V(3), u.x), u.y));
                int gi = x + S * (y + S * z); vi[ci] = vs.Count; vs.Add(new Vtx { p = o + (new Vector3(x - 1, y - 1, z - 1) + u) * c, n = n.normalized, id = ids[gi], inside = ins[gi] });
            }
            var bits = new MeshBits(); var map = new Dictionary<long, int>();
            int Out(int v, int id)
            {   // a vertex laid out in the frame of the branch its face belongs to, so textures never smear across a fork
                long k = ((long)v << 8) | (uint)id; if (map.TryGetValue(k, out int r)) return r; var q = vs[v]; near[id].Dist(q.p, out int sg, out float t); near[id].Local(q.p, sg, t, out var l, out var X, out var Z);
                float up = q.n.y, ns = nest == null ? 0 : nest(q.p) * Mathf.Clamp01(up * 3 - .6f);
                float ms = Mathf.Clamp01((up * .75f + .12f + Nz.Fbm(q.p, .16f) * .85f) * 1.4f * near[id].moss) * (1 - Mathf.Clamp01(q.inside * 1.6f)); if (Vector3.Dot(q.n, Vector3.back) > .3f) ms = Mathf.Clamp01(ms + near[id].moss * .2f * (Nz.Fbm(q.p, .1f) + .6f));
                float tone = Mathf.Clamp(.92f + Nz.Fbm(q.p, .045f) * .32f, .55f, 1.15f);
                r = bits.Add(q.p, q.n, X, Z, new Vector4(l.x, l.y, l.z + id * 13.7f, tone), new Color(ms, q.inside, ns, 1)); map[k] = r; return r;
            }
            for (int z = 1; z <= B; z++) for (int y = 1; y <= B; y++) for (int x = 1; x <= B; x++)
            {
                float a = g[x + S * (y + S * z)]; 
                for (int ax = 0; ax < 3; ax++)
                {
                    int dx = ax == 0 ? 1 : 0, dy = ax == 1 ? 1 : 0, dz = ax == 2 ? 1 : 0; float e = g[x + dx + S * (y + dy + S * (z + dz))]; if (a < 0 == e < 0) continue;
                    int ux = ax == 0 ? 0 : 1, uy = ax == 0 ? 1 : 0, uz = 0, wx = 0, wy = ax == 2 ? 1 : 0, wz = ax == 2 ? 0 : 1;
                    int I(int i, int j, int k) => vi[i + C * (j + C * k)];
                    int v0 = I(x - ux - wx, y - uy - wy, z - uz - wz), v1 = I(x - wx, y - wy, z - wz), v2 = I(x, y, z), v3 = I(x - ux, y - uy, z - uz); if (v0 < 0 || v1 < 0 || v2 < 0 || v3 < 0) continue;
                    int id = vs[v0].id; if (vs[v1].id == vs[v2].id) id = vs[v1].id; int A = Out(v0, id), Bq = Out(v1, id), Cq = Out(v2, id), Dq = Out(v3, id);
                    Vector3 fn = Vector3.Cross(vs[v1].p - vs[v0].p, vs[v2].p - vs[v0].p); if (Vector3.Dot(fn, vs[v0].n + vs[v1].n + vs[v2].n) >= 0) bits.Quad(A, Bq, Cq, Dq); else bits.Quad(A, Dq, Cq, Bq);
                }
            }
            return bits;
        }
    }

    public sealed class MeshBits
    {
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), ax = new List<Vector3>(); public List<Vector4> t = new List<Vector4>(), l = new List<Vector4>(); public List<Color> c = new List<Color>(); public List<int> tri = new List<int>();
        public int Add(Vector3 p, Vector3 nn, Vector3 X, Vector3 Z, Vector4 loc, Color col) { v.Add(p); n.Add(nn); t.Add(new Vector4(X.x, X.y, X.z, 1)); ax.Add(Z); l.Add(loc); c.Add(col); return v.Count - 1; }
        public void Quad(int a, int b, int d, int e) { tri.Add(a); tri.Add(b); tri.Add(d); tri.Add(a); tri.Add(d); tri.Add(e); }
        public void Append(MeshBits o) { int k = v.Count; v.AddRange(o.v); n.AddRange(o.n); ax.AddRange(o.ax); t.AddRange(o.t); l.AddRange(o.l); c.AddRange(o.c); foreach (int i in o.tri) tri.Add(i + k); }
        public Mesh ToMesh(string name) { var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetTangents(t); m.SetColors(c); m.SetUVs(0, l); m.SetUVs(1, ax); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m; }
    }

    // Leaves: bent cards from the atlas (Tools/make_textures.py CELLS order, 4 x 4), gathered into one mesh per 60-unit square
    public enum Leaf { Redwood, Laurel, Plane, Ginkgo, Fern, Cycad, Lichen, Moss, DeadLeaf, DeadGinkgo, DeadRedwood, Fibre, Tall, Grass, Acacia, Sedge }
    public sealed class Cards
    {
        class Bin { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> u = new List<Vector2>(); public List<Color> c = new List<Color>(); public List<int> t = new List<int>(); }
        readonly Dictionary<Vector3Int, Bin> bins = new Dictionary<Vector3Int, Bin>(); readonly float size; public int Count;
        static readonly float[] W = { .83f, .74f, 1.01f, .99f, .44f, .49f, .9f, 1f, .84f, .9f, .96f, 1f, .98f, .98f, .6f, .82f }; // used part of the cell's width
        static readonly float[] H = { 1, 1, 1, 1, 1, 1, 1, .47f, 1, 1, 1, .64f, .94f, .88f, .97f, .92f };
        public Cards(float binSize) { size = binSize; }
        /// <summary>root = the stem's foot, dir = towards the tip, up = the side that faces the sky; len in units; droop bends the tip down.</summary>
        public void Add(Leaf k, Vector3 root, Vector3 dir, Vector3 up, float len, float droop, float vis, float shade, float yellow, float wind, Vector3? soft = null, int seg = 3, float narrow = 1)
        {
            dir.Normalize(); Vector3 side = Vector3.Cross(up, dir); if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(Vector3.right, dir); side.Normalize(); up = Vector3.Cross(dir, side);
            var key = size > 9e3f ? Vector3Int.zero : Vector3Int.FloorToInt(root / size); if (!bins.TryGetValue(key, out var b)) bins[key] = b = new Bin(); int i = (int)k, s = b.v.Count; Count++;
            float w = W[i] * .5f + .008f, h = H[i]; float full = len / h * narrow; Vector3 p = root, d = dir;
            for (int y = 0; y <= seg; y++)
            {
                float f = y / (float)seg; Vector3 nn = Vector3.Cross(d, side).normalized;
                for (int x = -1; x <= 1; x++)
                {
                    b.v.Add(p + side * (x * w * full) + nn * (-Mathf.Abs(x) * .10f * w * full)); Vector3 q = (nn + side * (x * .35f)).normalized; if (soft.HasValue) q = (q * .45f + (p - soft.Value).normalized).normalized; b.n.Add(q);
                    b.u.Add(new Vector2((i % 4 + .5f + x * w) / 4f, 1 - (i / 4 + 1 - .012f - f * h * .976f) / 4f)); b.c.Add(new Color(wind * (.25f + .75f * f), shade, yellow, vis));
                }
                p += d * (len / seg); d = Vector3.RotateTowards(d, Vector3.down, droop / seg, 0);
            }
            for (int y = 0; y < seg; y++) for (int x = 0; x < 2; x++) { int a = s + y * 3 + x; b.t.Add(a); b.t.Add(a + 3); b.t.Add(a + 1); b.t.Add(a + 1); b.t.Add(a + 3); b.t.Add(a + 4); }
        }
        public List<Mesh> Build(string name)
        {
            var o = new List<Mesh>(); foreach (var kv in bins) { var b = kv.Value; var m = new Mesh { name = $"{name} {kv.Key.x} {kv.Key.y} {kv.Key.z}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.u); m.SetColors(b.c); m.SetTriangles(b.t, 0); m.RecalculateBounds(); var bb = m.bounds; bb.Expand(2); m.bounds = bb; o.Add(m); }
            return o;
        }
    }
}
