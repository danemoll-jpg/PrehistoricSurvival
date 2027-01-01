using UnityEngine;

namespace Prehistoric
{
    // A whale that is not you: your mother, the family, your mate, your calf; Titan (Basilosaurus) builds on it. Swims freely in all directions, goes round rocks, comes up to breathe.
    public class SeaKin : MonoBehaviour
    {
        public Animal body; public float size = 1, middle = 6; public float open; protected Vector3 dir = Vector3.forward, vel; protected float roll, breath = 30; Transform head, tail; Renderer[] rs; bool shown = true, flying; Vector3 goal; float want; bool go; protected Vector3? face; public bool Flying => flying; public Vector3 Way => vel; public float Speed => vel.magnitude; public Vector3 Dir => dir;
        public Vector3 Middle => transform.position + transform.up * (middle * size); public Vector3 HeadAt => head ? head.position + dir * (nose * size) : Middle; public Vector3 Mouth => HeadAt + dir * (4.5f * size); public Vector3 TailAt => tail ? tail.position : Middle - dir * 20 * size; public bool There => !go; float puff, ringT, leapWait; public bool noBreath; /// <summary>A fish, or a seal: the tail goes from side to side. `beat`: how far it gets with one stroke, at size 1. `nose`: from the head bone to the middle of the head.</summary>
        public bool fish; public float beat = 95, nose = 4; protected float turnRate = 70, low = 9;
        protected virtual void Awake() { rs = GetComponentsInChildren<Renderer>(); breath = Random.Range(12, 40f); }
        protected virtual void Start() { head = body.Bone("head"); tail = body.Bone("tail5"); }
        public void Show(bool b) { if (shown == b) return; shown = b; foreach (var r in rs) r.enabled = b; }
        public void Put(Vector3 p, Vector3 d) { dir = d.normalized; vel = Vector3.zero; go = flying = false; transform.rotation = Quaternion.LookRotation(dir); transform.position = p - transform.up * (middle * size); }
        public void Go(Vector3 to, float speed) { goal = to; want = speed; go = true; } public void Stay() => go = false; public float Agile { set => turnRate = value; } /// <summary>Turns towards this while it waits.</summary>
        public Vector3? Facing; /// <summary>Up and out of the water.</summary>
        public void Leap() { if (leapWait > 0 || flying) return; if (Fluke.I) { Vector3 q = Fluke.I.transform.position - (Middle + dir * 25 * size); q.y = 0; if (q.magnitude < 34 * size) { leapWait = .5f; return; } } /* never on top of you */ leapWait = 6; leaping = 2.2f; } float leaping;
        protected virtual void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0 || !River.I) return; float lv = River.I.level; Vector3 m = Middle, d = goal - m; float l = d.magnitude; leapWait -= dt; if (go && l < 6 + 4 * size) go = false; breath -= dt; Vector3 to = go ? d / Mathf.Max(l, .1f) : new Vector3(dir.x, dir.y * .3f, dir.z).normalized; if (Facing.HasValue) to = (Facing.Value - m).normalized; float sp = go ? want * Mathf.Clamp01(l / (24 * size) + .3f) : 2.5f;
            if (!noBreath && breath < 0) { float up = lv - 3.5f * size - m.y; to = new Vector3(to.x, Mathf.Clamp(up / 30, -.2f, .8f), to.z).normalized; sp = Mathf.Max(sp, 12); if (up < 2.5f * size) { breath = Random.Range(28, 55f); Blow(); } }
            if (leaping > 0) { leaping -= dt; to = (Vector3.ProjectOnPlane(dir, Vector3.up).normalized * .55f + Vector3.up).normalized; sp = 76; } Swim(to, sp, dt); body.jawOpen = Mathf.MoveTowards(body.jawOpen, open, dt * 5);
        }
        public void Blow() { puff = 0; var h = HeadAt; h.y = River.I.level + .5f; if (Spray.I) Spray.I.Puff(h, size); River.I.Ring(h, .8f); if (Fluke.I && (h - Fluke.I.Eye).sqrMagnitude < 300 * 300) Sfx.At("whale_breath", h, .7f, 200); }
        /// <summary>One frame of swimming: which way, how fast.</summary>
        protected void Swim(Vector3 to, float fast, float dt)
        {
            var R = River.I; float lv = R.level; Vector3 m = Middle; if (flying) { vel.y -= 80 * dt; m += vel * dt; if (vel.sqrMagnitude > 1) dir = Vector3.Slerp(dir, vel.normalized, 1 - Mathf.Exp(-dt * 3)).normalized; if (m.y < lv - 2 && vel.y < 0) { flying = false; leaping = 0; vel *= .6f; Vector3 s = m; s.y = lv; if (Spray.I) Spray.I.Crown(s, size * 1.2f); R.Ring(s, 2); Sfx.At("sea_crash", s, .9f, 300); } }
            else
            {
                if (SeaLand.I && leaping <= 0) to = SeaLand.I.Round(m, to, 5 * size, low * size); if (leaping <= 0 && m.y > lv - 4 * size && to.y > 0) to = new Vector3(to.x, Mathf.Min(to.y, (lv - 3.2f * size - m.y) * .1f), to.z).normalized; Vector3 was = dir; dir = Vector3.RotateTowards(dir, to, turnRate * Mathf.Deg2Rad * dt * (leaping > 0 ? 2 : 1), 0).normalized; float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(was, Vector3.up), Vector3.ProjectOnPlane(dir, Vector3.up), Vector3.up) / dt; roll = Mathf.Lerp(roll, Mathf.Clamp(-yaw * .5f, -40, 40), 1 - Mathf.Exp(-dt * 2)); body.turn = Mathf.Lerp(body.turn, Mathf.Clamp(yaw / 40, -2, 2), .1f);
                vel = Vector3.Lerp(vel, dir * fast, 1 - Mathf.Exp(-dt * (fast > vel.magnitude ? 1.7f : 1.1f))); m += vel * dt; float bed = R.Bed(m.x, m.z) + 5 * size; if (m.y < bed) m.y = Mathf.Lerp(m.y, bed, 1 - Mathf.Exp(-dt * 6)); if (leaping > 0 && m.y > lv - 1 && vel.y > 20) { flying = true; vel = vel.normalized * Mathf.Max(vel.magnitude, 66); Vector3 s = m; s.y = lv; if (Spray.I) Spray.I.Crown(s, size * .7f); Sfx.At("sea_leap", s, .8f, 260); } else if (m.y > lv - 1.5f) m.y = lv - 1.5f;
                foreach (var o in All) if (o != this && o.shown && o.gameObject.activeInHierarchy) { Vector3 a = m - o.Middle; float need = 9 * (size + o.size); if (a.sqrMagnitude < need * need && a.sqrMagnitude > .01f) m += a.normalized * ((need - a.magnitude) * dt * 1.2f); }
            }
            var P = Fluke.I; if (P && shown) { Vector3 b = m - dir * (20 * size), a = m + dir * (14 * size), ab = b - a, q = P.transform.position - a; Vector3 off = q - ab * Mathf.Clamp01(Vector3.Dot(q, ab) / ab.sqrMagnitude); float need = 7f * size + 2, g = off.magnitude; if (g < need && g > .01f) P.Push(off / g * ((need - g) * 22 * dt)); }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, roll), 1 - Mathf.Exp(-dt * 6)); transform.position = m - transform.up * (middle * size); float v = vel.magnitude; body.airborne = true; body.speed = 0; body.strideLength = 5 * size; body.swim = flying ? .3f : Mathf.Clamp01(v / 60 + .14f); body.stride += dt * (.16f + v / (fish ? beat * size : 44 * Mathf.Sqrt(size))); if (fish) { body.swim = 0; body.wriggle = 3 + 4.5f * Mathf.Clamp01(v / 60); body.speed = 10 * size; } if (!flying && m.y > lv - 5 * size && v > 5 && (ringT -= dt) < 0) { ringT = .5f; R.Ring(HeadAt, v > 20 ? 1 : .5f); }
        }
        static readonly System.Collections.Generic.List<SeaKin> All = new System.Collections.Generic.List<SeaKin>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
    }
}
