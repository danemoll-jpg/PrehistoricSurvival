using UnityEngine;

namespace Prehistoric
{
    // You as Haikouichthys: three centimetres long. 1 unit is 5 mm here. Swims by bending its whole body; no side fins, so it cannot stop at once.
    public sealed class Fry : MonoBehaviour
    {
        public static Fry I { get; private set; } public Camera cam; public Transform shade; public float swim = 13, burst = 26; public Vector3 Fwd { get; private set; } = Vector3.forward; public float Pitch { get; private set; } public Vector3 Vel => vel; public float Speed => vel.magnitude; public bool Still { get; private set; } public bool Running { get; private set; } public float Stamina = 1, Dart; public bool Locked; public float top = 62; public System.Action Darted;
        public Vector3 Pos => transform.position; public Vector3 Eye => cam.transform.position; public Vector3 Look => Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward; const float R = .55f; Vector3 vel; float stroke, shake, roll, wait; int mask; public float Shake { set => shake = Mathf.Max(shake, value); }
        /// <summary>0..1: how easily you are seen.</summary>
        public float Notice => Still && Speed < 3 ? .22f : Dart > 0 || Running ? 1 : Mathf.Lerp(.4f, .65f, Speed / swim);
        void Awake() { I = this; mask = ~(1 << 2); } void OnEnable() => I = this;
        public void Place(Vector3 p, Vector3 f) { transform.position = p; vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Dart = 0; Pose(1); } public void Push(Vector3 v) => vel += v;
        public void Aim(Vector3 at) { var d = at - Eye; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
        void Update() { float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0) return; var l = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(l.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - l.y, -78, 78); for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) Step(all / n); Pose(all); }
        void Step(float dt)
        {
            Vector2 mv = Locked ? Vector2.zero : Pad.Move; Still = !Locked && Pad.Freeze || mv.sqrMagnitude < .02f; if (Pad.Freeze) mv = Vector2.zero; Vector3 rt = Vector3.Cross(Vector3.up, Fwd), f = Look; Running = Pad.Run && !Locked && mv.sqrMagnitude > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.19f : Still ? .26f : .17f)); wait -= dt; Dart -= dt;
            if (!Locked && Pad.Jump && wait <= 0 && Stamina > .12f) { wait = .7f; Dart = .35f; Stamina -= .16f; vel = (mv.sqrMagnitude > .1f ? (f * mv.y + rt * mv.x).normalized : f) * 42; Darted?.Invoke(); }
            Vector3 want = (f * mv.y + rt * (mv.x * .7f)) * (Running ? burst : swim); vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (Dart > 0 ? .7f : want.sqrMagnitude > vel.sqrMagnitude ? 3.4f : 2.3f))); Slide(vel * dt);
            var V = River.I; Vector3 p = transform.position; p.x = Mathf.Clamp(p.x, V.lo.x, V.hi.x); p.z = Mathf.Clamp(p.z, V.lo.y, V.hi.y); float b = V.Bed(p.x, p.z); if (p.y < b + R) { p.y = b + R; vel.y = Mathf.Max(0, vel.y); } if (p.y > b + top) { p.y = Mathf.Lerp(p.y, b + top, 1 - Mathf.Exp(-dt * 4)); vel.y = Mathf.Min(0, vel.y); } transform.position = p; stroke += Speed * dt / 5;
        }
        void Slide(Vector3 s) { for (int i = 0; i < 3 && s.sqrMagnitude > 1e-8f; i++) { float l = s.magnitude; Vector3 d = s / l; if (!Physics.SphereCast(transform.position, R * .85f, d, out var h, l + .06f, mask, QueryTriggerInteraction.Ignore)) { transform.position += s; return; } float go = Mathf.Max(0, h.distance - .05f); transform.position += d * go; s = Vector3.ProjectOnPlane(s - d * go, h.normal); vel = Vector3.ProjectOnPlane(vel, h.normal) + h.normal * .05f; } }
        void Pose(float dt)
        {
            float ph = stroke * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 14), t = Time.time, side = Mathf.Sin(ph) * go; Vector3 rt = Vector3.Cross(Vector3.up, Fwd); roll = Mathf.Lerp(roll, -Vector3.Dot(vel, rt) * .5f + side * 1.4f, 1 - Mathf.Exp(-dt * 6)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.6f, q = t * 27;
            cam.transform.SetPositionAndRotation(transform.position + Look * .5f + Vector3.up * (.12f + Mathf.Sin(t * 1.3f) * .05f) + rt * (side * .10f), Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, side * 1.6f + (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76 + (Running || Dart > 0 ? 9 : 0) - (Still ? 3 : 0), 1 - Mathf.Exp(-dt * 5)); if (shade) shade.SetPositionAndRotation(transform.position - Look * 1.5f, Quaternion.LookRotation(Look));
        }
    }
}
