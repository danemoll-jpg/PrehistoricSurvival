using UnityEngine;

namespace Prehistoric
{
    // What the megalodon chapter knows about its sea: the clefts where only a young shark fits, where rays lie buried, the mouth of the bay, the seals' rock, and where the small whales feed. Rocks are in SeaLand beside it.
    public sealed class MegaLand : MonoBehaviour
    {
        public static MegaLand I { get; private set; } public Vector4[] cracks; /* x y z r */ public Vector3[] rays, trail; public Vector3 start, bay, mouth, haul, whales; public float haulR = 70; public const float Gate = 930;
        void Awake() => I = this;
        /// <summary>The cleft this place is in, or -1.</summary>
        public int In(Vector3 p) { for (int i = 0; i < cracks.Length; i++) { var c = cracks[i]; if (new Vector2(p.x - c.x, p.z - c.z).magnitude < c.w && p.y < c.y + 26) return i; } return -1; }
        public Vector3 Crack(int i) => cracks[i];
        public int Nearest(Vector3 p) { int b = 0; float d = 1e9f; for (int i = 0; i < cracks.Length; i++) { float e = ((Vector3)cracks[i] - p).sqrMagnitude; if (e < d) { d = e; b = i; } } return b; }
        /// <summary>Where on the scent trail a place is nearest to it: how far along (0..1), and how far off.</summary>
        public float Along(Vector3 p, out float off) { off = 1e9f; float best = 0; for (int i = 0; i + 1 < trail.Length; i++) { Vector3 a = trail[i], d = trail[i + 1] - a, q = p - a; d.y = q.y = 0; float t = Mathf.Clamp01(Vector3.Dot(q, d) / d.sqrMagnitude), e = (q - d * t).magnitude; if (e < off) { off = e; best = (i + t) / (trail.Length - 1); } } return best; }
        public Vector3 On(float t) { t = Mathf.Clamp01(t) * (trail.Length - 1); int i = Mathf.Min((int)t, trail.Length - 2); return Vector3.Lerp(trail[i], trail[i + 1], t - i); }
    }
}
