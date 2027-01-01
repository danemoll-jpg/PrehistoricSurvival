using UnityEngine;

namespace Prehistoric
{
    // You as the oldest female of a mammoth herd: a slow sure walk, a charge that takes time to get going, tusks that sweep from side to side, and a trunk that takes hold of things. 1 unit is 10 cm.
    public sealed class Matriarch : MonoBehaviour, IWalker, ICat
    {
        public static Matriarch I { get; private set; } public Camera cam; public Animal body, shade; public bool Locked; public Camera Cam => cam; public Vector3 Eye => cam.transform.position; public Vector3 Up => Vector3.up; public Vector3 Fwd { get; private set; } = Vector3.forward; public Vector3 Look => cam.transform.forward; public Vector3 Feet => transform.position; public bool Grounded => true; public bool Running { get; private set; } public float Speed { get; private set; } public float Stride { get; private set; } public float Claw => 0; public float Pitch { get; private set; } public Vector3 Vel => vel;
        public bool Here => true; public Vector3 At => transform.position; public Vector3 Head => Eye - Vector3.up * 5; public float Tall => 28; public void Struck(Vector3 from, bool you) { }
        /* where the eyes are: ahead of the middle, and above the ground */ public const float Size = .93f, Reach = 22 * Size, High = 25.5f * Size; public float Stamina = 1, slow = 1; /* deep snow and wind */ public float Bow; float bow, shake, roll, swing = -1, swingWait, call = -1, side = 1; bool swept; Vector3 vel, push; public float Shake { set => shake = Mathf.Max(shake, value); }
        public bool Swinging => swing >= 0; public bool Calling => call >= 0; public System.Action Swept, Stepped; /// <summary>What the trunk reaches for.</summary>
        public Vector3? Grab; public float Tuck; /// <summary>How far the tusks are turned to the side just now, in degrees.</summary>
        public float Sweep => swing < 0 ? 0 : side * 30 * Mathf.Sin(Mathf.Clamp01(swing) * Mathf.PI * 2) * (1 - swing * .25f); public float Raised => call >= 0 ? Mathf.Sin(Mathf.Clamp01(call) * Mathf.PI) : 0;
        /// <summary>The place on the ground where the tusks reach it.</summary>
        public Vector3 Tusks => ValleyLand.On(At + Fwd * (Reach + 11)); static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        void Awake() => I = this;
        public void Place(Vector3 p, Vector3 f) { transform.position = ValleyLand.On(p); vel = push = Vector3.zero; swing = call = -1; Bow = bow = 0; Grab = null; Fwd = Flat(f).normalized; Pitch = 9; Pose(1); } public void Aim(Vector3 at) { var d = at - Eye; Fwd = Flat(d).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; } public void Push(Vector3 v) => push += v;
        /// <summary>Turns the eyes gently towards something.</summary>
        public void AimSoft(Vector3 at, float k) { Vector3 d = at - Eye, f = Flat(d); if (f.sqrMagnitude < .01f) return; Fwd = Vector3.Slerp(Fwd, f.normalized, Mathf.Clamp01(k)).normalized; Pitch = Mathf.Lerp(Pitch, -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg, Mathf.Clamp01(k)); }
        public bool Swing() { if (Swinging || swingWait > 0) return false; swing = 0; swept = false; side = -side; return true; } public bool Call() { if (Calling) return false; call = 0; Sfx.Play("mammoth_trumpet", .8f, .05f); return true; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0 || !River.I) return; var L = ValleyLand.I; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x * (Speed > 30 ? .6f : .85f), Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -55, 62); Vector2 mv = Locked ? Vector2.zero : Pad.Move; Vector3 right = Vector3.Cross(Vector3.up, Fwd); bow = Mathf.MoveTowards(bow, Bow, dt * .9f);
            if (swing >= 0) { swing += dt / .95f; if (!swept && swing > .3f) { swept = true; Swept?.Invoke(); } if (swing >= 1) { swing = -1; swingWait = .1f; } } else swingWait -= dt; if (call >= 0 && (call += dt / 1.9f) >= 1) call = -1;
            float deep = River.I.Depth(At); Running = !Locked && Pad.Run && mv.y > .3f && Stamina > .03f && !Grab.HasValue; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.13f : mv.sqrMagnitude < .02f ? .16f : .10f)); float v = (Running ? 46 : 16) * slow * Mathf.Lerp(1, .6f, Mathf.Clamp01(deep / 6)); Vector3 want = (Fwd * mv.y + right * (mv.x * .7f)) * v; if (mv.y < 0) want *= .7f; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (Running ? 1.5f : Speed > 20 ? 1.8f : 3.2f))); push = Vector3.Lerp(push, Vector3.zero, 1 - Mathf.Exp(-dt * 3.4f));
            Vector3 was = At, n = L.Keep(was + (vel + push) * dt, 8, 5), h = n + Fwd * 15, h2 = L.Keep(h, 4, 12); n += Flat(h2 - h); n = L.Keep(n, 7, 6); float y = ValleyLand.Y(n.x, n.z); n.y = Mathf.Lerp(was.y, y, 1 - Mathf.Exp(-dt * 9)); if (Mathf.Abs(n.y - y) > 4) n.y = y; transform.position = n;
            Vector3 real = Flat(At - was) / dt; Speed = Mathf.Min(real.magnitude, vel.magnitude + 1); if (Speed < vel.magnitude * .5f) vel = Vector3.Lerp(vel, real, .25f); float b = Stride; Stride += Speed * dt / Length; if (Mathf.Floor(Stride * 2) != Mathf.Floor(b * 2) && Speed > 1.5f) Stepped?.Invoke(); Pose(dt);
        }
        float Length => Mathf.Lerp(18, 29, Mathf.InverseLerp(20, 36, Speed));
        void Pose(float dt)
        {
            float ph = Stride * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 13), run = Mathf.InverseLerp(22, 42, Speed), sw = swing >= 0 ? Mathf.Sin(swing * Mathf.PI) : 0; Vector3 rt = Vector3.Cross(Vector3.up, Fwd), eye = At + Vector3.up * (High - bow * 7 - sw * 2.4f + Mathf.Sin(ph * 2) * (.22f * go + .35f * run) + Mathf.Sin(Time.time * 1.0f) * .07f) + Fwd * (Reach + bow * 2) + rt * (Mathf.Sin(ph) * .5f * go);
            float g = ValleyLand.Y(eye.x, eye.z) + 7; if (eye.y < g) eye.y = g; roll = Mathf.Lerp(roll, -Vector3.Dot(vel, rt) * .05f, 1 - Mathf.Exp(-dt * 5)); shake = Mathf.MoveTowards(shake, 0, dt * 1.3f); float s = shake * shake * 2.4f + Raised * .35f, q = Time.time * 23; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + sw * 5 - Raised * 5 + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, Sweep * .16f + (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 72 + 8 * run, 1 - Mathf.Exp(-dt * 4));
            foreach (var b in new[] { body, shade }) if (b) { b.transform.SetPositionAndRotation(At, Quaternion.LookRotation(Fwd)); b.speed = Speed; b.stride = Stride; b.strideLength = Length; b.lift = Mathf.Lerp(.2f, .3f, run); b.lookAt = eye + cam.transform.forward * 60; }
        }
    }
}
