using UnityEngine;

namespace Prehistoric
{
    // A walking whale that is not you: swims with its back rolling up and down, floats with only its eyes out, walks on land. As your mother, the one you meet, or your calf it goes where it is told; Hunter builds on it.
    public class Cetus : MonoBehaviour
    {
        public Animal body; public float size = 1; protected Vector3 vel; protected float yaw; float swirl; Transform head; protected Renderer[] rs; bool shown = true; Vector3 goal; float want, depth = 99; bool go, set; public Vector3? lookAt; public float open; /* mouth 0..1 */
        /// <summary>How far under the surface the feet are when it floats with its eyes out.</summary>
        protected float Float => 7.0f * size; public Vector3 HeadAt => head ? head.position + transform.forward * (2.5f * size) : transform.position; public Vector3 Mouth => HeadAt + transform.forward * (3.2f * size) - Vector3.up * (.8f * size); public bool There => !go; float leap; /// <summary>Throws itself up the bank at something.</summary>
        public void Leap(Vector3 at) { leap = .7f; vel = Flat(at - Mouth).normalized * 46; go = false; Sfx.At("lunge_splash", transform.position, 1, 150); River.I.Ring(HeadAt, 1.6f); } public bool Leaping => leap > 0; public float Speed => vel.magnitude; public Vector3 Way => vel;
        protected virtual void Awake() { rs = GetComponentsInChildren<Renderer>(); }
        protected virtual void Start() { head = body.Bone("head"); if (!set) yaw = transform.eulerAngles.y; }
        protected void Show(bool b) { if (shown == b) return; shown = b; foreach (var r in rs) r.enabled = b; }
        public void Put(Vector3 p, float face) { p.y = Mathf.Max(River.I.Bed(p.x, p.z), Mathf.Min(p.y, River.I.level - Float)); transform.position = p; yaw = face; set = true; transform.rotation = Quaternion.Euler(0, yaw, 0); go = false; vel = Vector3.zero; }
        /// <summary>Goes to a place; under: how deep the back should be under the surface (99: at the top).</summary>
        public void Go(Vector3 to, float speed, float under = 99) { goal = to; want = speed; go = true; depth = under; }
        public void Stay(float under = 99) { go = false; depth = under; }
        protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        protected virtual void Update() { if (!River.I) return; if (leap > 0) { float q = Mathf.Min(Time.deltaTime, .06f); leap -= q; vel *= 1 - q * 1.5f; Step(vel, 0, River.I.level - Float + 1.5f, q, 240, true, vel.sqrMagnitude > 1 ? Flat(vel) : (Vector3?)null); return; } Vector3 d = Flat(goal - transform.position); if (go && d.magnitude < 3 * size + 1) go = false; float w = go ? want * Mathf.Clamp01(d.magnitude / (9 * size) + .25f) : 0; Step(go ? d.normalized : transform.forward, w, depth > 50 ? (float?)null : River.I.level - Float - depth, Mathf.Min(Time.deltaTime, .1f), want > 14 ? 130 : 75); body.lookAt = lookAt; }
        /// <summary>One frame of moving: direction, speed, height of the feet (null: at the surface).</summary>
        protected void Step(Vector3 d, float fast, float? feet, float dt, float turnRate, bool free = false, Vector3? face = null)
        {
            var R = River.I; if (dt <= 0) return; Vector3 me = transform.position; float deep = R.Depth(me), was = yaw; if (!free) { if (fast > 0) d = MouthLand.I ? MouthLand.I.Round(me, d, 3 * size) : d; float walk = deep < 5 * size ? Mathf.Lerp(.55f, 1, Mathf.InverseLerp(0, 5 * size, deep)) : 1; vel = Vector3.Lerp(vel, d * (fast * walk), 1 - Mathf.Exp(-dt * (fast > 16 ? 2.6f : 1.6f))); }
            Vector3 f = face ?? (vel.sqrMagnitude > 1 ? Flat(vel) : Quaternion.Euler(0, yaw, 0) * Vector3.forward); yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, dt * turnRate); if (!free && fast > 0 && face == null) vel = Vector3.Lerp(vel, Quaternion.Euler(0, yaw, 0) * Vector3.forward * vel.magnitude, 1 - Mathf.Exp(-dt * 3));
            me += Flat(vel) * dt; float bed = R.Bed(me.x, me.z), y = Mathf.Max(bed, feet ?? R.level - Float); me.y = Mathf.Lerp(me.y, y, 1 - Mathf.Exp(-dt * (free ? 8 : me.y < bed ? 12 : 2.2f))); if (me.y < bed - .4f) me.y = bed - .4f; transform.position = me; bool floats = me.y > bed + 1.6f * size;
            // two big bodies do not pass through each other
            var P = Lurker.I; if (P && size > .6f && shown && !free) { Vector3 a = HeadAt, b = me - transform.forward * (13 * size), ab = Flat(b - a), q0 = Flat(P.Eye - a); Vector3 off = q0 - ab * Mathf.Clamp01(Vector3.Dot(q0, ab) / Mathf.Max(ab.sqrMagnitude, 1)); float need = 6.2f * size, m = off.magnitude; if (m < need && Mathf.Abs(P.Eye.y - a.y) < 6 * size) P.Push((m > .1f ? off / m : -P.Fwd) * ((need - m) * 26 * dt)); }
            Vector3 up = floats ? Vector3.up : Vector3.Slerp(Vector3.up, R.Normal(me), .75f); Quaternion q = Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, up), up); if (floats && feet.HasValue) q *= Quaternion.Euler(Mathf.Clamp((me.y - y) * 3, -24, 24), 0, 0); transform.rotation = Quaternion.Slerp(transform.rotation, q, 1 - Mathf.Exp(-dt * 6));
            float sp = Flat(vel).magnitude; body.airborne = floats; body.swim = floats ? Mathf.Clamp01(sp / 14 + .12f) : 0; body.speed = floats ? 0 : sp; body.strideLength = (sp > 11 ? 13 : 8) * size; body.stride += floats ? dt * (.35f + sp / 19) : sp * dt / body.strideLength; body.turn = Mathf.Lerp(body.turn, Mathf.Clamp(Mathf.DeltaAngle(was, yaw) / dt / 60, -2, 2), .15f); body.jawOpen = Mathf.MoveTowards(body.jawOpen, open, dt * 5); if (sp > 4 && me.y > R.level - Float - 1.5f && deep > 2 && (swirl -= dt) < 0) { swirl = .5f; R.Ring(HeadAt, sp > 12 ? 1 : .45f); }
        }
    }
}
