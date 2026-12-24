using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Ground that can really be dug. The land is a height map; wherever a claw goes in, that square of it is swapped for a mesh made from "how deep inside the
    // earth is this point", with every bite taken out of it. Bites are kept as spheres (saved as such), each with its distance to the open air: light, heat and
    // the reach of a hunter all go by that.
    public sealed class Earth : MonoBehaviour
    {
        public static Earth I { get; private set; }
        public float[] height; public byte[] soil; /* four for each point: cracked, green later, gravel, stone */ public int n; public float x0, z0; public Material mat; public MeshFilter[] patches; public int across; public float level = -1; public float top = 30;
        public const int Col = 12, Patch = 48; const float S = .6f; const int N = 20, M = N + 4;
        public struct Bite { public Vector3 p; public float r, open; } public readonly List<Bite> bites = new List<Bite>(); readonly List<List<int>> near = new List<List<int>>();
        sealed class Chunk { public Vector3Int k; public float[] s = new float[M * M * M]; public short[] id = new short[M * M * M]; public GameObject go; public Mesh mesh; public MeshCollider col; public bool shape, look; }
        readonly Dictionary<Vector3Int, Chunk> chunks = new Dictionary<Vector3Int, Chunk>(); readonly HashSet<Vector2Int> open = new HashSet<Vector2Int>(); readonly Dictionary<int, (Mesh m, MeshCollider c)> own = new Dictionary<int, (Mesh, MeshCollider)>(); readonly List<Chunk> todo = new List<Chunk>();
        public int Chunks => chunks.Count; public float Slowest { get; private set; }
        void Awake() => I = this; void OnEnable() => I = this;

        // ---------------------------------------------------------------- the land as it was
        public float H(float x, float z) { float u = Mathf.Clamp(x - x0, 0, n - 1.001f), v = Mathf.Clamp(z - z0, 0, n - 1.001f); int i = (int)u, j = (int)v, k = i + j * n; u -= i; v -= j; return Mathf.Lerp(Mathf.Lerp(height[k], height[k + 1], u), Mathf.Lerp(height[k + n], height[k + n + 1], u), v); }
        public float H(Vector3 p) => H(p.x, p.z);
        public Vector3 Normal(float x, float z) => new Vector3(H(x - .8f, z) - H(x + .8f, z), 1.6f, H(x, z - .8f) - H(x, z + .8f)).normalized;
        public Color32 Tint(float x, float z)
        {
            float u = Mathf.Clamp(x - x0, 0, n - 1.001f), v = Mathf.Clamp(z - z0, 0, n - 1.001f); int i = (int)u, j = (int)v, k = (i + j * n) * 4, r = n * 4; u -= i; v -= j; byte B(int c) => (byte)Mathf.Lerp(Mathf.Lerp(soil[k + c], soil[k + 4 + c], u), Mathf.Lerp(soil[k + r + c], soil[k + r + 4 + c], u), v); return new Color32(B(0), B(1), B(2), B(3));
        }
        public bool Rock(float x, float z) => Tint(x, z).a > 120;
        public float Below(Vector3 p) => H(p) - p.y;
        static float Rough(Vector3 q) => (Mathf.PerlinNoise(q.x * .8f + q.y * .62f + 100, q.z * .8f - q.y * .45f + 100) - .5f) * .42f;

        /// <summary>Distance into the earth, with everything dug so far taken out; below 0 is air.</summary>
        public float Field(Vector3 p) { float s = Below(p) * Normal(p.x, p.z).y; for (int i = 0; i < bites.Count; i++) { var b = bites[i]; float dx = p.x - b.p.x, dy = p.y - b.p.y, dz = p.z - b.p.z, q = dx * dx + dy * dy + dz * dz, R = b.r + 1.6f; if (q > R * R) continue; s = Mathf.Min(s, Mathf.Sqrt(q) - b.r + Rough(p)); } return s; }
        /// <summary>How far a place is from the open air, along the tunnel (0 outside); and the bite it is in, or -1.</summary>
        public float Open(Vector3 p, out int at) { at = -1; if (Below(p) < .7f) return 0; float bd = 1.2f; for (int i = 0; i < bites.Count; i++) { float d = (bites[i].p - p).sqrMagnitude; float R = bites[i].r + 1.2f; if (d > R * R) continue; d = Mathf.Sqrt(d) - bites[i].r; if (d < bd) { bd = d; at = i; } } return at < 0 ? 0 : bites[at].open + .01f; }
        public float Open(Vector3 p) => Open(p, out _);
        /// <summary>The way out nearest to a place in a tunnel: follows the tunnel to where it opens.</summary>
        public Vector3 Mouth(Vector3 p) { Open(p, out int i); if (i < 0) return p; for (int g = 0; g < 400 && bites[i].open > .5f; g++) { int b = i; foreach (int k in near[i]) if (bites[k].open < bites[b].open) b = k; if (b == i) break; i = b; } var q = bites[i].p; q.y = H(q); return q; }
        /// <summary>The deepest floor of what has been dug and still has a way out.</summary>
        public float Deepest(out Vector3 at) { float d = 0; at = Vector3.zero; foreach (var b in bites) { if (b.open > 900) continue; float e = Below(b.p) + b.r; if (e > d) { d = e; at = b.p; } } return d; }

        // ---------------------------------------------------------------- digging
        public enum Got { Air, Earth, Rock, Wet }
        /// <summary>Takes a bite. It says what the claws met.</summary>
        public Got Dig(Vector3 p, float r, bool always = false)
        {
            if (Mathf.Abs(p.x) > 222 || Mathf.Abs(p.z) > 222) return Got.Rock; float f = Field(p); if (f < -r * .82f) return Got.Air; if (Rock(p.x, p.z)) return Got.Rock; if (!always && p.y - r < level - 1.05f) return Got.Wet; Add(new Bite { p = p, r = r, open = 999 }, true); return Got.Earth;
        }
        void Add(Bite b, bool now)
        {
            int i = bites.Count; var l = new List<int>(); if (Below(b.p) * Normal(b.p.x, b.p.z).y < b.r - .1f) b.open = 0; for (int k = 0; k < i; k++) { float d = (bites[k].p - b.p).magnitude; if (d > (bites[k].r + b.r) * .75f) continue; l.Add(k); near[k].Add(i); b.open = Mathf.Min(b.open, bites[k].open + d); } bites.Add(b); near.Add(l); Relax(i);
            float R = b.r + 1.3f; Vector3Int a = Key(b.p - Vector3.one * R), z = Key(b.p + Vector3.one * R); for (int x = a.x; x <= z.x; x++) for (int q = a.z; q <= z.z; q++) Uncover(x, q); for (int x = a.x; x <= z.x; x++) for (int y = a.y; y <= z.y; y++) for (int q = a.z; q <= z.z; q++) { var c = Get(new Vector3Int(x, y, q)); Cut(c, i); c.shape = true; if (now) Make(c); else Later(c); }
        }
        void Relax(int from)
        {   // a new way out brings light to everything behind it
            var q = new Queue<int>(); q.Enqueue(from); while (q.Count > 0) { int i = q.Dequeue(); foreach (int k in near[i]) { float o = bites[i].open + (bites[i].p - bites[k].p).magnitude; if (o > bites[k].open - .05f) continue; var b = bites[k]; bool much = b.open - o > .6f; b.open = o; bites[k] = b; q.Enqueue(k); if (much) { Vector3Int a = Key(b.p - Vector3.one * 1.8f), z = Key(b.p + Vector3.one * 1.8f); for (int x = a.x; x <= z.x; x++) for (int y = a.y; y <= z.y; y++) for (int w = a.z; w <= z.z; w++) if (chunks.TryGetValue(new Vector3Int(x, y, w), out var c)) Later(c); } } }
        }
        void Later(Chunk c) { c.look = true; if (!todo.Contains(c)) todo.Add(c); }
        void Update() { for (int i = 0; i < 2 && todo.Count > 0; i++) { var c = todo[todo.Count - 1]; todo.RemoveAt(todo.Count - 1); if (c.look || c.shape) Make(c); } }
        public void Finish() { while (todo.Count > 0) { var c = todo[todo.Count - 1]; todo.RemoveAt(todo.Count - 1); if (c.look || c.shape) Make(c); } }
        /// <summary>Everything dug, for the save: x, y, z and radius in fiftieths.</summary>
        public int[] Pack() { var o = new int[bites.Count * 4]; for (int i = 0; i < bites.Count; i++) { var b = bites[i]; o[i * 4] = Mathf.RoundToInt(b.p.x * 50); o[i * 4 + 1] = Mathf.RoundToInt(b.p.y * 50); o[i * 4 + 2] = Mathf.RoundToInt(b.p.z * 50); o[i * 4 + 3] = Mathf.RoundToInt(b.r * 50); } return o; }
        public void Unpack(int[] o) { if (o == null) return; for (int i = 0; i + 3 < o.Length; i += 4) Add(new Bite { p = new Vector3(o[i], o[i + 1], o[i + 2]) / 50f, r = o[i + 3] / 50f, open = 999 }, false); Finish(); }
        /// <summary>Lets the earth fall in again wherever the test says so.</summary>
        public void Fill(System.Predicate<Bite> gone)
        {
            var keep = new List<Bite>(); foreach (var b in bites) if (!gone(b)) keep.Add(b); bites.Clear(); near.Clear(); foreach (var c in chunks.Values) { Ground(c); c.shape = true; Later(c); } foreach (var b in keep) Add(new Bite { p = b.p, r = b.r, open = 999 }, false); Finish();
        }

        // ---------------------------------------------------------------- the meshes
        Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.FloorToInt((p.x - x0) / Col), Mathf.FloorToInt((p.y + 24) / Col), Mathf.FloorToInt((p.z - z0) / Col)); Vector3 Origin(Vector3Int k) => new Vector3(x0 + k.x * Col, k.y * Col - 24, z0 + k.z * Col);
        void Uncover(int cx, int cz)
        {
            var k = new Vector2Int(cx, cz); int all = across * Patch / Col; if (cx < 0 || cz < 0 || cx >= all || cz >= all || !open.Add(k)) return; int per = Patch / Col, px = cx / per, pz = cz / per, id = px + pz * across;
            if (!own.TryGetValue(id, out var o)) { var mf = patches[id]; o = (Instantiate(mf.sharedMesh), mf.GetComponent<MeshCollider>()); mf.sharedMesh = o.m; own[id] = o; }
            var t = new List<int>(Patch * Patch * 6); int w = Patch + 1; for (int z = 0; z < Patch; z++) for (int x = 0; x < Patch; x++) { if (open.Contains(new Vector2Int(px * per + x / Col, pz * per + z / Col))) continue; int a = x + z * w; t.Add(a); t.Add(a + w); t.Add(a + w + 1); t.Add(a); t.Add(a + w + 1); t.Add(a + 1); } o.m.SetTriangles(t, 0); o.c.sharedMesh = null; if (t.Count > 0) o.c.sharedMesh = o.m;
            float lo = 1e9f, hi = -1e9f; for (int z = 0; z <= Col; z++) for (int x = 0; x <= Col; x++) { float h = H(x0 + cx * Col + x, z0 + cz * Col + z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } int a0 = Mathf.FloorToInt((lo - 1 + 24) / Col), a1 = Mathf.FloorToInt((hi + 1 + 24) / Col); for (int y = a0; y <= a1; y++) { var c = Get(new Vector3Int(cx, y, cz)); c.shape = true; Make(c); }
        }
        Chunk Get(Vector3Int k)
        {
            if (chunks.TryGetValue(k, out var c)) return c; c = new Chunk { k = k }; chunks[k] = c; Ground(c); for (int i = 0; i < bites.Count; i++) Cut(c, i);
            c.go = new GameObject($"Earth {k.x} {k.y} {k.z}"); c.go.transform.SetParent(patches[0].transform.parent, false); c.mesh = new Mesh { name = c.go.name }; c.mesh.MarkDynamic(); c.go.AddComponent<MeshFilter>().sharedMesh = c.mesh; c.go.AddComponent<MeshRenderer>().sharedMaterial = mat; c.col = c.go.AddComponent<MeshCollider>(); return c;
        }
        void Ground(Chunk c)
        { var o = Origin(c.k); for (int z = 0; z < M; z++) for (int x = 0; x < M; x++) { float X = o.x + (x - 2) * S, Z = o.z + (z - 2) * S, h = H(X, Z), s = Normal(X, Z).y; for (int y = 0; y < M; y++) { int i = x + M * (y + M * z); c.s[i] = (h - o.y - (y - 2) * S) * s; c.id[i] = -1; } } }
        void Cut(Chunk c, int bi)
        {
            var b = bites[bi]; var o = Origin(c.k); float R = b.r + .9f; int L(float v) => Mathf.Max(0, Mathf.CeilToInt((v - R) / S) + 2); int U(float v) => Mathf.Min(M - 1, Mathf.FloorToInt((v + R) / S) + 2); Vector3 q = b.p - o; int x0_ = L(q.x), x1 = U(q.x), y0 = L(q.y), y1 = U(q.y), z0_ = L(q.z), z1 = U(q.z);
            for (int z = z0_; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0_; x <= x1; x++) { var p = new Vector3(o.x + (x - 2) * S, o.y + (y - 2) * S, o.z + (z - 2) * S); float d = (p - b.p).magnitude - b.r; if (d > .9f) continue; d += Rough(p); int i = x + M * (y + M * z); if (d < c.s[i]) { c.s[i] = d; c.id[i] = (short)bi; } }
        }
        static readonly int[] vi = new int[M * M * M]; static readonly List<Vector3> V = new List<Vector3>(), Nn = new List<Vector3>(); static readonly List<Color32> Cc = new List<Color32>(); static readonly List<Vector2> Uv = new List<Vector2>(); static readonly List<int> T = new List<int>();
        void Make(Chunk c)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); bool shape = c.shape; c.shape = c.look = false; V.Clear(); Nn.Clear(); Cc.Clear(); Uv.Clear(); T.Clear(); var s = c.s; var o = Origin(c.k); const int MM = M * M;
            for (int z = 0; z < M - 1; z++) for (int y = 0; y < M - 1; y++) for (int x = 0; x < M - 1; x++)
            {
                int i = x + M * y + MM * z; float a = s[i], b = s[i + 1], d = s[i + M], e = s[i + M + 1], f = s[i + MM], g = s[i + MM + 1], h = s[i + MM + M], k = s[i + MM + M + 1]; bool A = a > 0; if (A == b > 0 && A == d > 0 && A == e > 0 && A == f > 0 && A == g > 0 && A == h > 0 && A == k > 0) { vi[i] = -1; continue; }
                float sx = 0, sy = 0, sz = 0; int cnt = 0; void E(float p, float q, float px, float py, float pz, int ax) { if (p > 0 == q > 0) return; float t = p / (p - q); sx += px + (ax == 0 ? t : 0); sy += py + (ax == 1 ? t : 0); sz += pz + (ax == 2 ? t : 0); cnt++; }
                E(a, b, 0, 0, 0, 0); E(d, e, 0, 1, 0, 0); E(f, g, 0, 0, 1, 0); E(h, k, 0, 1, 1, 0); E(a, d, 0, 0, 0, 1); E(b, e, 1, 0, 0, 1); E(f, h, 0, 0, 1, 1); E(g, k, 1, 0, 1, 1); E(a, f, 0, 0, 0, 2); E(b, g, 1, 0, 0, 2); E(d, h, 0, 1, 0, 2); E(e, k, 1, 1, 0, 2); sx /= cnt; sy /= cnt; sz /= cnt;
                var nn = new Vector3((a - b) * (1 - sy) * (1 - sz) + (d - e) * sy * (1 - sz) + (f - g) * (1 - sy) * sz + (h - k) * sy * sz, (a - d) * (1 - sx) * (1 - sz) + (b - e) * sx * (1 - sz) + (f - h) * (1 - sx) * sz + (g - k) * sx * sz, (a - f) * (1 - sx) * (1 - sy) + (b - g) * sx * (1 - sy) + (d - h) * (1 - sx) * sy + (e - k) * sx * sy);
                vi[i] = V.Count; var p0 = new Vector3(o.x + (x - 2 + sx) * S, o.y + (y - 2 + sy) * S, o.z + (z - 2 + sz) * S); V.Add(p0); Nn.Add(nn.normalized); int id = -1; float best = 1e9f; for (int q = 0; q < 8; q++) { int j = i + (q & 1) + M * (q >> 1 & 1) + MM * (q >> 2); float v = Mathf.Abs(s[j]); if (c.id[j] >= 0 && v < best) { best = v; id = c.id[j]; } }
                float depth = Below(p0); var tc = Tint(p0.x, p0.z); float vis = 1; if (id >= 0 && depth > .12f) vis = Mathf.Lerp(.95f, .95f * Mathf.Exp(-bites[id].open / 6.5f), Mathf.Clamp01(depth * .8f)); Cc.Add(new Color32(tc.r, tc.g, tc.b, (byte)(255 * vis))); Uv.Add(new Vector2(id < 0 ? 0 : Mathf.Max(0, depth), tc.a / 255f));
            }
            int lx = open.Contains(new Vector2Int(c.k.x - 1, c.k.z)) ? 2 : 1, hx = open.Contains(new Vector2Int(c.k.x + 1, c.k.z)) ? N + 1 : N + 2, lz = open.Contains(new Vector2Int(c.k.x, c.k.z - 1)) ? 2 : 1, hz = open.Contains(new Vector2Int(c.k.x, c.k.z + 1)) ? N + 1 : N + 2;
            for (int z = lz; z <= hz; z++) for (int y = 2; y <= N + 1; y++) for (int x = lx; x <= hx; x++)
            {
                int i = x + M * y + MM * z; bool a = s[i] > 0;
                if (a != s[i + 1] > 0) Quad(vi[i - M - MM], vi[i - MM], vi[i], vi[i - M], a); if (a != s[i + M] > 0) Quad(vi[i - 1 - MM], vi[i - 1], vi[i], vi[i - MM], a); if (a != s[i + MM] > 0) Quad(vi[i - 1 - M], vi[i - M], vi[i], vi[i - 1], a);
            }
            c.mesh.Clear(); c.mesh.SetVertices(V); c.mesh.SetNormals(Nn); c.mesh.SetColors(Cc); c.mesh.SetUVs(0, Uv); c.mesh.SetTriangles(T, 0); c.mesh.RecalculateBounds(); if (shape || !c.col.sharedMesh) { c.col.sharedMesh = null; if (T.Count > 0) c.col.sharedMesh = c.mesh; } Slowest = Mathf.Max(Slowest, (float)sw.Elapsed.TotalMilliseconds);
        }
        static void Quad(int a, int b, int c, int d, bool solid) { if (a < 0 || b < 0 || c < 0 || d < 0) return; if (solid) { T.Add(a); T.Add(b); T.Add(c); T.Add(a); T.Add(c); T.Add(d); } else { T.Add(a); T.Add(c); T.Add(b); T.Add(a); T.Add(d); T.Add(c); } }
    }
}
