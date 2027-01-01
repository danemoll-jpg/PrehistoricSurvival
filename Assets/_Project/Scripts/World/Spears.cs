using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Spears in the air, in the snow and in what they hit. They fly in an arc with the point ahead; they are never lost: what an animal carries away falls out again.
    public sealed class Spears : MonoBehaviour
    {
        public static Spears I { get; private set; } public Mesh mesh; public Material[] mats; public sealed class One { public Vector3 p, v, lp; public Quaternion lq; public Transform t, on; public bool mine, live, gone; public float age; } public readonly List<One> all = new List<One>(); public const float G = 62; public int Hits; public Vector3 Last { get; private set; } /* where the last one of yours came down */
        void Awake() => I = this; public static Vector3 Aim(Vector3 a, Vector3 b, float speed) { Vector3 d = b - a; float t = Mathf.Max(d.magnitude / speed, .1f); return d / t + Vector3.up * (G * t * .5f); }
        public One Throw(Vector3 from, Vector3 v, bool mine) { var o = Make(mine); o.p = from; o.v = v; o.live = true; o.t.SetPositionAndRotation(from, Quaternion.LookRotation(v)); Sfx.At("spear_throw", from, mine ? .9f : .7f, 120, .08f); return o; }
        One Make(bool mine) { var o = all.Find(x => x.gone); if (o == null) { var g = new GameObject("Spear"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = mats; g.AddComponent<SkyProbe>().up = 3; o = new One { t = g.transform }; all.Add(o); } o.gone = false; o.on = null; o.age = 0; o.mine = mine; o.live = false; o.t.gameObject.SetActive(true); return o; }
        /// <summary>One that stands in the ground here.</summary>
        public One Stand(Vector3 at, bool mine) { var o = Make(mine); o.p = ValleyLand.On(at) + Vector3.up * 5; o.t.SetPositionAndRotation(o.p, Quaternion.LookRotation(new Vector3(.18f, -1, .1f))); return o; }
        public void Clear() { foreach (var o in all) Off(o); } public void Off(One o) { o.gone = true; o.live = false; o.on = null; o.t.gameObject.SetActive(false); }
        /// <summary>The nearest one that can be picked up.</summary>
        public One Near(Vector3 p, float r) { One b = null; foreach (var o in all) { if (o.gone || o.live || o.on && o.age < 2) continue; Vector3 d = o.p - p; d.y = 0; if (d.magnitude < r) { r = d.magnitude; b = o; } } return b; }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; foreach (var o in all)
            {
                if (o.gone) continue; o.age += dt; if (o.on) { if (!o.on.gameObject.activeInHierarchy || o.age > 5) { Fall(o); continue; } o.t.SetPositionAndRotation(o.on.TransformPoint(o.lp), o.on.rotation * o.lq); o.p = o.t.position; continue; } if (!o.live) continue; Vector3 was = o.p; o.v += Vector3.down * (G * dt); o.p += o.v * dt; o.t.SetPositionAndRotation(o.p, Quaternion.LookRotation(o.v)); Marked hit = null; Vector3 at = o.p; Vector3 tip = o.v.normalized * 6; foreach (var m in Marked.All) if (m.Open && m.On(was + tip, o.p + tip, o.mine ? 1.4f : .6f, out at)) { hit = m; break; }
                if (hit) { o.live = false; o.age = 0; Hits++; Sfx.At(hit.soft ? "spear_ground" : "spear_hit", at, 1, 220, .08f); if (o.mine) Last = at; Vector3 dir = o.v.normalized; o.p = at - dir * 4.6f; o.t.position = o.p; if (hit.bone) { o.on = hit.bone; o.lp = o.on.InverseTransformPoint(o.p); o.lq = Quaternion.Inverse(o.on.rotation) * o.t.rotation; } else if (!hit.soft) Fall(o); hit.Hit?.Invoke(at, dir, o.mine); continue; }
                Vector3 q = o.p + tip; bool rock = ValleyLand.I.Open(q.x, q.z) < -1 || !Clear(q); if (rock || q.y < ValleyLand.Y(q.x, q.z)) { Sfx.At("spear_ground", o.p, .9f, 130, .1f); if (o.mine) Last = o.p; if (rock) { o.p = ValleyLand.On(o.p - tip * 1.6f); Fall(o); } else { o.live = false; o.p.y = Mathf.Max(o.p.y, ValleyLand.Y(o.p.x, o.p.z) + 2.5f); Vector3 d = o.v.normalized; d.y = Mathf.Min(d.y, -.45f); o.t.SetPositionAndRotation(o.p, Quaternion.LookRotation(d)); IceAir.I.Snow(q, 9); } }
            }
        }
        static bool Clear(Vector3 q) { foreach (var h in ValleyLand.I.hard) if (h.z > 5 && q.y < ValleyLand.Y(h.x, h.y) + h.z * .8f && new Vector2(h.x - q.x, h.y - q.z).magnitude < h.z * .7f) return false; return true; }
        void Fall(One o) { o.live = false; o.on = null; Vector3 p = ValleyLand.I.Keep(o.p, 2.5f); o.p = p + Vector3.up * .5f; Vector3 f = Vector3.ProjectOnPlane(o.t.forward, Vector3.up); o.t.SetPositionAndRotation(o.p, Quaternion.LookRotation(f.sqrMagnitude > .01f ? f : Vector3.forward)); }
    }
}
