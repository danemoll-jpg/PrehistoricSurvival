using UnityEngine;

namespace Prehistoric
{
    // You as Ambulocetus: three metres long, in the water like a crocodile, only the eyes out; a lunge that carries you up the bank; on land slow and heavy.
    // 1 unit = 10 cm. Its position is the point between its eyes; the body trails behind.
    public sealed class Lurker : MonoBehaviour
    {
        public static Lurker I { get; private set; } public Camera cam; public Animal body; public bool Locked; public float swim = 13, burst = 27, walk = 7.5f, run = 14, heavy, lungs = 1; public const float Tall = 7.2f, Flat_ = 3.2f;
        public Vector3 Eye => cam.transform.position; public Vector3 Fwd { get; private set; } = Vector3.forward; public float Pitch { get; private set; } public Vector3 Vel => vel; public float Speed => vel.magnitude; public bool Wet { get; private set; } = true; public bool Under { get; private set; } public bool Top { get; private set; } public bool Frozen { get; private set; } public bool Running { get; private set; } public float Stamina = 1; public float Strike { get; private set; } public float Stride { get; private set; }
        /// <summary>1 while the mouth is wide open.</summary>
        public float Open { get; private set; } public bool Gape; /// <summary>Something alive is in the mouth: you can only pull it backwards. Side: which way it tears.</summary>
        public bool Holding; public float Tug, Load; public System.Action Stepped, Lunged, Snapped; public System.Action<bool> Dipped, Surfaced; Vector3 vel; float wait, roll, shake, floor; int mask; bool wasUnder; const float R = 1.5f;
        public float Shake { set => shake = Mathf.Max(shake, value); } public Vector3 Look => Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward; public Vector3 Mouth => Eye + Look * 5.2f - Vector3.up * 1.5f; public float Depth => River.I.level - River.I.Bed(transform.position.x, transform.position.z); public Vector3 Body => transform.position - Fwd * 10 - Vector3.up * 3;
        /// <summary>0..1: how much of your movement the water carries to another hunter.</summary>
        public float Notice => Strike > 0 ? 1 : Frozen ? .03f /* at the edge of the bank too */ : !Wet ? .15f : Speed < 2 ? .12f : Running ? 1 : Speed < 7 ? .16f : .36f;
        /// <summary>0..1: how much an animal on the bank sees of you.</summary>
        public float Seen => Strike > 0 ? 1 : !Wet ? Speed < 1 ? .6f : 1 : Under ? Running ? .35f : Speed < 16 ? .05f : .2f : Frozen || Speed < 1.5f ? .045f : Speed < 6 ? .16f : Running ? 1 : .42f;
        void Awake() { I = this; mask = ~(1 << 2); }
        public void Place(Vector3 p, Vector3 f) { var V = River.I; float bed = V.Bed(p.x, p.z); Wet = V.level - bed > 2.9f; p.y = Wet ? Mathf.Max(bed + Flat_, Mathf.Min(p.y, V.level + .45f)) : bed + Tall; transform.position = p; vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Strike = 0; wasUnder = p.y < V.level; Pose(1); }
        public void Aim(Vector3 at) { var d = (at - Eye).normalized; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg; }
        public void Push(Vector3 v) => vel += v; public void EndStrike() => Strike = 0;
        void Update()
        {
            float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0 || !River.I) return; var look = Locked ? Vector2.zero : Pad.Look; if (Holding) look *= .35f; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -75, 75); bool jump = !Locked && !Holding && Pad.Jump;
            for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) { Step(all / n, jump); jump = false; } Pose(all);
        }
        void Step(float dt, bool jump)
        {
            var V = River.I; Vector2 mv = Locked ? Vector2.zero : Pad.Move; Frozen = !Locked && !Holding && Pad.Freeze; if (Frozen) mv = Vector2.zero; Vector3 p = transform.position, right = Vector3.Cross(Vector3.up, Fwd), f = Look; float bed = V.Bed(p.x, p.z), deep = V.level - bed; bool wet = deep > (Wet ? 2.5f : 3.0f); if (wet != Wet) { Wet = wet; if (vel.magnitude > 4) Dipped?.Invoke(wet); } wait -= dt;
            Running = !Locked && !Holding && Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? Wet ? -.10f : -.14f : mv.sqrMagnitude < .02f ? .24f : .13f)); float surf = V.level + (Frozen ? .26f : .5f);
            if (jump && wait <= 0 && Stamina > .1f) { wait = 1.0f; Strike = .62f; Stamina -= .14f; Vector3 a = f; if (Wet && !Under || !Wet) a.y = Mathf.Clamp(a.y, -.25f, .30f); a = (a.normalized + Vector3.up * (Wet && !Under ? .10f : .02f)).normalized; vel = a * (Wet ? 49 : 30); Lunged?.Invoke(); }
            if (Strike > 0)
            { Strike -= dt; vel *= 1 - dt * (deep < 1 ? 1.6f : .9f); if (p.y > V.level + .8f && p.y > bed + 5) vel.y -= 46 * dt; if (Strike <= 0) { Strike = 0; Snapped?.Invoke(); } }
            else if (Holding)
            {   // it tears to one side; you hold against it and drag it backwards
                float pull = Mathf.Max(0, -mv.y); Vector3 want = -Fwd * (pull * Mathf.Lerp(9.5f, 6f, Load)) + right * (Tug * 2.4f) + Fwd * .8f; if (Wet && !Under && deep > 5) want.y = -pull * 4; else if (Under) want.y = -1.5f; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 4)); }
            else if (Wet)
            {
                Vector3 want = (f * mv.y + right * (mv.x * .6f)) * ((Running ? burst : swim) * (1 - Load * .3f)); bool near = p.y > V.level - 1.6f; Top = near && !(f.y < -.42f && mv.y > .1f); if (Top) want.y = Mathf.Clamp((surf - p.y) * 5, -9, 9); else if (Frozen) want = Vector3.down * (4 + heavy * 5); else if (mv.sqrMagnitude < .02f) want.y = .3f; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (Frozen ? 3.2f : want.sqrMagnitude > vel.sqrMagnitude ? 2.4f : 1.7f)));
            }
            else
            { Top = false; Vector3 n = V.Normal(p), want = Vector3.ProjectOnPlane(Fwd * mv.y + right * (mv.x * .6f), n) * ((Running ? run : walk) * (Stamina < .05f ? .8f : 1) * (1 - Load * .25f)); if (p.y > bed + Tall + 1.5f) vel.y -= 46 * dt; else vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 6)); }
            Slide(vel * dt); p = transform.position; bed = V.Bed(p.x, p.z); deep = V.level - bed; if (p.y > surf && Wet && Strike <= 0) p.y = Mathf.MoveTowards(p.y, surf, dt * 16); float low = bed + (Strike > 0 ? 3.0f : deep > 2.5f ? Flat_ : Frozen ? 3.6f : Holding ? 4.6f : Tall); floor = Mathf.Lerp(floor, low, 1 - Mathf.Exp(-dt * 7)); if (Mathf.Abs(floor - low) > 6) floor = low; if (Wet || Strike > 0) { if (p.y < low) { p.y = Mathf.Lerp(p.y, low, 1 - Mathf.Exp(-dt * 16)); if (vel.y < 0) vel.y *= .3f; } } else if (p.y < low + 1.5f) p.y = Mathf.Lerp(p.y, floor, 1 - Mathf.Exp(-dt * 10));
            if (p.y < bed + 1) p.y = bed + 1; p.x = Mathf.Clamp(p.x, V.lo.x, V.hi.x); p.z = Mathf.Clamp(p.z, V.lo.y, V.hi.y); transform.position = p; float before = Stride; Stride += Speed * dt / (Wet ? 14 : Running ? 11 : 7); if (!Wet && Mathf.Floor(Stride * 2) != Mathf.Floor(before * 2)) Stepped?.Invoke();
        }
        void Slide(Vector3 step)
        {
            for (int i = 0; i < 3 && step.sqrMagnitude > 1e-9f; i++) { float l = step.magnitude; Vector3 d = step / l; if (!Physics.SphereCast(transform.position, R, d, out var h, l + .06f, mask, QueryTriggerInteraction.Ignore)) { transform.position += step; return; } float go = Mathf.Max(0, h.distance - .05f); transform.position += d * go; step = Vector3.ProjectOnPlane(step - d * go, h.normal); vel = Vector3.ProjectOnPlane(vel, h.normal); }
        }
        void Pose(float dt)
        {
            float ph = Stride * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 12), t = Time.time, lv = River.I.level; Vector3 rt = Vector3.Cross(Vector3.up, Fwd), eye = transform.position + Vector3.up * (Mathf.Sin(t * 1.3f) * (Wet ? .05f : .03f) + (Wet ? Under ? Mathf.Sin(ph) * .35f * go : 0 : Mathf.Abs(Mathf.Sin(ph)) * .35f * go)) + rt * (Wet ? 0 : Mathf.Sin(ph) * .30f * go); float gap = eye.y - lv; if (Wet && Mathf.Abs(gap) < .2f) eye.y = lv + (gap > 0 || Top ? .2f : -.2f);
            Under = eye.y < lv; if (Under != wasUnder) { wasUnder = Under; Surfaced?.Invoke(!Under); } roll = Mathf.Lerp(roll, Mathf.Sin(ph) * (Wet ? .3f : 1.6f) * go - Vector3.Dot(vel, rt) * .15f - Tug * (Holding ? 7 : 0), 1 - Mathf.Exp(-dt * 6)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.4f + (Holding ? .8f : 0), q = t * 27; Open = Mathf.MoveTowards(Open, Gape || Strike > .10f ? 1 : Load > 0 || Holding ? .34f : 0, dt * (Strike > 0 || !Gape ? 8 : 4));
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch - Open * (Holding ? 0 : 3) + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76 + (Running ? 7 : 0) + (Strike > 0 ? 12 : 0) - (Frozen ? 5 : 0), 1 - Mathf.Exp(-dt * 6));
            if (body)
            {
                var V = River.I; Vector3 at = transform.position - Fwd * 10.4f; float bed = V.Bed(at.x, at.z); bool floats = Wet && transform.position.y - 7.2f > bed - 2; Vector3 up = Wet ? Vector3.up : V.Normal(at); at.y = Wet ? Mathf.Max(transform.position.y - 7.2f, bed - 3.6f) : bed; body.transform.SetPositionAndRotation(at, Quaternion.Slerp(body.transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(Fwd, up).normalized, up) * Quaternion.Euler(Under ? Pitch * .7f : 0, 0, 0), 1 - Mathf.Exp(-dt * 7)));
                body.airborne = Wet || Strike > 0; body.swim = Wet ? Mathf.Clamp01(Speed / 14 + .1f) : 0; body.speed = Wet ? 0 : Speed; body.stride = Stride; body.strideLength = Running && !Wet ? 13 : 8; body.jawOpen = Open; body.lookAt = Eye + Look * 40; body.crouch = 0;
            }
        }
    }
}
