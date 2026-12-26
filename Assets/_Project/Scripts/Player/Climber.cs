using UnityEngine;

namespace Prehistoric
{
    // Moves the way a small tree-living mammal does: the feet hold on to any bark, so limbs, trunks and roots are all ground. "Up" is the surface's own up.
    // 1 unit = 10 cm. The eye is 7 cm above the feet.
    public class Climber : MonoBehaviour, IWalker
    {
        public static Climber I { get; private set; }
        public float walk = 9f, run = 27f, gravity = 72f, jumpUp = 21f, jumpOut = 27f;
        public Camera cam; public Animal body; public Camera Cam => cam; public Vector3 Feet => transform.position; public float Claw => 0;
        public Vector3 Up { get; protected set; } = Vector3.up; public Vector3 Fwd { get; protected set; } = Vector3.forward; public float Pitch { get; private set; }
        public Vector3 Vel { get; private set; } public bool Grounded { get; protected set; } = true; public bool Frozen { get; private set; } public bool Running { get; private set; } public float Speed { get; protected set; }
        public float Stamina = 1; public float leg = 1, breath = 1, quiet = 1; public bool grip; /* traits, see Chapter.cs */ public Vector3 Eye => cam.transform.position; public float Stride => stride; public bool Locked; public string Ground { get; protected set; } = "bark";
        public System.Action<float> Landed; public System.Action Jumped; public System.Action<float> Stepped;
        protected float S = 1; /* how big the animal is; the numbers below are for the first one */ protected float R => .30f * S; protected Transform on; /* what it stands on */ protected int mask; protected Vector3 smoothUp = Vector3.up, vel; protected float air, dip, grabWait; float bob, stride, eyeH = 1, roll, shake; protected Vector3 lastSafe;
        public float Shake { set => shake = Mathf.Max(shake, value); }
        // 0..1: how easy to see and hear
        public float Notice => quiet * NoticeRaw; float NoticeRaw => Frozen && Speed < .5f ? .12f : Speed < 1 ? .35f : Running ? 1f : .6f;

        protected virtual void Awake() { I = this; mask = ~(1 << 2); smoothUp = Up; }
        public void Place(Vector3 p, Vector3 fwd) { transform.position = p; vel = Vector3.zero; Up = smoothUp = Vector3.up; Fwd = Vector3.ProjectOnPlane(fwd, Up).normalized; Pitch = 0; Grounded = true; Snap(3); lastSafe = transform.position; Pose(1); }
        public void Aim(Vector3 at) { var d = at - Eye; Fwd = Vector3.ProjectOnPlane(d, smoothUp).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(Vector3.Dot(d.normalized, smoothUp), -1, 1)) * Mathf.Rad2Deg; }
        bool Cast(Vector3 o, Vector3 d, float l, out RaycastHit h) => Physics.SphereCast(o, R * .55f, d, out h, l, mask, QueryTriggerInteraction.Ignore);

        void Snap(float reach) { if (Cast(transform.position + Up * (1.2f * S), -Up, (reach + 1.2f) * S, out var h)) { transform.position = h.point; Up = h.normal; on = h.collider.transform; } }

        protected virtual void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f); if (dt <= 0) return;
            var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, smoothUp) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -82, 82);
            Vector2 mv = Locked ? Vector2.zero : Pad.Move; Frozen = !Locked && Pad.Freeze && Grounded; if (Frozen) mv = Vector2.zero;
            Running = Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f && Grounded; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.085f * breath : Frozen || mv == Vector2.zero ? .22f : .12f));
            if (Grounded)
            {
                Vector3 f = Vector3.ProjectOnPlane(Fwd, Up).normalized, r = Vector3.Cross(Up, f); float steep = Mathf.Clamp01(Up.y * .5f + .5f); Vector3 want = (f * mv.y + r * mv.x) * (Running ? run : walk) * Mathf.Lerp(grip ? .92f : .62f, 1, steep);
                vel = Vector3.MoveTowards(vel, want, (want.sqrMagnitude > vel.sqrMagnitude ? 95 : 130) * dt); vel = Vector3.ProjectOnPlane(vel, Up); Speed = vel.magnitude;
                if (!Locked && Pad.Jump && !Frozen) { Leap(mv); }
                else { float left = Speed * dt; int n = Mathf.Clamp(Mathf.CeilToInt(left / (.22f * S)), 1, 8); for (int i = 0; i < n && Grounded; i++) Crawl(dt / n); }
            }
            else Fly(dt);
            // the camera's up follows the bark slowly, so small bumps never shake the view
            smoothUp = Vector3.Slerp(smoothUp, Up, 1 - Mathf.Exp(-dt * (Grounded ? 6.5f : 3f))).normalized; Fwd = Vector3.ProjectOnPlane(Fwd, smoothUp); if (Fwd.sqrMagnitude < 1e-3f) Fwd = Vector3.ProjectOnPlane(cam.transform.up, smoothUp); Fwd = Fwd.normalized;
            Vel = vel; Pose(dt);
            if (transform.position.y < -60) Place(lastSafe, Fwd);
        }

        protected virtual void Crawl(float dt)
        {
            Vector3 p = transform.position, step = vel * dt; float len = step.magnitude; Vector3 dir = len > 1e-5f ? step / len : Fwd, body = p + Up * (R + .12f * S);
            if (len > 1e-5f && Physics.SphereCast(body, R * .7f, dir, out var w, len + R * .8f, mask, QueryTriggerInteraction.Ignore) && Vector3.Dot(w.normal, dir) < -.2f)
            {   // something in front: climb on to it when it is steep, else it is only a bump
                float turn = Vector3.Angle(Up, w.normal); if (turn > 38) { var q = Quaternion.FromToRotation(Up, w.normal); q = Quaternion.Slerp(Quaternion.identity, q, Mathf.Min(1, 26 * dt * 6 / Mathf.Max(turn, 1) * 9)); Turn(q); step = Vector3.ProjectOnPlane(vel, Up) * dt; }
            }
            Vector3 np = p + step;
            if (Cast(np + Up * (Tall * S), -Up, (Tall + .9f) * S, out var h) && Vector3.Angle(Up, h.normal) < 80) { Settle(h, dt); return; }
            // over an edge: reach round and hold the far side
            for (int i = 1; i <= 3; i++) if (Cast(np - Up * (.35f * S * i) + dir * (.35f * S), -dir, 1.6f * S, out h)) { var q = Quaternion.FromToRotation(Up, h.normal); Turn(q); transform.position = h.point; on = h.collider.transform; Ground = Name(h); return; }
            if (Cast(p + Up * (Tall * S), -Up, (Tall + 1.4f) * S, out h)) { Settle(h, dt); vel *= .5f; return; }
            Grounded = false; air = 0;
        }
        void Settle(RaycastHit h, float dt)
        {
            Vector3 n = h.normal; int c = 1; Vector3 a = Fwd * (.55f * S), b = Vector3.Cross(Up, Fwd) * (.5f * S); // the average of the bark under all four feet
            foreach (var o in new[] { a, -a, b, -b }) if (Physics.Raycast(h.point + o + Up * (.8f * S), -Up, out var g, 1.7f * S, mask, QueryTriggerInteraction.Ignore) && Vector3.Dot(g.normal, Up) > .1f) { n += g.normal; c++; }
            n.Normalize(); var nu = Vector3.Slerp(Up, n, 1 - Mathf.Exp(-dt * 16)); Turn(Quaternion.FromToRotation(Up, nu)); transform.position = h.point; on = h.collider.transform; Ground = Name(h); if (Up.y > .7f) lastSafe = h.point;
        }
        protected static string Name(RaycastHit h) { var p = h.collider.transform.parent; return p != null && p.name == "Ground" ? "litter" : WorldInfo.I != null && WorldInfo.I.InDen(h.point) ? "nest" : "bark"; }
        protected void Turn(Quaternion q) { Up = (q * Up).normalized; vel = q * vel; Fwd = q * Fwd; }

        protected virtual void Leap(Vector2 mv)
        {
            Vector3 look = cam.transform.forward, up = Vector3.Slerp(Vector3.up, Up, .45f).normalized; float k = Mathf.Lerp(.55f, 1, mv.magnitude) * (Running ? 1.12f : 1) * Mathf.Lerp(.75f, 1, Stamina); Vector3 o = Vector3.Slerp(Vector3.ProjectOnPlane(look, Up), look, .5f).normalized;
            vel = o * jumpOut * leg * k + up * jumpUp * (.5f + .5f * leg) * (.7f + .3f * k) + Up * 4; Grounded = false; air = 0; grabWait = .12f; Stamina = Mathf.Max(0, Stamina - .10f); transform.position += Up * (.35f * S); Jumped?.Invoke();
        }
        protected virtual void Fly(float dt)
        {
            air += dt; grabWait -= dt; vel += Vector3.down * (gravity * dt); vel *= 1 - .22f * dt; if (vel.y < -88) vel.y = -88; // a small animal never falls very fast
            Up = Vector3.Slerp(Up, Vector3.up, 1 - Mathf.Exp(-dt * 2.2f)); var mv = Locked ? Vector2.zero : Pad.Move; vel += (Fwd * mv.y + Vector3.Cross(smoothUp, Fwd) * mv.x) * (13 * dt);
            Vector3 p = transform.position + Up * R; float len = vel.magnitude * dt; Speed = vel.magnitude;
            if (Physics.SphereCast(p - vel.normalized * .1f, grabWait > 0 ? R * .4f : R, vel.normalized, out var h, len + .15f * S, mask, QueryTriggerInteraction.Ignore) && (grabWait <= 0 || h.distance > .3f * S))
            {
                on = h.collider.transform; Catch(h.point, h.normal, Name(h)); return;
            }
            transform.position += vel * dt;
        }
        protected void Catch(Vector3 p, Vector3 n, string what) { float hit = Mathf.Max(0, -Vector3.Dot(vel, n)); transform.position = p; Turn(Quaternion.FromToRotation(Up, n)); vel = Vector3.ProjectOnPlane(vel, Up) * .35f; Grounded = true; Ground = what; dip = Mathf.Min(.42f, hit * .008f); Landed?.Invoke(hit); }

        protected virtual float Tall => 1; /* from how high the feet look for bark */ protected virtual float EyeAt => .72f; protected virtual float EyeFwd => .12f;
        void Pose(float dt)
        {
            float sp = Grounded ? Speed : 0; float before = stride; stride += sp * dt / ((Running ? 3.4f : 1.5f) * S); if (Mathf.Floor(stride * 2) != Mathf.Floor(before * 2)) Stepped?.Invoke(sp);
            bob = Mathf.Lerp(bob, Mathf.Clamp01(sp / 10), 1 - Mathf.Exp(-dt * 8)); dip = Mathf.MoveTowards(dip, 0, dt * 1.3f); float want = Frozen ? .64f : 1; float D(float v) => v * S; eyeH = Mathf.Lerp(eyeH, want, 1 - Mathf.Exp(-dt * 9));
            float ph = stride * Mathf.PI * 2; Vector3 rt = Vector3.Cross(smoothUp, Fwd); float amp = Running ? .055f : .026f;
            Vector3 eye = transform.position + smoothUp * D(eyeH * EyeAt - dip + Mathf.Sin(ph * (Running ? 1 : 2)) * amp * bob + Mathf.Sin(Time.time * 1.9f) * .006f) + rt * D(Mathf.Sin(ph) * amp * .5f * bob) + Fwd * D(EyeFwd);
            Vector3 from = transform.position + smoothUp * D(.42f); if (Physics.SphereCast(from, D(.1f), (eye - from).normalized, out var h, (eye - from).magnitude, mask, QueryTriggerInteraction.Ignore)) eye = from + (eye - from).normalized * h.distance;
            float side = Grounded ? Vector3.Dot(vel, rt) / run : 0; roll = Mathf.Lerp(roll, -side * 3.5f, 1 - Mathf.Exp(-dt * 6)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.4f, t = Time.time * 27;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd, smoothUp) * Quaternion.Euler(Pitch + (Mathf.PerlinNoise(t, 1) - .5f) * s * 2, (Mathf.PerlinNoise(2, t) - .5f) * s * 2, roll + (Mathf.PerlinNoise(t, 7) - .5f) * s));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 74 + (Running ? 7 : 0) - (Frozen ? 4 : 0), 1 - Mathf.Exp(-dt * 5));
            if (body) { body.transform.SetPositionAndRotation(transform.position - smoothUp * D(dip * .3f), Quaternion.LookRotation(Fwd, smoothUp)); body.speed = sp; body.airborne = !Grounded; body.stride = stride; body.crouch = Mathf.InverseLerp(1, .64f, eyeH); }
        }
    }
}
