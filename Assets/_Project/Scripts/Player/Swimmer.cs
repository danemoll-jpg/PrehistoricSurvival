using UnityEngine;

namespace Prehistoric
{
    // Moves the way Tiktaalik did: swims by its tail, pushes itself along the bottom, and heaves itself over land on its front fins.
    // 1 unit = 10 cm; the animal is a young one, 90 cm long. Its position is the middle of its shoulders.
    public sealed class Swimmer : MonoBehaviour
    {
        public static Swimmer I { get; private set; }
        public Camera cam; public Fish body; public float swim = 9.5f, burst = 21, land = 3.3f, strength; /* 0..1, grown by eating */
        public Vector3 Fwd { get; private set; } = Vector3.forward; public float Pitch { get; private set; } public Vector3 Vel => vel; public float Speed => vel.magnitude; public bool OnLand { get; private set; } public bool Under { get; private set; } public bool Bottom { get; private set; } public bool Still { get; private set; } public bool Running { get; private set; }
        public float Stamina = 1; public bool Locked; public Vector3 Eye => cam.transform.position; public float Stroke => stroke; public float Bite { get; private set; } public float Heave { get; private set; } public Vector3 GroundUp { get; private set; } = Vector3.up; public float Dart { get; private set; }
        public System.Action Stepped, Splashed, Darted; public System.Action<bool> Surfaced; const float R = .62f; Vector3 vel; float stroke, shake, roll, dartWait, high; int mask; bool wasUnder;
        public float Shake { set => shake = Mathf.Max(shake, value); }
        /// <summary>0..1: how strongly the water carries your movement to a hunter. Lying still on the bottom, almost nothing.</summary>
        public float Notice => OnLand ? 0 : Still && Dart <= 0 && new Vector2(vel.x, vel.z).magnitude < 2.2f ? (Bottom ? .02f : Pad.Freeze ? .05f : .16f) : Dart > 0 || Running ? 1 : Mathf.Lerp(.2f, .55f, Speed / swim);
        void Awake() { I = this; mask = ~(1 << 2); }
        public void Place(Vector3 p, Vector3 f) { transform.position = p; vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Dart = 0; wasUnder = true; Pose(1); }
        public void Aim(Vector3 at) { var d = at - Eye; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
        public void Snap() { Bite = 1; if (!OnLand) vel += cam.transform.forward * 9; }
        public void Push(Vector3 v) => vel += v;

        void Update()
        {
            // a slow frame is lived through in small steps, so nobody walks slower on a slower machine while the skin dries at full speed
            float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0) return; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -80, 80);
            for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) Step(all / n); Pose(all);
        }
        void Step(float dt)
        {
            var V = River.I; Vector2 mv = Locked ? Vector2.zero : Pad.Move; Still = !Locked && Pad.Freeze || mv.sqrMagnitude < .02f && vel.magnitude < 1.5f; if (Pad.Freeze && !Locked) mv = Vector2.zero;
            Vector3 p = transform.position, right = Vector3.Cross(Vector3.up, Fwd); float bed = V.Bed(p.x, p.z); if (Physics.Raycast(p + Vector3.up * .4f, Vector3.down, out var g, 40, mask, QueryTriggerInteraction.Ignore)) { bed = g.point.y; GroundUp = Vector3.Slerp(GroundUp, g.normal, 1 - Mathf.Exp(-dt * 6)); } float depth = V.level - bed; bool was = OnLand; OnLand = OnLand ? depth < 1.25f : depth < .95f; if (was != OnLand && vel.magnitude > 2) Splashed?.Invoke();
            Running = Pad.Run && !Locked && mv.sqrMagnitude > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? (OnLand ? -.13f : -.11f) : Still ? .24f : .13f)); dartWait -= dt; Dart -= dt; Bite = Mathf.MoveTowards(Bite, 0, dt * 2.4f);
            if (!OnLand)
            {
                Vector3 f = Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward, want = (f * mv.y + right * (mv.x * .6f)) * (Running ? burst * Mathf.Lerp(.9f, 1.08f, strength) : swim); float surf = V.level - .20f; // floats with its eyes just out of the water
                if (!Locked && Pad.Jump && dartWait <= 0 && Stamina > .12f) { dartWait = .7f; Dart = .4f; Stamina -= .15f; vel = f * 25; Darted?.Invoke(); }
                bool top = p.y > V.level - 1.15f; if (Still && Pad.Freeze) want.y = -7; else if (top && f.y > -.42f) { want.y = (surf - p.y) * 5; } else if (mv.sqrMagnitude < .02f) want.y = -.25f; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (Dart > 0 ? .6f : want.sqrMagnitude > vel.sqrMagnitude ? 2.6f : 1.9f))); Slide(vel * dt); p = transform.position; if (p.y > surf) { p.y = surf; vel.y = Mathf.Min(vel.y, 0); }
                bed = Ground(p, bed); if (p.y < bed + R) { p.y = Mathf.Lerp(p.y, bed + R, 1 - Mathf.Exp(-dt * 20)); if (vel.y < 0) vel.y *= .5f; } transform.position = p; Bottom = p.y < bed + R + .5f; stroke += Speed * dt / 7; Heave = 0;
            }
            else
            {   // one heave of the shoulders after another: strong at the push, almost still between
                Bottom = true; Vector3 f = Vector3.ProjectOnPlane(Fwd * mv.y + right * (mv.x * .7f), GroundUp); float pace = land * Mathf.Lerp(.85f, 1.65f, strength) * (Running ? 1.55f : 1), before = stroke; if (mv.sqrMagnitude > .02f) stroke += dt * (Running ? 1.55f : 1.1f) * Mathf.Lerp(.9f, 1.15f, strength) * mv.magnitude; else stroke = Mathf.MoveTowards(stroke, Mathf.Round(stroke * 2) / 2, dt * .6f); if (Mathf.Floor(stroke * 2) != Mathf.Floor(before * 2)) Stepped?.Invoke();
                float w = Mathf.Repeat(stroke * 2, 1); Heave = mv.sqrMagnitude > .02f ? Mathf.Sin(Mathf.Clamp01(w * 1.7f) * Mathf.PI) : Mathf.MoveTowards(Heave, 0, dt * 3); Vector3 want = f * (pace * (.25f + 1.45f * Heave)); if (!Locked && Pad.Jump && dartWait <= 0 && Stamina > .2f) { dartWait = 1.1f; Stamina -= .22f; vel = Vector3.ProjectOnPlane(Fwd, GroundUp) * (9 + 4 * strength); Stepped?.Invoke(); Darted?.Invoke(); }
                float slope = Vector3.Dot(GroundUp, Vector3.up); if (slope < .72f) want += Vector3.ProjectOnPlane(Vector3.down, GroundUp) * 9; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 7)); vel.y = Mathf.Min(vel.y, 2); Slide(Vector3.ProjectOnPlane(vel, GroundUp) * dt); p = transform.position; bed = Ground(p, bed); p.y = Mathf.Lerp(p.y, bed + R, 1 - Mathf.Exp(-dt * 16)); if (p.y < bed + R * .6f) p.y = bed + R * .6f; transform.position = p;
            }
            // the ends of the world: thick growth on both sides
            p = transform.position; p.x = Mathf.Clamp(p.x, V.lo.x, V.hi.x); p.z = Mathf.Clamp(p.z, V.lo.y, V.hi.y); transform.position = p;
        }
        float Ground(Vector3 p, float d) => Physics.SphereCast(p + Vector3.up * .5f, .25f, Vector3.down, out var h, 40, mask, QueryTriggerInteraction.Ignore) ? h.point.y : d;
        void Slide(Vector3 step)
        {
            for (int i = 0; i < 3 && step.sqrMagnitude > 1e-8f; i++)
            {
                float l = step.magnitude; Vector3 d = step / l; if (!Physics.SphereCast(transform.position, R * .85f, d, out var h, l + .06f, mask, QueryTriggerInteraction.Ignore)) { transform.position += step; return; }
                float go = Mathf.Max(0, h.distance - .05f); transform.position += d * go; step = Vector3.ProjectOnPlane(step - d * go, h.normal); if (!OnLand) vel = Vector3.ProjectOnPlane(vel, h.normal) + h.normal * .05f; else if (h.normal.y < .5f) vel = Vector3.ProjectOnPlane(vel, h.normal);
            }
        }
        void Pose(float dt)
        {
            float ph = stroke * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 12), t = Time.time; Vector3 rt = Vector3.Cross(Vector3.up, Fwd), eye; if (OnLand) high = Mathf.Lerp(high, 1, 1 - Mathf.Exp(-dt * 3)); else high = Mathf.Lerp(high, 0, 1 - Mathf.Exp(-dt * 4));
            float side = OnLand ? Mathf.Sin(ph) : Mathf.Sin(ph) * go; eye = transform.position + Vector3.up * (.5f + high * (.34f + .30f * Heave) + (OnLand ? 0 : Mathf.Sin(t * 1.3f) * .05f)) + Fwd * (.45f + Heave * high * .25f) + rt * (side * (OnLand ? .10f : .16f));
            Under = !OnLand && eye.y < River.I.level + .02f; float gap = eye.y - River.I.level; if (!OnLand && Mathf.Abs(gap) < .14f) eye.y = River.I.level + (gap > 0 ? .14f : -.14f); if (wasUnder != Under) { wasUnder = Under; Surfaced?.Invoke(!Under); }
            Vector3 from = transform.position; if (Physics.SphereCast(from, .16f, (eye - from).normalized, out var h, (eye - from).magnitude, mask, QueryTriggerInteraction.Ignore)) eye = from + (eye - from).normalized * h.distance;
            roll = Mathf.Lerp(roll, OnLand ? -side * 3.2f * Mathf.Clamp01(Speed) : -Vector3.Dot(vel, rt) * .35f + side * 1.6f, 1 - Mathf.Exp(-dt * 6)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.4f, q = t * 27; float nod = OnLand ? -Heave * 3.5f + 1 : 0, sway = side * (OnLand ? 1.4f : 1.9f), jaw = Mathf.Sin(Bite * Mathf.PI) * 5;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + nod - jaw + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, sway + (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76 + (Running || Dart > 0 ? 9 : 0) - (Still ? 3 : 0) + jaw, 1 - Mathf.Exp(-dt * 5));
            if (body) { var up = OnLand ? GroundUp : Vector3.up; body.transform.SetPositionAndRotation(transform.position - up * .1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(Fwd, up).normalized, up) * Quaternion.Euler(OnLand ? 0 : Pitch * .6f, 0, 0)); body.speed = OnLand ? 1 : Speed; }
        }
    }
}
