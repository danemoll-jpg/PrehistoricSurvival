using UnityEngine;

namespace Prehistoric
{
    // The river mouth of the Ambulocetus chapter: where animals come down to drink, reed beds to vanish in, banks to rest on, trees in the way, and the open sea. The water and its bed are in River.cs.
    public sealed class MouthLand : MonoBehaviour
    {
        [System.Serializable] public struct Drink { public Vector3 at, inland; /* the waterline, and the way they come from */ public int pool; }
        public static MouthLand I { get; private set; } public Drink[] drinks; public Vector4[] reeds; public Vector3[] rests, hard; /* hard: x, z, radius */ public Vector3 mateAt, gap, open;
        void Awake() => I = this; void OnEnable() => I = this;
        /// <summary>0..1: how well the reeds at this place hide you.</summary>
        public float Cover(Vector3 p) { float b = 0; foreach (var c in reeds) { float d = new Vector2(p.x - c.x, p.z - c.z).magnitude; b = Mathf.Max(b, Mathf.Clamp01((c.w + 2 - d) / 3)); } return b; }
        /// <summary>How far it is to water deep enough for a big hunter.</summary>
        public static float Shore(Vector3 p, float need = 4.5f, float far = 34) => StreamLand.Shore(p, need, far);
        public int RestNear(Vector3 p, float r = 15) { for (int i = 0; i < rests.Length; i++) if (new Vector2(p.x - rests[i].x, p.z - rests[i].z).magnitude < r) return i; return -1; }
        /// <summary>Turns a direction so that it leads round the trunks.</summary>
        public Vector3 Round(Vector3 me, Vector3 g, float wide)
        { Vector3 push = Vector3.zero; foreach (var o in hard) { Vector3 q = new Vector3(me.x - o.x, 0, me.z - o.y); float r = o.z + wide, d = q.magnitude; if (d > r + 9 || d < .01f) continue; float f = Mathf.Clamp01((r + 8 - d) / 8); if (Vector3.Dot(-q, g) > -1) { Vector3 s = Vector3.Cross(Vector3.up, q / d); if (Vector3.Dot(s, g) < 0) s = -s; push += s * (f * 1.3f) + q / d * (f * (d < r ? 1.3f : .3f)); } } g += push; g.y = 0; return g.sqrMagnitude > 1e-4f ? g.normalized : Vector3.forward; }
    }
}
