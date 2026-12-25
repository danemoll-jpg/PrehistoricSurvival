using UnityEngine;

namespace Prehistoric
{
    // The warm forest of the primate chapter: its perches, sleeping holes, thick leaves to hide in, where food is, and the water under it.
    public sealed class Canopy : MonoBehaviour
    {
        public static Canopy I { get; private set; } public PerchData perches; public Vector3[] dens /* the floor of each sleeping hole; the last is the grove */, fruit, fruitUp, beetle, beetleUp, moth, kinAt, kinUp, lost /* where the lost young one sits, and its up */, trunks; public Vector4[] cover; /* a ball of leaves: place, radius */ public Transform surface; public float level = -1.6f, river0 = 985, river1 = 1096; readonly Vector4[] rings = new Vector4[10]; int ring;
        void Awake() => I = this; void OnEnable() => I = this; void OnDisable() => Shader.SetGlobalVector("_PsWater", Vector4.zero);
        void Update() { for (int i = 0; i < 10; i++) if (rings[i].w > 0) { rings[i].z += Time.deltaTime; if (rings[i].z > 4) rings[i].w = 0; } Apply(); }
        public void Apply() { if (surface) surface.position = new Vector3(0, level, 0); float day = Daylight.I ? Mathf.InverseLerp(5.4f, 7.5f, Daylight.I.hour) * Mathf.InverseLerp(20.2f, 18, Daylight.I.hour) : 1; Shader.SetGlobalVector("_PsWater", new Vector4(level, .16f, 1.2f * day, 1)); Shader.SetGlobalVector("_PsMurk", new Vector4(.10f, .13f, .07f, .16f)); Shader.SetGlobalVectorArray("_PsRings", rings); float z = Leaper.I && Application.isPlaying ? Leaper.I.transform.position.z : 0; Shader.SetGlobalVector("_PsSeason", new Vector4(.62f * Dry(z), 0, .10f * Dry(z), 0)); }
        /// <summary>1 where the heat has dried the forest out, 0 where it is wet and green.</summary>
        public static float Dry(float z) => Mathf.Max(Mathf.SmoothStep(1, 0, (z - 250) / 90), Mathf.SmoothStep(0, 1, (z - 580) / 70) * Mathf.SmoothStep(1, 0, (z - 890) / 110));
        public void Ring(Vector3 p, float k) { rings[ring] = new Vector4(p.x, p.z, 0, k); ring = (ring + 1) % 10; }
        /// <summary>0..1: how well the leaves hide something here.</summary>
        public float Cover(Vector3 q) { float b = 0; foreach (var c in cover) { float dx = c.x - q.x, dy = c.y - q.y, dz = c.z - q.z, d = dx * dx + dy * dy + dz * dz; if (d < c.w * c.w) b = Mathf.Max(b, Mathf.Clamp01((c.w - Mathf.Sqrt(d)) / 1.5f)); } return b; }
        public bool InDen(Vector3 p, int i) => i >= 0 && i < dens.Length - 1 && new Vector2(p.x - dens[i].x, p.z - dens[i].z).magnitude < 6.2f && Mathf.Abs(p.y - dens[i].y - 2) < 4.6f && p.z - dens[i].z < 5.4f;
        public int Den(Vector3 p) { for (int i = 0; i < dens.Length - 1; i++) if (InDen(p, i)) return i; return -1; }
    }
}
