using UnityEngine;

namespace Prehistoric
{
    // A drop of the first sea: the shape of its floor (baked by CellBuilder), the grains of sand that stand in the way, and the colour of the water in the two times of the chapter.
    // Here one unit is about a hundredth of a millimetre: you are one unit in radius.
    public sealed class Drop : MonoBehaviour
    {
        public static Drop I { get; private set; }
        public float[] bed; public int n; public float x0, cell; public Vector4[] grains; /* place, radius */ public float edge = 78, top = 40; public float era; // 0 the first, 1 a billion years later
        void Awake() => I = this; void OnEnable() => I = this; void OnDisable() { Shader.SetGlobalVector("_PsWater", Vector4.zero); } void Update() => Apply();
        public void Apply() { Color c = Color.Lerp(new Color(.20f, .42f, .27f), new Color(.13f, .36f, .43f), era); Shader.SetGlobalVector("_PsWater", new Vector4(58, .0085f, 1.1f, 1)); Shader.SetGlobalVector("_PsMurk", new Vector4(c.r, c.g, c.b, Mathf.Lerp(.030f, .026f, era))); }
        public float Bed(float x, float z) { float u = Mathf.Clamp((x - x0) / cell, 0, n - 1.001f), v = Mathf.Clamp((z - x0) / cell, 0, n - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = i + j * n; return Mathf.Lerp(Mathf.Lerp(bed[k], bed[k + 1], u), Mathf.Lerp(bed[k + n], bed[k + n + 1], u), v); }
        /// <summary>Keeps something of radius r in the water: above the floor, out of the grains, inside the edge.</summary>
        public Vector3 Keep(Vector3 p, float r)
        {
            foreach (var g in grains) { Vector3 q = p - (Vector3)g; float m = q.magnitude, w = g.w + r; if (m < w) p = (Vector3)g + (m > .01f ? q / m : Vector3.up) * w; } Vector2 f = new Vector2(p.x, p.z); if (f.magnitude > edge) { f = f.normalized * edge; p.x = f.x; p.z = f.y; } p.y = Mathf.Clamp(p.y, Bed(p.x, p.z) + r + .3f, top); return p;
        }
        public Vector3 Somewhere(Vector3 about, float near, float far) { for (int i = 0; i < 30; i++) { Vector3 d = Random.onUnitSphere; d.y *= .45f; Vector3 p = about + d.normalized * Random.Range(near, far); if (new Vector2(p.x, p.z).magnitude < edge - 4 && p.y < top - 3 && p.y > Bed(p.x, p.z) + 3) return Keep(p, 2); } return Keep(about * .3f + Vector3.up * 12, 2); }
    }
}
