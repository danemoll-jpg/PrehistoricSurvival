using UnityEngine;

namespace Prehistoric
{
    // The coal swamp of the Hylonomus chapter (Joggins, Nova Scotia, about 318 million years ago): scale trees in black water, fallen trunks to cross on, two hollow stumps, and the shallow way of the giant millipede.
    // 1 unit is 10 cm. The shape of the ground is in River, the trunks are in ValleyLand.
    public sealed class SwampLand : MonoBehaviour
    {
        public static SwampLand I { get; private set; } public Vector3 start, startLook, stumpA, stumpB; /* the middle of each stump, on its floor */ public float inside = 6.2f; /// <summary>Per stump two ways in at the foot: where they are and which way leads in.</summary>
        public Vector3[] doorA, doorAIn, doorB, doorBIn; public Vector3[] ford; /* the giant's way */ public Vector3[] way; /* one good way over the logs, for the test and the hunters */ [System.Serializable] public struct Spot { public Vector3 at, up; public bool crawler; } public Spot[] spots; public Vector4[] cover; public Vector3[] fronds; /* dry fern leaves for the nest */ public Vector3[] trees; /* in the part you walk through: x, z, radius */
        void Awake() => I = this; void OnEnable() => I = this;
        public static float Y(float x, float z) => River.I.Bed(x, z); public static Vector3 On(Vector3 p) { p.y = Y(p.x, p.z); return p; }
        public bool In(Vector3 p, bool first) { Vector3 c = first ? stumpA : stumpB; return new Vector2(p.x - c.x, p.z - c.z).magnitude < inside && p.y > c.y - 1.5f && p.y < c.y + 19; }
        /// <summary>0..1: how well ferns hide something small here from above.</summary>
        public float Cover(Vector3 q) { float b = 0; foreach (var c in cover) { float dx = c.x - q.x, dz = c.z - q.z, d = dx * dx + dz * dz; if (d < c.w * c.w && q.y - c.y < 4) b = Mathf.Max(b, Mathf.Clamp01((c.w - Mathf.Sqrt(d)) / 1.4f)); } return b; }
        float[] len; /// <summary>A point on the giant's way, by distance from its beginning.</summary>
        public Vector3 Way(float s, out Vector3 dir)
        {
            if (len == null || len.Length != ford.Length) { len = new float[ford.Length]; for (int i = 1; i < ford.Length; i++) len[i] = len[i - 1] + (ford[i] - ford[i - 1]).magnitude; } int k = 0; while (k < ford.Length - 2 && s > len[k + 1]) k++; float t = (s - len[k]) / (len[k + 1] - len[k]); Vector3 a = ford[k], b = ford[k + 1]; dir = (b - a).normalized;
            if (t < 0 || t > 1) return a + dir * (s - len[k]); if (t > .5f && k < ford.Length - 2) dir = Vector3.Slerp(dir, (ford[k + 2] - b).normalized, (t - .5f)).normalized; else if (t < .5f && k > 0) dir = Vector3.Slerp(dir, (a - ford[k - 1]).normalized, (.5f - t)).normalized; return Vector3.Lerp(a, b, t);
        }
        public float WayLength { get { Way(0, out _); return len[^1]; } }
    }
}
