using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>The cat, whether you are it or not: what the group watches for and throws stones at.</summary>
    public interface ICat { bool Here { get; } Vector3 At { get; } Vector3 Head { get; } float Speed { get; } float Tall { get; } void Struck(Vector3 from, bool you); }
    // Stones in the air: thrown by you or by the group, they fly in an arc and can hit the cat.
    public sealed class Stones : MonoBehaviour
    {
        public static Stones I { get; private set; } public Mesh mesh; public Material mat; public ICat cat; sealed class One { public Vector3 p, v; public Transform t; public bool you, live; public float rest; } readonly List<One> all = new List<One>(); public int Hits { get; private set; }
        void Awake() => I = this; public const float G = 98;
        /// <summary>The push that takes a stone from here to there in a flat arc.</summary>
        public static Vector3 Aim(Vector3 a, Vector3 b, float speed) { Vector3 d = b - a; float t = Mathf.Max(d.magnitude / speed, .12f); return d / t + Vector3.up * (G * t * .5f); }
        public void Throw(Vector3 from, Vector3 v, bool you)
        {
            One o = all.Find(x => !x.live && x.rest <= 0); if (o == null) { var g = new GameObject("Thrown stone"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat; o = new One { t = g.transform }; all.Add(o); }
            o.p = from; o.v = v; o.you = you; o.live = true; o.rest = 9; o.t.gameObject.SetActive(true); o.t.position = from; Sfx.At("stone_throw", from, .7f, 90, .1f);
        }
        void Update()
        {
            float dt = Time.deltaTime; foreach (var o in all)
            {
                if (!o.live) { if (o.rest > 0 && (o.rest -= dt) <= 0) o.t.gameObject.SetActive(false); continue; } Vector3 was = o.p; o.v += Vector3.down * (G * dt); o.p += o.v * dt; o.t.position = o.p; o.t.Rotate(400 * dt, 260 * dt, 0);
                if (cat != null && cat.Here) { Vector3 c = cat.At + Vector3.up * 5; Vector3 d = o.p - was; float k = Mathf.Clamp01(Vector3.Dot(c - was, d) / Mathf.Max(d.sqrMagnitude, 1e-4f)); if ((was + d * k - c).magnitude < (o.you ? 6.6f : 5)) { Hits++; Sfx.At("stone_body", c, 1, 160); o.live = false; o.rest = .1f; cat.Struck(was - d * 5, o.you); continue; } }
                float g = ValleyLand.Y(o.p.x, o.p.z); if (o.p.y < g + .3f) { o.p.y = g + .3f; o.t.position = o.p; o.live = false; o.rest = 8; if (River.I.Depth(o.p) > 1) { River.I.Ring(o.p, 1); Sfx.At("splash", o.p, .4f, 90); } else Sfx.At("stone_ground", o.p, .8f, 120, .12f); }
            }
        }
    }
}
