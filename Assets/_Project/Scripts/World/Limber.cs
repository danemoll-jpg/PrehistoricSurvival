using UnityEngine;

namespace Prehistoric
{
    // A long thin branch that gives way under weight: a chain of pieces, each a little lower than the one before. It creaks before it breaks, and grows no weaker by being used.
    public sealed class Limber : MonoBehaviour
    {
        public Transform[] seg; /* from the trunk outwards, each inside the one before; z runs along it */ public float[] len; public float hold = 1; /* 1 = bends to its limit under one grown ape at the tip */ public bool weak; /* one that can break */
        public float Strain { get; private set; } public bool Broken { get; private set; } public System.Action<Limber> Creak, Snap; public float Bend => bend; public float Total { get { float s = 0; foreach (var l in len) s += l; return s; } }
        Quaternion[] rest; float load, bend, vel, over, creakWait, fall; int breakAt; bool still;
        void Awake() { rest = new Quaternion[seg.Length]; for (int i = 0; i < seg.Length; i++) rest[i] = seg[i].localRotation; }
        /// <summary>Weight on it this frame, 1 = one grown ape, at a point of the branch.</summary>
        public void Load(Vector3 p, float w) => load += w * Mathf.Pow(Along(p, out _), 1.6f);
        /// <summary>0 at the trunk .. 1 at the tip, and the nearest point of its middle line.</summary>
        public float Along(Vector3 p, out Vector3 q)
        {
            float best = 1e9f, at = 0, s = 0, T = Total; q = seg[0].position; int n = Broken ? breakAt : seg.Length; for (int i = 0; i < n; i++) { Vector3 a = seg[i].position, d = seg[i].forward; float t = Mathf.Clamp(Vector3.Dot(p - a, d), 0, len[i]); float e = (a + d * t - p).sqrMagnitude; if (e < best) { best = e; at = (s + t) / T; q = a + d * t; } s += len[i]; } return at;
        }
        /// <summary>The point of its middle line at a share of its length.</summary>
        public Vector3 At(float u) { float s = Mathf.Clamp01(u) * Total; for (int i = 0; i < seg.Length; i++) { if (s <= len[i] || i == seg.Length - 1) return seg[i].position + seg[i].forward * s; s -= len[i]; } return seg[0].position; }
        public Transform Piece(Vector3 p) { float best = 1e9f; Transform o = seg[0]; for (int i = 0; i < (Broken ? breakAt : seg.Length); i++) { Vector3 a = seg[i].position, d = seg[i].forward; float t = Mathf.Clamp(Vector3.Dot(p - a, d), 0, len[i]), e = (a + d * t - p).sqrMagnitude; if (e < best) { best = e; o = seg[i]; } } return o; }
        public Vector3 Tip => seg[^1].position + seg[^1].forward * len[^1];
        public void Mend() { Broken = false; over = bend = vel = fall = 0; Set(); foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true; }
        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f); if (dt <= 0) return; float want = load / hold; vel += ((want - bend) * 34 - vel * 5.2f) * dt; bend += vel * dt; bend = Mathf.Clamp(bend, -.25f, 1.7f); Strain = weak && !Broken ? Mathf.Clamp01(want / 1.0f) : 0;
            if (weak && !Broken && load > .02f) { creakWait -= dt; if (Strain > .55f && creakWait <= 0) { creakWait = Mathf.Lerp(1.1f, .4f, Strain); Creak?.Invoke(this); } over = Mathf.Max(0, over + (Strain > .8f ? dt : -dt * .6f)); if (over > 2.6f) { Broken = true; breakAt = Mathf.Max(1, seg.Length / 2); foreach (var c in seg[breakAt].GetComponentsInChildren<Collider>()) c.enabled = false; Snap?.Invoke(this); } }
            if (Broken) fall = Mathf.MoveTowards(fall, 1, dt * 1.6f); bool rest_ = load <= 0 && Mathf.Abs(bend) < .002f && Mathf.Abs(vel) < .01f && !Broken; load = 0; if (rest_ && still) return; still = rest_; Set();
        }
        void Set()
        {   // more and more towards the thin end, always downwards whatever way the branch runs
            for (int i = 0; i < seg.Length; i++) { float t = (i + 1f) / seg.Length, a = bend * 26 * t * t; if (Broken && i == breakAt) a += 74 * fall * fall; var par = seg[i].parent.rotation * rest[i]; Vector3 ax = Vector3.Cross(Vector3.up, par * Vector3.forward); seg[i].rotation = Quaternion.AngleAxis(a, ax.sqrMagnitude > 1e-4f ? ax.normalized : par * Vector3.right) * par; }
        }
    }
}
