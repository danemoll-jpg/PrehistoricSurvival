using UnityEngine;

namespace Prehistoric
{
    // You as Dorudon, a true whale: five metres long, no way back to the land. Fast, with a swing in every turn; straight up with a run and you leave the water altogether.
    // 1 unit = 10 cm. Its position is the point between its eyes; the body trails behind.
    [DefaultExecutionOrder(-20)]
    public sealed class Fluke : MonoBehaviour
    {
        public static Fluke I { get; private set; } public Camera cam; public Animal body; public bool Locked; public float cruise = 31, sprint = 78, tail = 1, lungs = 1, size = .6f; /// <summary>A giant: how fast it can turn while it cruises, in degrees a second (0: as fast as you look); how much water it needs; where its eyes sit, and its mouth seen from there.</summary>
        public float heavy, draught = 7, slow = 44; public Vector3 seat = WhaleSnout.Seat; public Vector2 mouth = new Vector2(8.5f, 1.4f); Vector2 left; public float shut; public float gape = 1; /// <summary>A shark: it does not breathe air, does not float up, and its tail goes from side to side. It leaves the water only when it goes up faster than `up`.</summary>
        public bool shark; public float up = 45;
        public Vector3 Eye => cam.transform.position; public Vector3 Fwd { get; private set; } = Vector3.forward; public float Pitch { get; private set; } public Vector3 Vel => vel; public float Speed => vel.magnitude; public bool Under { get; private set; } = true; /// <summary>Out of the water altogether.</summary>
        public bool Flying { get; private set; } public bool Top { get; private set; } public bool Quiet { get; private set; } public bool Running { get; private set; } public float Stamina = 1; public float Strike { get; private set; } public float Stride { get; private set; } public float Open { get; private set; } public float High { get; private set; } public float Roll => roll;
        public System.Action Lunged, Snapped, Leapt; public System.Action<float> Landed; public System.Action<bool> Surfaced; Vector3 vel; float wait, roll, shake; int mask; bool wasUnder = true; const float R = 2.4f; public bool Gape;
        public float Shake { set => shake = Mathf.Max(shake, value); } public Vector3 Look => Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward; public Vector3 Mouth => Eye + Look * (mouth.x * size) - Vector3.up * (mouth.y * size); public Vector3 Body => transform.position - Look * (18 * size); public float Depth => River.I.level - River.I.Bed(transform.position.x, transform.position.z);
        /// <summary>0..1: how far the noise of your tail carries.</summary>
        public float Notice => Strike > 0 ? .9f : Quiet || Speed < 5 ? .04f : Running ? 1 : Speed < 14 ? .16f : .42f;
        void Awake() { I = this; mask = ~(1 << 2); }
        public void Place(Vector3 p, Vector3 f) { float b = River.I.Bed(p.x, p.z); p.y = Mathf.Clamp(p.y, b + 5, River.I.level + .45f); transform.position = p; vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Strike = 0; Flying = false; Pose(1); wasUnder = Under; }
        public void Aim(Vector3 at) { var d = (at - Eye).normalized; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg; }
        public void Push(Vector3 v) => vel += v; public void EndStrike() => Strike = 0; public void Kick(Vector3 v) { vel = v; }
        void Update()
        {
            float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0 || !River.I) return; var look = Locked ? Vector2.zero : Pad.Look; if (heavy > 0) { left = Vector2.ClampMagnitude(left + look, 9); float m = Mathf.Lerp(heavy, heavy * .56f, Mathf.InverseLerp(cruise, sprint, Speed)) * all; look = Vector2.ClampMagnitude(left * (1 - Mathf.Exp(-all * 7)), m); left -= look; } Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -86, 80); bool jump = !Locked && Pad.Jump;
            for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) { Step(all / n, jump); jump = false; } Pose(all);
        }
        void Step(float dt, bool jump)
        {
            var V = River.I; Vector2 mv = Locked ? Vector2.zero : Pad.Move; Vector3 p = transform.position, right = Vector3.Cross(Vector3.up, Fwd), f = Look; float lv = V.level; wait -= dt; Quiet = !Locked && !Flying && Pad.Freeze; Running = !Locked && !Flying && !Quiet && Pad.Run && mv.y > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.105f : Quiet || mv.sqrMagnitude < .02f ? .26f : .17f));
            if (jump && wait <= 0 && Stamina > .06f && !Flying) { wait = .75f; Strike = .5f; Stamina -= .08f; vel = f * Mathf.Min(vel.magnitude + 34, sprint * tail + 22); Lunged?.Invoke(); } if (Strike > 0 && (Strike -= dt) <= 0) { Strike = 0; Snapped?.Invoke(); }
            if (Flying) { vel.y -= 80 * dt; High = Mathf.Max(High, p.y - lv); if (p.y < lv - .5f && vel.y < 0) { Flying = false; float hit = -vel.y; vel *= .72f; Landed?.Invoke(hit); } }
            else
            {
                float fast = Running ? sprint * tail * (Stamina < .06f ? .7f : 1) : Quiet ? 9 : cruise; if (shark && Quiet && mv.sqrMagnitude < .02f) fast = 0; Vector3 want = shark && heavy > 0 && !Quiet && !Locked && mv.sqrMagnitude < .02f ? f * (cruise * .3f) /* it never stops */ : mv.y >= 0 ? f * (mv.y * fast) : f * (mv.y * 9); want += right * (mv.x * (Quiet ? 5 : 15)); bool near = !shark && p.y > lv - 2.2f; Top = near && vel.y < 13 && !(f.y < -.22f && mv.y > .1f); float sp = vel.magnitude;
                if (Strike <= 0) { if (sp > 6 && mv.y > .1f) vel = Vector3.Lerp(vel, f * sp + right * (mv.x * 12), 1 - Mathf.Exp(-dt * 2.6f)); vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (mv.sqrMagnitude < .02f ? .55f : want.magnitude > sp ? 1.5f : .9f))); }
                if (shark) { float top = lv - 1.2f - 3.5f * size; if (p.y > lv + .7f && vel.y > 8) { Flying = true; High = 0; Leapt?.Invoke(); } else if (p.y > top && vel.y < up) { vel.y = Mathf.Min(vel.y, Mathf.Clamp((top - p.y) * 4, -30, 0)); } } else if (Top) { float s = lv + .45f; vel.y = Mathf.Lerp(vel.y, Mathf.Clamp((s - p.y) * 5, -10, 10), 1 - Mathf.Exp(-dt * 9)); } else if (p.y > lv + .7f && vel.y > 8) { Flying = true; High = 0; Leapt?.Invoke(); } else if (p.y > lv + .5f) vel.y -= 40 * dt; else if (mv.sqrMagnitude < .02f && !Quiet && sp < 6) vel.y += dt * 2.4f;
            }
            Slide(vel * dt); p = transform.position; float bed = V.Bed(p.x, p.z) + 3 + (heavy > 0 ? 7 : 3.5f) * size; if (p.y < bed) { p.y = Mathf.Lerp(p.y, bed, 1 - Mathf.Exp(-dt * 14)); if (vel.y < 0) vel.y *= .4f; if (p.y < bed - 3) p.y = bed - 3; } if (V.level - V.Bed(p.x, p.z) < draught) { Vector3 o = V.Deeper(p, 14); vel += o * (60 * dt); p += o * (6 * dt); }
            Vector2 lo = V.lo, hi = V.hi; if (p.x < lo.x) { p.x = lo.x; vel.x = Mathf.Max(0, vel.x); } if (p.x > hi.x) { p.x = hi.x; vel.x = Mathf.Min(0, vel.x); } if (p.z < lo.y) { p.z = lo.y; vel.z = Mathf.Max(0, vel.z); } if (p.z > hi.y) { p.z = hi.y; vel.z = Mathf.Min(0, vel.z); } transform.position = p; Stride += dt * (.18f + Speed / slow);
        }
        void Slide(Vector3 step)
        {
            for (int i = 0; i < 3 && step.sqrMagnitude > 1e-9f; i++) { float l = step.magnitude; Vector3 d = step / l; if (!Physics.SphereCast(transform.position, R, d, out var h, l + .06f, mask, QueryTriggerInteraction.Ignore)) { transform.position += step; return; } float go = Mathf.Max(0, h.distance - .05f); transform.position += d * go; step = Vector3.ProjectOnPlane(step - d * go, h.normal); vel = Vector3.ProjectOnPlane(vel, h.normal) + h.normal * .5f; }
        }
        void Pose(float dt)
        {
            float ph = Stride * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 30), t = Time.time, lv = River.I.level; Vector3 rt = Vector3.Cross(Vector3.up, Fwd), eye = transform.position + Quaternion.LookRotation(Look) * (shark ? Vector3.right : Vector3.up) * (Mathf.Sin(ph) * .45f * go * (Flying ? 0 : 1)); if (!Flying && Top) eye.y = transform.position.y + Mathf.Sin(t * 1.1f) * .12f; float gap = eye.y - lv; if (Mathf.Abs(gap) < .2f) eye.y = lv + (gap > 0 || Top ? .2f : -.2f);
            Under = eye.y < lv; if (Under != wasUnder) { wasUnder = Under; Surfaced?.Invoke(!Under); } float side = Vector3.Dot(vel, rt); roll = Mathf.Lerp(roll, Mathf.Clamp(side * .55f, -28, 28), 1 - Mathf.Exp(-dt * 3)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.4f, q = t * 27; Open = Mathf.MoveTowards(Open, Gape || Strike > .10f ? 1 : 0, dt * 7);
            var look = Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2 + (shark ? 0 : Mathf.Sin(ph - .6f) * .5f * go), (shark ? Mathf.Sin(ph - .6f) * .6f * go : 0) + (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s); cam.transform.SetPositionAndRotation(eye, look); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76 + 10 * Mathf.Clamp01((Speed - 34) / 50) + (Strike > 0 ? 6 : 0) - (Quiet ? 4 : 0), 1 - Mathf.Exp(-dt * 4));
            if (body)
            {
                body.transform.localScale = Vector3.one * size; var want = Quaternion.LookRotation(Look) * Quaternion.Euler(0, 0, roll); body.transform.rotation = Quaternion.Slerp(body.transform.rotation, want, 1 - Mathf.Exp(-dt * 5)); body.transform.position = eye - body.transform.rotation * (seat * size); body.airborne = true; body.swim = Mathf.Clamp01(Speed / 60 + .12f); body.speed = 0; body.stride = Stride; body.strideLength = 5 * size; body.jawOpen = Mathf.Lerp(shut, gape, Open); body.lookAt = null; body.crouch = 0; if (shark) { body.swim = 0; body.wriggle = 3 + 4.5f * Mathf.Clamp01(Speed / (sprint * .8f)); body.speed = 10 * size; }
            }
        }
    }
}
