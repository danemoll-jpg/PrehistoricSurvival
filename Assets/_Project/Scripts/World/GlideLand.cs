using UnityEngine;

namespace Prehistoric
{
    // The Jurassic forest of the glider: where every trunk stands (and leans), where feet can hold, the lake, the cliff and the green valley below it.
    public sealed class GlideLand : MonoBehaviour
    {
        public static GlideLand I { get; private set; } public const int Steps = 14; public const float High = 11;
        public PerchData perches; public int[] first; /* the first perch of each tree, and one more at the end */ public Vector3[] trunks, mid; /* the middle of each trunk every 11 units up */ public float[] thick; public int[] route /* the trees your mother shows you; the last one is the tree with the cones */, dead /* the trees in the lake */, green /* the trees of the valley */; public Vector3[] cones, conesUp; public Transform surface; public float level = -1.6f, lakeA = 548, lakeB = 802, cliff = 1130; readonly Vector4[] rings = new Vector4[10]; int ring;
        void Awake() => I = this; void OnEnable() => I = this; void OnDisable() => Shader.SetGlobalVector("_PsWater", Vector4.zero);
        void Update() { for (int i = 0; i < 10; i++) if (rings[i].w > 0) { rings[i].z += Time.deltaTime; if (rings[i].z > 4) rings[i].w = 0; } Apply(); }
        /// <summary>The valley lies deeper than the lake, so the water is only there while you are near it.</summary>
        /// <summary>How high the water stands here: behind the cliff there is none.</summary>
        public float Surf(Vector3 p) => p.z < 1010 ? level : -1e9f;
        public void Apply() { bool near = !Application.isPlaying || !Glider.I || Glider.I.transform.position.z < 1010; if (surface) { surface.position = new Vector3(0, level, 0); if (Application.isPlaying) surface.gameObject.SetActive(near); } Shader.SetGlobalVector("_PsWater", near ? new Vector4(level, .16f, 1.1f, 1) : Vector4.zero); Shader.SetGlobalVector("_PsMurk", new Vector4(.09f, .12f, .08f, .16f)); Shader.SetGlobalVectorArray("_PsRings", rings); Shader.SetGlobalVector("_PsSeason", Vector4.zero); }
        public void Ring(Vector3 p, float k) { rings[ring] = new Vector4(p.x, p.z, 0, k); ring = (ring + 1) % 10; }
        public Vector3 Mid(int t, float y) { float k = Mathf.Clamp((y - trunks[t].y) / High, 0, Steps - 1.001f); int i = (int)k; return Vector3.Lerp(mid[t * Steps + i], mid[t * Steps + i + 1], k - i); }
        /// <summary>The tree whose trunk is nearest, and how far its bark is.</summary>
        public int Tree(Vector3 p, out float off) { int b = 0; off = 1e9f; for (int t = 0; t < trunks.Length; t++) { float dx = trunks[t].x - p.x, dz = trunks[t].z - p.z; if (dx * dx + dz * dz > 4900) continue; Vector3 m = Mid(t, p.y); float d = new Vector2(m.x - p.x, m.z - p.z).magnitude - thick[t]; if (d < off) { off = d; b = t; } } return b; }
        /// <summary>The place for the feet on a tree that is nearest to a point; kind 0 limb, 1 trunk, -1 any.</summary>
        public int Foot(int t, Vector3 p, int kind = -1) { int b = first[t]; float d = 1e9f; for (int i = first[t]; i < first[t + 1]; i++) { if (kind >= 0 && perches.kind[i] != kind) continue; float e = (perches.p[i] - p).sqrMagnitude; if (e < d) { d = e; b = i; } } return b; }
    }
}
