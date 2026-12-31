using UnityEngine;

namespace Prehistoric
{
    // The river: the shape of its bed (baked by RiverBuilder), the height of the water, which falls day by day, and everything the shaders need to know about it.
    public sealed class River : MonoBehaviour
    {
        public static River I { get; private set; }
        [System.Serializable] public struct Pool { public string name; public Vector2 at, r; public Vector3 hide, hideDir; public Vector3 rest; }
        [System.Serializable] public struct Spot { public Food kind; public Vector3 pos, normal; }
        public float[] bed; public int nx, nz; public float x0, z0, cell; public Transform surface; public Pool[] pools; public Vector3[] wallows; public Vector3 nest; public Spot[] spots; public float level; public Vector2 lo, hi;
        readonly Vector4[] rings = new Vector4[10]; int ring; static readonly int Rings = Shader.PropertyToID("_PsRings");
        /// <summary>Height of the water by the day (0 = the first morning).</summary>
        static readonly Vector2[] Fall = { new Vector2(0, 0), new Vector2(1, -1.5f), new Vector2(2, -4.4f), new Vector2(3, -7), new Vector2(4, -9), new Vector2(5, -10) };
        public static float LevelAt(float d) { for (int i = 1; i < Fall.Length; i++) if (d < Fall[i].x) return Mathf.Lerp(Fall[i - 1].y, Fall[i].y, (d - Fall[i - 1].x) / (Fall[i].x - Fall[i - 1].x)); return Fall[^1].y; }
        void Awake() => I = this; void OnEnable() => I = this;
        void OnDisable() { Shader.SetGlobalVector("_PsWater", Vector4.zero); }
        void Update()
        {
            var S = RiverRules.I; if (S) { float want = LevelAt(S.Time01); level = Mathf.Abs(level - want) > 1 ? want : Mathf.MoveTowards(level, want, Time.deltaTime * .5f); }
            for (int i = 0; i < 10; i++) if (rings[i].w > 0) { rings[i].z += Time.deltaTime; if (rings[i].z > 4) rings[i].w = 0; } Apply();
        }
        public void Apply()
        {
            if (surface) surface.position = new Vector3(0, level, 0); float day = Daylight.I ? Mathf.InverseLerp(5.4f, 7.5f, Daylight.I.hour) * Mathf.InverseLerp(20.2f, 18, Daylight.I.hour) : 1; Shader.SetGlobalVector("_PsWater", new Vector4(level, fade, 2.1f * day, 1)); Shader.SetGlobalVector("_PsSea", new Vector4(sea, dim, 0, 0)); Shader.SetGlobalVector("_PsMurk", new Vector4(tint.x, tint.y, tint.z, murk)); Shader.SetGlobalVector("_PsDry", new Vector4(-level, 0, 0, 0)); Shader.SetGlobalVectorArray(Rings, rings);
        }
        /// <summary>How fast the light goes with the depth; 1 in the open sea.</summary>
        public float fade = .040f, sea, dim; /* dim: dark forest water mirrors less */ public float murk = .036f; public Vector3 tint = new Vector3(.40f, .37f, .17f);
        public void Ring(Vector3 p, float k) { rings[ring] = new Vector4(p.x, p.z, 0, k); ring = (ring + 1) % 10; }
        /// <summary>Height of the ground, whether under water or not.</summary>
        public float Bed(float x, float z)
        {
            float u = Mathf.Clamp((x - x0) / cell, 0, nx - 1.001f), v = Mathf.Clamp((z - z0) / cell, 0, nz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = i + j * nx; return Mathf.Lerp(Mathf.Lerp(bed[k], bed[k + 1], u), Mathf.Lerp(bed[k + nx], bed[k + nx + 1], u), v);
        }
        public float Depth(Vector3 p) => level - Bed(p.x, p.z);
        public Vector3 Normal(Vector3 p) => new Vector3(Bed(p.x - 1, p.z) - Bed(p.x + 1, p.z), 2, Bed(p.x, p.z - 1) - Bed(p.x, p.z + 1)).normalized;
        /// <summary>Which way the water gets deeper.</summary>
        public Vector3 Deeper(Vector3 p, float r = 8) => new Vector3(Bed(p.x - r, p.z) - Bed(p.x + r, p.z), 0, Bed(p.x, p.z - r) - Bed(p.x, p.z + r)).normalized;
        /// <summary>The pool nearest to a place.</summary>
        public int PoolAt(Vector3 p) { int b = 0; float d = 1e9f; for (int i = 0; i < pools.Length; i++) { float e = new Vector2((p.x - pools[i].at.x) / pools[i].r.x, (p.z - pools[i].at.y) / pools[i].r.y).magnitude; if (e < d) { d = e; b = i; } } return b; }
        /// <summary>The hollow log near a place, or -1.</summary>
        public int InHide(Vector3 p) { for (int i = 0; i < pools.Length; i++) { Vector3 q = p - pools[i].hide; float a = Vector3.Dot(q, pools[i].hideDir); if (Mathf.Abs(a) < 13 && (q - pools[i].hideDir * a).magnitude < 4.2f) return i; } return -1; }
        public bool InWallow(Vector3 p) { foreach (var w in wallows) if (new Vector2(p.x - w.x, p.z - w.z).magnitude < 8.5f && Mathf.Abs(p.y - w.y) < 3) return true; return false; }
        public Vector3 In(int pool, System.Random r, float inner, float outer) { float a = (float)r.NextDouble() * 6.283f, d = Mathf.Lerp(inner, outer, (float)r.NextDouble()); var p = pools[pool]; float x = p.at.x + Mathf.Cos(a) * d * p.r.x, z = p.at.y + Mathf.Sin(a) * d * p.r.y; return new Vector3(x, Bed(x, z), z); }
    }
}
