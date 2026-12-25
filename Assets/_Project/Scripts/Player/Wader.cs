using UnityEngine;

namespace Prehistoric
{
    // Moves the way Indohyus probably did: on thin quick legs over land, and with bones so heavy that in the water it does not float up but walks along the bottom.
    // 1 unit = 10 cm; the eye is 34 cm above the feet. Its position is the ground between its feet.
    public sealed class Wader : MonoBehaviour, IWalker
    {
        public static Wader I { get; private set; } public Camera cam; public Animal body; public float walk = 10, run = 31, leg = 1, breath = 1; public bool Locked;
        public Camera Cam => cam; public Vector3 Eye => cam.transform.position; public Vector3 Up { get; private set; } = Vector3.up; public Vector3 Fwd { get; private set; } = Vector3.forward; public Vector3 Feet => transform.position; public bool Grounded { get; private set; } = true; public bool Running { get; private set; } public float Speed { get; private set; } public float Stride { get; private set; } public float Claw { get; private set; } public Vector3 Vel => vel; public float Pitch { get; private set; }
        public float Stamina = 1; public bool Frozen { get; private set; } /// <summary>In water over its head, whether walking on the bottom or paddling.</summary>
        public bool Wet { get; private set; } public bool Under { get; private set; } public bool Top { get; private set; } /// <summary>1 at a push off the bottom or a dive, then falling to 0.</summary>
        public float Kick { get; private set; } public System.Action Stepped, Jumped, Landed; public System.Action<bool> Dipped, Surfaced; public const float High = 3.4f, Over = 3.1f; const float R = .85f; Vector3 vel; float wait, dip, roll, shake, high = High, kickY; int mask; bool wasUnder; float lift;
        public float Shake { set => shake = Mathf.Max(shake, value); } Vector3 Centre => transform.position + Vector3.up * (R + .15f); public float Depth => River.I.level - transform.position.y;
        /// <summary>0..1: how easy to see and hear on land, and how much the water carries of you.</summary>
        public float Notice => Frozen && Speed < 1.5f ? .05f : Speed < 1 ? Wet && Top ? .35f : .18f : Running ? 1 : Wet ? Top ? .62f : .34f : .45f;
        void Awake() { I = this; mask = ~(1 << 2); }
        public void Place(Vector3 p, Vector3 f) { transform.position = p; vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Grounded = true; Wet = Depth > Over; wasUnder = false; Pose(1); }
        public void Aim(Vector3 at) { var d = at - Eye; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
        public void Push(Vector3 v) => vel += v;
        void Update()
        {
            float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0 || !River.I) return; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -80, 80); wait -= all; bool jump = !Locked && Pad.Jump;
            for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) { Step(all / n, jump); jump = false; } Pose(all);
        }
        void Step(float dt, bool jump)
        {
            Vector2 mv = Locked ? Vector2.zero : Pad.Move; Frozen = !Locked && Pad.Freeze; if (Frozen) mv = Vector2.zero; Vector3 right = Vector3.Cross(Vector3.up, Fwd); float deep = Depth; bool wet = deep > (Wet ? Over - .15f : Over); if (wet != Wet) { Wet = wet; if (vel.magnitude > 5) Dipped?.Invoke(wet); } Kick = Mathf.MoveTowards(Kick, 0, dt * 2);
            Running = !Locked && Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.105f * breath : mv.sqrMagnitude < .02f ? .22f : .12f)); bool was = Grounded; Grounded = Physics.SphereCast(Centre + Vector3.up * .4f, R * .8f, Vector3.down, out var g, .4f + R * .2f + .15f + (was ? Wet ? .9f : .4f : .08f), mask, QueryTriggerInteraction.Ignore) && vel.y < 2.5f; if (Grounded && !was) { dip = Wet ? 0 : Mathf.Clamp(-vel.y / 30, 0, 1); Landed?.Invoke(); }
            if (!Wet)
            {
                Top = false; Claw = 0; float sp = (Running ? run * leg : walk) * (Stamina < .05f ? .8f : 1) * Mathf.Lerp(1, .55f, Mathf.Clamp01(deep / Over)); Vector3 want = (Fwd * mv.y + right * (mv.x * .8f)) * sp;
                if (Grounded)
                {
                    Vector3 n = g.normal; float steep = Mathf.InverseLerp(.5f, .35f, n.y); Up = Vector3.Slerp(Up, n, 1 - Mathf.Exp(-dt * 10)); Vector3 al = Vector3.ProjectOnPlane(want, n); if (al.sqrMagnitude > 1e-4f) al = al.normalized * want.magnitude; al += Vector3.ProjectOnPlane(Vector3.down, n) * (steep * 14); vel = Vector3.Lerp(vel, al, 1 - Mathf.Exp(-dt * (Running ? 6 : 10)));
                    if (jump && wait <= 0) { wait = .4f; vel += Vector3.up * (23 * Mathf.Sqrt(leg)) + Fwd * 5; Grounded = false; Stamina = Mathf.Max(0, Stamina - .08f); Jumped?.Invoke(); }
                }
                else { vel = new Vector3(Mathf.Lerp(vel.x, want.x, dt * 1.6f), Mathf.Max(vel.y - 62 * dt, -60), Mathf.Lerp(vel.z, want.z, dt * 1.6f)); Up = Vector3.Slerp(Up, Vector3.up, dt * 4); }
            }
            else
            {
                Vector3 f = Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward, want; float air = River.I.level + .28f - High; /* the feet when the eyes are just out of the water */ lift = Grounded ? 0 : lift + dt; Top = lift > .45f && transform.position.y > air - .9f; /* with ground under its hooves it walks on, down and under */ Up = Vector3.Slerp(Up, Vector3.up, dt * 4); bool rise = f.y > .34f && mv.y > .1f; float acc = 3.2f;
                if (Frozen) want = Grounded ? Vector3.zero : Vector3.down * 7;
                else if (Top && !(f.y < -.45f && mv.y > .1f)) { want = (Fwd * mv.y + right * (mv.x * .7f)) * (Running ? 11 : 7.5f); want.y = Mathf.Clamp((air - transform.position.y) * 6, -6, 6); }
                else if (Grounded && !rise) { want = Vector3.ProjectOnPlane(Fwd * mv.y + right * (mv.x * .8f), g.normal) * (Running ? 19 : 10.5f); acc = 5; Up = Vector3.Slerp(Up, g.normal, dt * 6); }
                else { want = (f * mv.y + right * (mv.x * .6f)) * (Running ? 12.5f : 9); if (rise) want.y = Mathf.Max(want.y, 6.5f); else want.y -= mv.sqrMagnitude < .02f ? 9 : f.y < .1f ? 8 : 3; }
                if (Kick > .25f) acc = 1; if (jump && wait <= 0 && Stamina > .08f) { wait = .8f; Stamina -= .08f; Kick = 1; vel = Top ? Fwd * 7 + Vector3.down * 17 : f * 8 + Vector3.up * (Grounded ? 17 : 11); Grounded = false; Jumped?.Invoke(); }
                vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * acc)); if (transform.position.y > air && vel.y > 0) vel.y = 0; Claw = !Grounded && (mv.sqrMagnitude > .02f || Top) ? Mathf.Repeat(Claw + dt * (Running ? 1.5f : .95f), 1) + 1e-4f : 0; if (Claw > 1) Claw -= 1;
            }
            Slide(vel * dt); if (Grounded && Physics.SphereCast(Centre + Vector3.up * .4f, R * .8f, Vector3.down, out g, 1.6f, mask, QueryTriggerInteraction.Ignore)) { float y = Centre.y + .4f - g.distance - R * .8f, now = transform.position.y; if (Mathf.Abs(y - now) < .9f) transform.position += Vector3.up * ((y - now) * (1 - Mathf.Exp(-dt * 22))); }
            var p = transform.position; float bed = River.I.Bed(p.x, p.z); if (p.y < bed - 1) { p.y = bed + .3f; vel.y = 0; } p.x = Mathf.Clamp(p.x, River.I.lo.x, River.I.hi.x); p.z = Mathf.Clamp(p.z, River.I.lo.y, River.I.hi.y); transform.position = p; Speed = Wet ? vel.magnitude : new Vector2(vel.x, vel.z).magnitude; float before = Stride; if (Grounded) Stride += Speed * dt / (Running && !Wet ? 9 : 4.6f); if (Mathf.Floor(Stride * 2) != Mathf.Floor(before * 2)) Stepped?.Invoke();
        }
        void Slide(Vector3 step)
        {
            for (int i = 0; i < 3 && step.sqrMagnitude > 1e-9f; i++)
            {
                float l = step.magnitude; Vector3 d = step / l; if (!Physics.SphereCast(Centre, R * .88f, d, out var h, l + .06f, mask, QueryTriggerInteraction.Ignore)) { transform.position += step; return; } float go = Mathf.Max(0, h.distance - .05f); transform.position += d * go; Vector3 n = h.normal; if (Grounded && n.y < .35f) n = new Vector3(n.x, Mathf.Max(0, n.y * .4f), n.z).normalized; step = Vector3.ProjectOnPlane(step - d * go, n); if (h.normal.y < .35f || !Grounded) vel = Vector3.ProjectOnPlane(vel, n);
            }
        }
        void Pose(float dt)
        {
            float ph = Stride * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 12) * (Grounded ? 1 : 0), t = Time.time, lv = River.I.level; Vector3 rt = Vector3.Cross(Vector3.up, Fwd); dip = Mathf.MoveTowards(dip, 0, dt * 3); high = Mathf.Lerp(high, Frozen && !Top ? High * .62f : High, 1 - Mathf.Exp(-dt * 6));
            Vector3 c = Centre, eye = transform.position + Vector3.up * (high - dip * .7f + Mathf.Abs(Mathf.Sin(ph)) * (Running && !Wet ? .30f : .10f) * go + Mathf.Sin(t * 1.4f) * .025f) + Fwd * .85f + rt * (Mathf.Sin(ph) * .06f * go); float gap = eye.y - lv; if (Mathf.Abs(gap) < .16f) eye.y = lv + (gap > 0 || Top ? .16f : -.16f); if (Physics.SphereCast(c, .3f, (eye - c).normalized, out var h, (eye - c).magnitude, mask, QueryTriggerInteraction.Ignore)) eye = c + (eye - c).normalized * h.distance;
            Under = eye.y < lv; if (Under != wasUnder) { wasUnder = Under; Surfaced?.Invoke(!Under); } roll = Mathf.Lerp(roll, Mathf.Sin(ph) * .6f * go - Vector3.Dot(vel, rt) * (Wet ? .3f : .06f), 1 - Mathf.Exp(-dt * 7)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.4f, q = t * 27;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + dip * 5 + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76 + (Running ? 8 : 0) - (Frozen ? 4 : 0), 1 - Mathf.Exp(-dt * 5));
            if (body) { body.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(Fwd, Up).normalized, Up)); body.speed = Speed; body.stride = Stride; body.strideLength = Running && !Wet ? 7.5f : 2.6f; body.airborne = !Grounded; body.crouch = Frozen ? 1 : 0; }
        }
    }
}
