using UnityEngine;

namespace Prehistoric
{
    // You as Australopithecus: upright on two feet, 1.35 m tall, a good climber, not a fast runner. Standing you see over the grass, ducked it closes over you.
    // 1 unit = 10 cm. Its position is the ground between its feet, or the limb it sits on.
    public sealed class Strider : MonoBehaviour, IWalker
    {
        public static Strider I { get; private set; } public Camera cam; public Upright body, shade; public bool Locked; public const float Tall = 12.5f, Low = 6.4f;
        public Camera Cam => cam; public Vector3 Eye => cam.transform.position; public Vector3 Up => Vector3.up; public Vector3 Fwd { get; private set; } = Vector3.forward; public Vector3 Look => cam.transform.forward; public Vector3 Feet => transform.position; public bool Grounded => !Tree; public bool Running { get; private set; } public float Speed { get; private set; } public float Stride { get; private set; } public float Claw => 0; public float Pitch { get; private set; } public Vector3 Vel => vel;
        public float Stamina = 1, Load, High = Tall; public bool Ducked { get; private set; } public System.Action Stepped; /// <summary>Up in a tree, or on the way.</summary>
        public bool Tree => perch >= 0; public int Perch => perch; public bool Climbing => climb >= 0; /* a hand is busy until then */ public float Busy; Upright.Act doing; float doT, doFor; int perch = -1; float climb = -1, climbFor, shake, dip, roll; bool upward; Vector3 vel, from, push; bool wasWet; public System.Action<bool> Waded;
        public float Shake { set => shake = Mathf.Max(shake, value); } public float Deep => River.I.Depth(transform.position);
        /// <summary>0..1: how much of you can be seen above the grass, by somebody at this place.</summary>
        public float Open(Vector3 from2) => Tree ? .5f : 1 - ValleyLand.I.Hidden(transform.position, Ducked ? 7 : 13.5f, from2);
        void Awake() => I = this; void Start() { if (body) body.Headless(); }
        public void Place(Vector3 p, Vector3 f) { perch = -1; climb = -1; transform.position = ValleyLand.On(p); vel = push = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Pose(1); }
        public void Aim(Vector3 at) { var d = at - Eye; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; } public void Pose2(Vector3 at, Vector3 look) { Place(at, look); Pitch = -Mathf.Asin(look.normalized.y) * Mathf.Rad2Deg; } public void Push(Vector3 v) => push += v;
        public void Do(Upright.Act a, float secs) { doing = a; doT = 0; doFor = secs; Busy = secs; } public bool Doing(Upright.Act a) => doing == a && doT < doFor; public float DoT => doFor > 0 ? doT / doFor : 1;
        public void Climb(int k) { if (Tree) return; perch = k; climb = 0; upward = true; from = transform.position; var p = ValleyLand.I.perches[k]; climbFor = (1.1f + (p.seat.y - p.foot.y) / 24) * (Chapters.ApeGift == 2 ? .65f : 1); Sfx.Play("climb_tree", .7f); }
        public void Down() { if (!Tree || Climbing) return; climb = 0; upward = false; Sfx.Play("climb_tree", .6f); } public void SitIn(int k) { perch = k; climb = -1; var p = ValleyLand.I.perches[k]; transform.position = p.seat; Fwd = p.look; Pitch = 8; Pose(1); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0 || !River.I) return; var L = ValleyLand.I; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -80, 78); doT += dt; Busy -= dt; Vector2 mv = Locked ? Vector2.zero : Pad.Move; Vector3 right = Vector3.Cross(Vector3.up, Fwd);
            if (Climbing)
            {   // to the trunk, up along it, and out on the limb
                climb += dt / climbFor; var p = L.perches[perch]; float k = upward ? climb : 1 - climb; Vector3 bark = p.foot + (p.trunk - p.foot) * .22f; bark.y = p.foot.y; Vector3 top = new Vector3(bark.x, p.seat.y - 2, bark.z); Vector3 a = upward ? from : p.foot, q = k < .18f ? Vector3.Lerp(a, bark, k / .18f) : k < .82f ? Vector3.Lerp(bark, top, Mathf.SmoothStep(0, 1, (k - .18f) / .64f)) : Vector3.Lerp(top, p.seat, Mathf.SmoothStep(0, 1, (k - .82f) / .18f)); transform.position = q; Stride += dt * 1.5f; Speed = 0; if (k < .8f) { Vector3 w = p.trunk - q; w.y = 0; Fwd = Vector3.Slerp(Fwd, w.normalized, dt * 5).normalized; } if (climb >= 1) { climb = -1; if (!upward) { perch = -1; transform.position = p.foot; } } Running = Ducked = false; Pose(dt); return;
            }
            if (Tree) { Speed = 0; vel = Vector3.zero; Running = false; Ducked = false; Stamina = Mathf.Min(1, Stamina + dt * .2f); Pose(dt); return; }
            Ducked = !Locked && Pad.Freeze; float deep = Deep, g = L.Grass(transform.position); Running = !Locked && !Ducked && Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.115f * (1 + Load * .5f) : mv.sqrMagnitude < .02f ? .2f : .10f)); bool busy = Busy > 0 && doing != Upright.Act.Throw && doing != Upright.Act.Swing;
            float sp = busy ? 0 : (Ducked ? 6.5f : Running ? 37 - 10 * Load : 14 - 2 * Load) * Mathf.Lerp(1, .5f, Mathf.Clamp01(deep / 4)) * (g > 5 ? .93f : 1) * (Stamina < .04f ? .85f : 1); Vector3 want = (Fwd * mv.y + right * (mv.x * .75f)) * sp; if (mv.y < 0) want *= .7f; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (Running ? 5 : 9))); push = Vector3.Lerp(push, Vector3.zero, 1 - Mathf.Exp(-dt * 4)); Vector3 was = transform.position, n = L.Keep(was + (vel + push) * dt, 1.9f); float y = ValleyLand.Y(n.x, n.z); n.y = Mathf.Lerp(was.y, y, 1 - Mathf.Exp(-dt * 16)); if (Mathf.Abs(n.y - y) > 2) n.y = y; transform.position = n; Vector3 real = (n - was) / dt; real.y = 0; Speed = Mathf.Min(real.magnitude, vel.magnitude + 1); if (Speed < vel.magnitude * .5f) vel = Vector3.Lerp(vel, real, .3f);
            float before = Stride; Stride += Speed * dt / Mathf.Lerp(11, 23, Mathf.InverseLerp(15, 30, Speed)); if (Mathf.Floor(Stride * 2) != Mathf.Floor(before * 2) && Speed > 1) Stepped?.Invoke(); bool wet = deep > .8f; if (wet != wasWet) { wasWet = wet; Waded?.Invoke(wet); } Pose(dt);
        }
        void Pose(float dt)
        {
            float ph = Stride * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 14), t = Time.time; bool climbing = Climbing; float want = climbing ? 11 : Tree ? 7.6f : doing is Upright.Act.Dig or Upright.Act.Drink && doT < doFor ? 8.6f : Ducked ? Low : Tall; High = Mathf.Lerp(High, want, 1 - Mathf.Exp(-dt * 7)); Vector3 rt = Vector3.Cross(Vector3.up, Fwd), eye = transform.position + Vector3.up * (High + Mathf.Abs(Mathf.Sin(ph)) * (Running ? .42f : .17f) * go + Mathf.Sin(t * 1.4f) * .03f) + Fwd * (Ducked ? 1.6f : climbing ? -.6f : 1.05f) + rt * (Mathf.Sin(ph) * .10f * go);
            roll = Mathf.Lerp(roll, Mathf.Sin(ph) * .5f * go - Vector3.Dot(vel, rt) * .05f, 1 - Mathf.Exp(-dt * 7)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.6f, q = t * 27; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 70 + (Running ? 7 : 0) - (Ducked ? 3 : 0), 1 - Mathf.Exp(-dt * 5));
            foreach (var b in new[] { body, shade }) if (b) { b.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(Fwd)); b.speed = Speed; b.stride = Stride; b.crouch = Mathf.MoveTowards(b.crouch, Ducked ? 1 : 0, dt * 5); b.sit = Mathf.MoveTowards(b.sit, Tree && !climbing ? 1 : 0, dt * 4); b.dangle = true; bool d = doT < doFor; b.act = climbing ? Upright.Act.Climb : d ? doing : Load > 0 ? Upright.Act.Carry : Upright.Act.None; b.actT = DoT; }
        }
    }
}
