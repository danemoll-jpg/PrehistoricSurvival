using UnityEngine;

namespace Prehistoric
{
    // What the open sea chapter knows about its sea: meadows of sea grass, rocks, where the family gathers in each of the three waters, and the way out.
    public sealed class SeaLand : MonoBehaviour
    {
        public static SeaLand I { get; private set; } public Vector4[] meadows, rocks; /* x y z r */ public Vector3[] pods, shoals; public Vector3 start, channel, mateAt, deep; public const float Ridge = 950, Edge = 2050;
        public static readonly string[] Names = { "The lagoon", "The outer bank", "The edge of the deep" };
        void Awake() => I = this;
        public static int WaterAt(Vector3 p) => p.z < Ridge + 30 ? 0 : p.z < Edge ? 1 : 2;
        /// <summary>0..1: how well a place hides you: down in the sea grass, or close against a rock.</summary>
        public float Cover(Vector3 p)
        {
            float c = 0; foreach (var m in meadows) { float d = new Vector2(p.x - m.x, p.z - m.z).magnitude; if (d < m.w) c = Mathf.Max(c, Mathf.Clamp01((m.w - d) / 8) * Mathf.InverseLerp(24, 14, p.y - River.I.Bed(p.x, p.z))); }
            foreach (var r in rocks) { float d = (p - new Vector3(r.x, r.y, r.z)).magnitude; if (d < r.w + 16) c = Mathf.Max(c, Mathf.InverseLerp(r.w + 16, r.w + 8, d) * .8f); } return c;
        }
        /// <summary>Is there a rock between two places?</summary>
        public bool Behind(Vector3 a, Vector3 b) { Vector3 d = b - a; float l = d.sqrMagnitude; foreach (var r in rocks) { Vector3 c = new Vector3(r.x, r.y, r.z); float t = Mathf.Clamp01(Vector3.Dot(c - a, d) / l); if ((a + d * t - c).sqrMagnitude < r.w * r.w * .7f) return true; } return false; }
        /// <summary>Bends a way round the rocks and away from the bottom.</summary>
        public Vector3 Round(Vector3 p, Vector3 d, float wide, float low)
        {
            Vector3 o = d; foreach (var r in rocks) { Vector3 c = new Vector3(r.x, r.y, r.z) - p; float need = r.w * 1.12f + wide, m = c.magnitude, on = Vector3.Dot(c, d); if (m > need + 90 || on < -need * .3f) continue; Vector3 off = d * on - c; float gap = off.magnitude; if (m < need) { o -= c / m * 1.6f; continue; } if (gap < need) o += (gap > .1f ? off / gap : Vector3.Cross(Vector3.up, d)) * ((1 - gap / need) * 1.5f * Mathf.Clamp01(1.3f - (m - need) / 90)); }
            var R = River.I; Vector3 a = p + d * (wide + 14); float room = Mathf.Min(p.y - R.Bed(p.x, p.z), a.y - R.Bed(a.x, a.z)); if (room < low) o += Vector3.up * Mathf.Clamp01((low - room) / low) * 1.4f; return o.normalized;
        }
    }
}
