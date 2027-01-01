using UnityEngine;

namespace Prehistoric
{
    // The sea floor of the Haikouichthys chapter: where the sponges stand close together, the way across, the trilobite's path, and where the Hallucigenias walk.
    public sealed class DawnLand : MonoBehaviour
    {
        public static DawnLand I { get; private set; } /// <summary>x, z, radius, height of the thickets</summary>
        public Vector4[] clumps; public Vector3[] steps, swarms, plough, herds, beat, flat; public Vector3 start, startLook, thicket; void Awake() => I = this; void OnEnable() => I = this;
        public static Vector3 On(Vector3 p, float up = 0) { p.y = River.I.Bed(p.x, p.z) + up; return p; }
        /// <summary>0..1: how well the sponges hide you here.</summary>
        public float Cover(Vector3 p) { float b = 0, g = p.y - River.I.Bed(p.x, p.z); foreach (var c in clumps) { if (g > c.w * .7f) continue; float d = new Vector2(p.x - c.x, p.z - c.y).magnitude; b = Mathf.Max(b, Mathf.Clamp01((c.z - d) / 3 + .4f)); } return b; }
        public int Nearest(Vector3 p) { int b = 0; float m = 1e9f; for (int i = 0; i < clumps.Length; i++) { float d = new Vector2(p.x - clumps[i].x, p.z - clumps[i].y).magnitude - clumps[i].z; if (d < m) { m = d; b = i; } } return b; }
        public Vector3 At(int i, float up = 5) => On(new Vector3(clumps[i].x, 0, clumps[i].y), up);
        /// <summary>Turns a direction so that it leads round the thickets.</summary>
        public Vector3 Round(Vector3 me, Vector3 g, float wide) { float y = g.y; g.y = 0; Vector3 push = Vector3.zero; foreach (var c in clumps) { Vector3 q = new Vector3(me.x - c.x, 0, me.z - c.y); float r = c.z + wide, d = q.magnitude; if (d > r + 26 || d < .01f) continue; float f = Mathf.Clamp01((r + 24 - d) / 24); if (Vector3.Dot(-q, g) > -1 || d < r) { Vector3 s = Vector3.Cross(Vector3.up, q / d); if (Vector3.Dot(s, g) < 0) s = -s; push += s * (f * 1.3f) + q / d * (f * (d < r ? 2.4f : .4f)); } } g += push; g.y = y; return g.sqrMagnitude > 1e-4f ? g.normalized : Vector3.forward; }
    }
}
