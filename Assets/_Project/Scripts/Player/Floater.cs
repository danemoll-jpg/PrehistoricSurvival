using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Moves the way something this small does: water is like syrup, so it stops the moment it stops swimming. One cell at first; later a ball of them that hangs below and before your eyes.
    public sealed class Floater : MonoBehaviour
    {
        public static Floater I { get; private set; }
        public Camera cam; public Cell own, arm, model; public float swim = 7.2f; public bool strong; /* has the guest: can dash */ public bool Locked, Held;
        public Vector3 Fwd { get; private set; } = Vector3.forward; public float Pitch { get; private set; } public float Speed => vel.magnitude; public Vector3 Eye => cam.transform.position; public bool Still { get; private set; } public float Dart { get; private set; } public float DartWait { get; private set; } public Vector3 View => Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward;
        public readonly List<Cell> sisters = new List<Cell>(); readonly List<Vector3> from = new List<Vector3>(); float grow = 1; public System.Action Darted, Armed; Vector3 vel; float shake, armT = -1, bulge, beat, spin; Quaternion ball = Quaternion.identity; public float Out; /* 0 your own eyes, 1 seen from outside */ public bool collars; Cell self;
        public int Cells => sisters.Count + 1; public float BallR => Cells < 2 ? 0 : Cells < 4 ? 1.15f : Cells < 8 ? 1.5f : Cells < 32 ? 2.1f : 2.95f; public Vector3 BallAt => transform.position + ball * new Vector3(0, -(BallR + .75f), BallR * .55f + 1.1f); public float Radius => 1 + BallR * .8f;
        public float Shake { set => shake = Mathf.Max(shake, value); } public Vector3 MouthAt => armT >= 0 ? Eye + View * 1.3f - cam.transform.up * .8f : Cells > 1 ? BallAt : Eye + View * 1.0f - cam.transform.up * .7f; public bool Reaching => armT >= 0;
        void Awake() => I = this;
        public void Place(Vector3 p, Vector3 f) { transform.position = Drop.I.Keep(p, Radius); vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; if (Fwd == Vector3.zero) Fwd = Vector3.forward; Pitch = 0; Dart = 0; ball = Quaternion.LookRotation(Fwd); Pose(1); }
        public void Aim(Vector3 at, float k = 1) { var d = at - Eye; var f = Vector3.ProjectOnPlane(d, Vector3.up).normalized; if (f == Vector3.zero) return; Fwd = Vector3.Slerp(Fwd, f, k).normalized; Pitch = Mathf.Lerp(Pitch, -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg, k); }
        public void Push(Vector3 v) { vel += v; Dart = Mathf.Max(Dart, .3f); }
        /// <summary>Would this place touch you, your arm, or one of your sisters?</summary>
        public bool Takes(Vector3 p) { if ((p - transform.position - View * .4f).magnitude < 1.45f) return true; if (armT >= 0) { Vector3 a = arm.transform.position, d = View; float l = Mathf.Clamp(Vector3.Dot(p - a, d), 0, ArmLen + .5f); if ((p - a - d * l).magnitude < 1.05f) return true; } foreach (var s in sisters) if ((p - s.transform.position).magnitude < s.radius + .55f) return true; return false; }
        public void Bulge(Vector3 at) => bulge = 1; float ArmLen => armT < 0 ? 0 : 5.2f * Mathf.Sin(Mathf.Clamp01(armT / .62f) * Mathf.PI);
        public void Take(Color c, bool stays) { Vector3 d = new Vector3(Random.Range(-1f, 1), Random.Range(-.9f, .25f), Random.Range(.35f, .8f)).normalized; if (stays) d = new Vector3(-.62f, -.36f, .70f); own.Add(d * .55f, stays ? .055f : .05f, c, stays ? 1e9f : Random.Range(14f, 22f)); if (sisters.Count > 0 && Random.value < .7f) { var s = sisters[Random.Range(0, sisters.Count)]; s.Add(Random.onUnitSphere * .5f, .13f, c, 14); } }
        public Cell Sister(int guests, int seed) { var g = Instantiate(model, transform.parent); g.gameObject.SetActive(true); g.Fill(new System.Random(seed), guests); g.seed = seed * 1.7f; if (g.collar) g.collar.gameObject.SetActive(collars); return g; }
        /// <summary>Your ball of cells has this many now. Grown: the new ones slide out of the old ones.</summary>
        public void SetCells(int n, bool grown) { while (sisters.Count > n - 1) { Destroy(sisters[^1].gameObject); sisters.RemoveAt(sisters.Count - 1); from.RemoveAt(from.Count - 1); } int old = sisters.Count; while (sisters.Count < n - 1) { int i = sisters.Count; var s = Sister(3, 31 + i * 7); sisters.Add(s); from.Add(old > 0 ? sisters[i % old].transform.position - transform.position : -cam.transform.up * .9f); s.transform.position = transform.position + from[i]; } for (int i = 0; i < old; i++) from[i] = sisters[i].transform.position - transform.position; grow = grown ? 0 : 1; }
        static Vector3 Spot(int i, int n) { float y = 1 - 2 * (i + .5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
        void Update()
        {
            float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0) return; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -82, 82); if (!Locked && !Held && Pad.Eat && armT < 0) { armT = 0; Armed?.Invoke(); } if (armT >= 0 && (armT += all) > .62f) armT = -1;
            for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) Step(all / n); Pose(all);
        }
        void Step(float dt)
        {
            Vector2 mv = Locked || Held ? Vector2.zero : Pad.Move; bool hold = !Locked && Pad.Freeze; if (hold) mv = Vector2.zero; Still = mv.sqrMagnitude < .02f && vel.magnitude < .8f; Dart -= dt; DartWait -= dt; Vector3 f = View, right = Vector3.Cross(Vector3.up, Fwd); float heavy = Cells < 4 ? 1 : Cells < 16 ? .95f : .9f;
            if (!Held && !Locked && strong && Pad.Jump && DartWait <= 0) { DartWait = 1.6f; Dart = .42f; vel = (mv.sqrMagnitude > .1f ? (f * mv.y + right * mv.x).normalized : f) * 25; Darted?.Invoke(); }
            Vector3 want = (f * mv.y + right * (mv.x * .8f)) * (swim * heavy); vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (Dart > 0 ? 2.2f : 6))); beat += dt * (1.2f + Speed * .55f); if (Held) { vel = Vector3.zero; return; }
            Vector3 p = transform.position + vel * dt; float t = Time.time; p += new Vector3(Mathf.PerlinNoise(t * .11f, 3) - .5f, Mathf.PerlinNoise(5, t * .13f) - .5f, Mathf.PerlinNoise(t * .09f, 9) - .5f) * (.35f * dt); transform.position = Drop.I.Keep(p, Radius);
        }
        void Pose(float dt)
        {
            float t = Time.time; Vector3 f = View; var look = Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0); ball = Quaternion.Slerp(ball, look, 1 - Mathf.Exp(-dt * 3.2f)); spin += dt * 5; shake = Mathf.MoveTowards(shake, 0, dt * 1.3f); bulge = Mathf.MoveTowards(bulge, 0, dt * 2.2f); float s = shake * shake * 3, q = t * 24, b = Mathf.Sin(beat * 6.28f) * Mathf.Clamp01(Speed / 6);
            Vector3 eye = transform.position + look * new Vector3(b * .05f, Mathf.Sin(t * .8f) * .05f, 0); var rot = look * Quaternion.Euler(-bulge * 1.5f + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, b * .7f + (Mathf.PerlinNoise(2, q) - .5f) * s * 2, b * .8f + Mathf.Sin(t * .5f) * .7f);
            // the ball
            grow = Mathf.MoveTowards(grow, 1, dt / 2.6f); float k = Mathf.SmoothStep(0, 1, grow); int n = sisters.Count; Vector3 c = Vector3.Lerp(BallAt, transform.position, Out); var turn = ball * Quaternion.Euler(0, spin, 0); for (int i = 0; i < n; i++) { Vector3 d = turn * Spot(i, Mathf.Max(n, 1)), to = c + d * (n == 1 ? 0 : BallR); sisters[i].transform.position = Vector3.Lerp(transform.position + from[i], to, k); sisters[i].transform.rotation = Quaternion.LookRotation(d, turn * Vector3.up); sisters[i].radius = Mathf.Lerp(.5f, n == 1 ? 1 : Cells < 16 ? .92f : .84f, k); sisters[i].split = (1 - k) * .8f; }
            if (Out > 0) { float a = t * 9 + 40, far = Mathf.Lerp(2, BallR * 3.6f + 2, Mathf.SmoothStep(0, 1, Out)); Vector3 o = c + Quaternion.Euler(12, a, 0) * Vector3.back * far; o = Drop.I.Keep(o, .6f); eye = Vector3.Lerp(eye, o, Mathf.SmoothStep(0, 1, Out * 1.3f)); rot = Quaternion.Slerp(rot, Quaternion.LookRotation(c - eye), Mathf.SmoothStep(0, 1, Out * 1.5f)); }
            cam.transform.SetPositionAndRotation(eye, rot); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 74 + (Dart > 0 ? 12 : 0) + bulge * 3 - (Still ? 2 : 0) - Out * 14, 1 - Mathf.Exp(-dt * 5));
            own.transform.SetPositionAndRotation(eye, rot); own.fade = Mathf.Clamp01(1 - Out * 3) * (Cells > 1 ? .75f : 1); own.wobble = .04f + .10f * bulge; float l = ArmLen; arm.gameObject.SetActive(l > .05f); arm.transform.SetPositionAndRotation(eye - cam.transform.up * .95f + f * .75f, rot); arm.reach = f * l; arm.fade = Mathf.Clamp01(l * 1.5f);
        }
    }
}
