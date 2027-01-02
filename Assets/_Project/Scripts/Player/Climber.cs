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
        public Vector3 Up { get; protected set; } = Vector3.up; public Vector3 Fwd { get; protected set; } = Vector3.forward; public float Pitch { get; protected set; }
        public Vector3 Vel { get; protected set; } public bool Grounded { get; protected set; } = true; public bool Frozen { get; protected set; } public bool Running { get; protected set; } public float Speed { get; protected set; }
        public float Stamina = 1; public float leg = 1, breath = 1, quiet = 1; public bool grip; /* traits, see Chapter.cs */ public Vector3 Eye => cam.transform.position; public float Stride => stride; public bool Locked; public string Ground { get; protected set; } = "bark";
        public System.Action<float> Landed; public System.Action Jumped; public System.Action<float> Stepped;
        protected float S = 1; /* how big the animal is; the numbers below are for the first one */ protected float R => .30f * S; protected Transform on; /* what it stands on */ protected int mask; protected Vector3 smoothUp = Vector3.up, vel; protected float air, dip, grabWait, stride; float bob, eyeH = 1, roll, shake; protected Vector3 lastSafe;
        public float Shake { set => shake = Mathf.Max(shake, value); }
        // 0..1: how easy to see and hear
        public float Notice => quiet * NoticeRaw; float NoticeRaw => Frozen && Speed < .5f ? .12f : Speed < 1 ? .35f : Running ? 1f : .6f;

        // ---- keeping your feet on a limb: it is round, so walking a little off line used to carry you round its side, and the view and the steering turned with you
        /// <summary>The help on limbs; off only in a test that compares.</summary>
        public static bool Steady = true, Tracing; public static string Trace = "", Ask = ""; /* for tests: what the feet did last */ protected virtual bool Balances => true; protected virtual bool Exact => !Inexact; public static bool Inexact; /* for a test that compares */ public Vector3 Axis => axis; public Vector3 Top => top; public float Size1 => S; public bool OnLimb { get; protected set; } protected Vector3 axis, top; Vector3 endAt; float landT, edgeT, freeT, sideT; readonly Vector3[] around = new Vector3[9];
        void FeelLimb()
        {   // the way the bark curves under and beside the feet gives the direction of the limb
            Vector3 u = Vector3.ProjectOnPlane(Fwd, Up).normalized; if (u.sqrMagnitude < .5f) { OnLimb = false; return; } Vector3 v = Vector3.Cross(Up, u); int n = 0; Vector3 o = transform.position + Up * (1.3f * S); float mu = 0, mv = 0;
            for (int i = 0; i < 12; i++) { float a = i * 60 * Mathf.Deg2Rad + (i < 6 ? 0 : .5f), r = (i < 6 ? .8f : 2.1f) * S; if (n < 9 && Physics.Raycast(o + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r, -Up, out var h, 3.2f * S, mask, QueryTriggerInteraction.Ignore)) { around[n++] = h.normal; mu += Vector3.Dot(h.normal, u); mv += Vector3.Dot(h.normal, v); } }
            if (n < 4) { if (!OnLimb) return; } else
            {
                mu /= n; mv /= n; float uu = 0, vv = 0, uv = 0; for (int i = 0; i < n; i++) { float a = Vector3.Dot(around[i], u) - mu, b = Vector3.Dot(around[i], v) - mv; uu += a * a; vv += b * b; uv += a * b; } uu /= n; vv /= n; uv /= n; float mid = (uu + vv) / 2, d = Mathf.Sqrt((uu - vv) * (uu - vv) / 4 + uv * uv), most = mid + d, least = Mathf.Max(mid - d, 0);
                if (most < .006f || most < least * 3) { OnLimb = false; return; } float an = .5f * Mathf.Atan2(2 * uv, uu - vv) + Mathf.PI / 2; Vector3 ax = u * Mathf.Cos(an) + v * Mathf.Sin(an); if (OnLimb && Vector3.Dot(ax, axis) < 0) ax = -ax; axis = OnLimb ? Vector3.Slerp(axis, ax, .25f).normalized : ax;
            }
            OnLimb = Mathf.Abs(axis.y) < .72f; top = Vector3.ProjectOnPlane(Vector3.up, axis).normalized;
        }
        float low, mountT; bool takes; Vector3 mountN; /// <summary>Walking at a trunk from the ground: up it, not along a root or round the side.</summary>
        bool Trunk(ref Vector3 want, float dt)
        {
            takes = false; low = Ground == "litter" ? 0 : low + dt; Vector2 mv = Locked ? Vector2.zero : Pad.Move; if (mv.y < .5f || Mathf.Abs(mv.x) > .6f || low > 2.2f || Pad.Look.magnitude > 2.5f) { mountT = 0; return false; }
            if (mountT <= 0)
            {
                if (low > 1.2f) return false; Vector3 d = new Vector3(Fwd.x, 0, Fwd.z), o = transform.position + Vector3.up * (1.5f * S); if (d.magnitude < .4f) return false; d.Normalize(); if (!Physics.Raycast(o, d, out var h, 3.2f * S, mask, QueryTriggerInteraction.Ignore) || Name(h) == "litter" || Mathf.Abs(h.normal.y) > .6f || Vector3.Dot(h.normal, d) > -.25f) return false;
                if (!Physics.Raycast(o + Vector3.up * (7 * S), d, out var h2, h.distance + 5 * S, mask, QueryTriggerInteraction.Ignore) || Name(h2) == "litter") return false; mountT = 1.3f; Vector3 n = h.normal + h2.normal; n.y = 0; mountN = n.normalized;
            }
            Vector3 o3 = transform.position + Up * (.5f * S) + Vector3.up * (1.1f * S); if (this is not Glider && Up.y > .5f && Physics.Raycast(o3, -mountN, out var b, 2.1f * S, mask, QueryTriggerInteraction.Ignore) && Name(b) != "litter" && b.normal.y < .6f)
            {   // the bark is in reach: paws on it, a little above the ground, so that the corner at the foot of the tree cannot hold you
                Turn(Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Up, b.normal), 1 - Mathf.Exp(-dt * 16))); transform.position = Vector3.MoveTowards(transform.position, b.point, 12 * S * dt); takes = true; if (Up.y <= .5f) { transform.position = b.point; Ground = "bark"; }
                want = Vector3.zero; vel = Vector3.ProjectOnPlane(Vector3.up, Up).normalized * walk * .5f; return true;
            }
            mountT -= dt; if (Up.y < .25f) mountT -= dt * 2; float a = want.magnitude; Vector3 go = Vector3.ProjectOnPlane(Up.y > .6f ? -mountN + Vector3.up * .6f : Vector3.up - mountN * .2f, Up).normalized; Fwd = Vector3.Slerp(Fwd, go, 1 - Mathf.Exp(-dt * 9)); Fwd = Vector3.ProjectOnPlane(Fwd, smoothUp).normalized; want = go * a; return true;
        }
        protected virtual Vector3 Balance(Vector3 want, float dt)
        {
            landT -= dt; freeT -= dt; if (!Steady || !Balances) { OnLimb = false; return want; } if (!Inexact) { if (Trunk(ref want, dt)) { OnLimb = false; return want; } if (Ground == "litter") { OnLimb = false; return want; } /* a root or a bump in the ground is not a limb */ } FeelLimb(); if (!OnLimb) return want; Vector3 side = Vector3.Cross(axis, Up).normalized; if (Vector3.Dot(side, top) < 0) side = -side; float s = Vector3.Dot(want, side), all = want.magnitude, high = Vector3.Dot(Up, top), off = Vector3.Angle(Up, top);
            if (high < .1f) return want - side * Mathf.Min(s, 0) + side * walk; // hanging on below: up again, whatever the stick says
            if (all > 1 && Mathf.Abs(s) > .8f * all)
            {   // across the limb: over its shoulder only when you keep pushing, and never underneath
                if (s > 0) return want; if (high < .72f) sideT += dt; float stop = sideT > .5f ? .15f : .62f; return want - side * (s * (1 - Mathf.Clamp01((high - stop) / .2f)));
            }
            sideT = 0;
            float pull = all > 1 ? Mathf.Max(walk, all * .5f) : landT > 0 || high < .3f ? walk * .8f : 0; if (s < 0) want -= side * (s * Mathf.Clamp01((off - 5) / 15)); return want + side * (pull * Mathf.Clamp01((off - 5) / 28));
        }
        /// <summary>The end of a limb: you stop there, ready to jump. Only when you keep pushing do you climb on round it.</summary>
        bool AtEnd(Vector3 dir, float dt)
        {
            if (!Steady || !Balances || freeT > 0 || Up.y < .5f) return false; Vector3 p = transform.position; if (Physics.SphereCast(p + Up * (.8f * S), .25f * S, dir, out _, 2.2f * S, mask, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.Raycast(p + dir * (1.1f * S) + Up * (1.2f * S), -Up, out var h, 3 * S, mask, QueryTriggerInteraction.Ignore) && h.normal.y > .25f) return false; if (OnLimb && Mathf.Abs(Vector3.Dot(dir, axis)) < .7f) return false; if (edgeT <= 0) endAt = p; edgeT += dt; if (edgeT > .6f) { freeT = 1.6f; edgeT = 0; return false; } return true;
        }

        // ---- where a jump will come down
        protected virtual bool Guides => true; public bool HasLand { get; private set; } public Vector3 LandAt { get; private set; } bool guided; int beat; readonly Vector3[] wayP = new Vector3[29], wayV = new Vector3[29]; int wayN; Vector3 ringV; float ringT = -9;
        Vector3 Launch(Vector2 mv, float yaw, float power)
        {
            Vector3 l = Quaternion.AngleAxis(yaw, Vector3.up) * cam.transform.forward, up = Vector3.Slerp(Vector3.up, Up, .45f).normalized; float k = Mathf.Lerp(.55f, 1, mv.magnitude) * (Running ? 1.12f : 1) * Mathf.Lerp(.75f, 1, Stamina) * power; Vector3 o = Vector3.Slerp(Vector3.ProjectOnPlane(l, Up), l, .5f).normalized;
            return o * jumpOut * leg * k + up * jumpUp * (.5f + .5f * leg) * (.7f + .3f * k) + Up * 4;
        }
        bool Path(Vector3 v, out RaycastHit h)
        {
            Vector3 p = transform.position + Up * (.35f * S + R); h = default; const float d = .02f; float t = 0; wayP[0] = p; wayV[0] = v; wayN = 1; for (int i = 0; i < 28; i++) { Vector3 q = p; for (int k = 0; k < 3; k++) { Vector3 w = v; v += Vector3.down * (gravity * d); v *= 1 - .22f * d; q += (w + v) * (.5f * d); } t += .06f; wayP[i + 1] = q; wayV[i + 1] = v; wayN = i + 2; Vector3 s = q - p; float l = s.magnitude; if (Physics.SphereCast(p, t < .13f ? R * .4f : R * 1.15f, s / l, out h, l, mask, QueryTriggerInteraction.Ignore) && (t > .13f || h.distance > .3f * S)) return true; p = q; } return false;
        }
        static readonly (float yaw, float power)[] Tries = { (0, 1), (0, 1.1f), (0, .9f), (5, 1), (-5, 1), (5, 1.1f), (-5, 1.1f), (0, 1.2f), (0, .78f), (10, 1), (-10, 1), (5, .85f), (-5, .85f), (10, 1.15f), (-10, 1.15f), (15, 1.05f), (-15, 1.05f), (10, .85f), (-10, .85f) };
        /// <summary>The jump that comes down on bark, as near as possible to the one you are asking for.</summary>
        bool Landing(Vector2 mv, out Vector3 v, out Vector3 at)
        {
            v = at = Vector3.zero; if (!Steady || !Guides || Ground == "litter" || Pitch > 55) return false; foreach (var (yaw, power) in Tries) { v = Launch(mv, yaw, power); if (Path(v, out var h) && Name(h) != "litter" && h.point.y > transform.position.y - 42 && h.normal.y > -.35f && (h.point - transform.position).magnitude > 4.5f * S) { at = h.point; return true; } } return false;
        }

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
                Vector3 asked = want; want = Balance(want, dt); if (Tracing) Ask = $"asked {asked:0.0} got {want:0.0} vel {vel:0.0}"; vel = Vector3.MoveTowards(vel, want, (want.sqrMagnitude > vel.sqrMagnitude ? 95 : 130) * dt); vel = Vector3.ProjectOnPlane(vel, Up); Speed = vel.magnitude;
                if (!Locked && Pad.Jump && !Frozen) { Leap(mv); } else if (takes) { }
                else { float left = Speed * dt; int n = Mathf.Clamp(Mathf.CeilToInt(left / (.22f * S)), 1, 8); for (int i = 0; i < n && Grounded; i++) Crawl(dt / n); }
            }
            else Fly(dt);
            // the camera's up follows the bark slowly, so small bumps never shake the view
            if (!Grounded) OnLimb = false; if (Guides && (beat++ & 3) == 0) { Vector3 la = default, rv = default; HasLand = Grounded && !Locked && Landing(mv, out rv, out la); if (HasLand) { LandAt = la; ringV = rv; ringT = Time.time; } } smoothUp = Vector3.Slerp(smoothUp, OnLimb && Vector3.Dot(Up, top) > -.5f ? Vector3.Slerp(Up, top, .6f) : Up, 1 - Mathf.Exp(-dt * (Grounded ? 6.5f : 3f))).normalized; Fwd = Vector3.ProjectOnPlane(Fwd, smoothUp); if (Fwd.sqrMagnitude < 1e-3f) Fwd = Vector3.ProjectOnPlane(cam.transform.up, smoothUp); Fwd = Fwd.normalized;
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
            if (len > 1e-5f && AtEnd(dir, dt)) { if (Tracing) Trace = $"end {edgeT:0.00}"; vel = Vector3.zero; if (Cast(p + Up * (Tall * S), -Up, (Tall + .9f) * S, out var stay)) Settle(stay, dt); return; } if (freeT <= 0 && edgeT > 0) edgeT = len > 1e-5f && (p - endAt).magnitude < .9f * S ? edgeT + dt /* still pushing at the same place: on rough bark the end is only felt now and then */ : Mathf.Max(0, edgeT - dt * .5f);
            Vector3 np = p + step;
            if (Cast(np + Up * (Tall * S), -Up, (Tall + .9f) * S, out var h) && Vector3.Angle(Up, h.normal) < 80) { if (OnLimb && Exact && Physics.Raycast(np + Up * (Tall * S), -Up, out var g, (Tall + .9f) * S, mask, QueryTriggerInteraction.Ignore) && (g.point - h.point).sqrMagnitude < R * R * 2) h = g; /* the ball touches a round limb a little to one side of where the step went: every step back to the top was lost that way */ if (Tracing) Trace = $"step {len:0.00} landed {Vector3.Dot(h.point - p, dir):0.00} ahead, bark {Vector3.Angle(Up, h.normal):0}, on limb {OnLimb} axis {axis:0.0} speed {Speed:0.0}"; Settle(h, dt); return; }
            // over an edge: reach round and hold the far side
            for (int i = 1; i <= 3; i++) if (Cast(np - Up * (.35f * S * i) + dir * (.35f * S), -dir, 1.6f * S, out h)) { var q = Quaternion.FromToRotation(Up, h.normal); if (Tracing) Trace = "round the edge"; Turn(q); transform.position = h.point; on = h.collider.transform; Ground = Name(h); return; }
            if (Cast(p + Up * (Tall * S), -Up, (Tall + 1.4f) * S, out h)) { if (Tracing) Trace = "back"; Settle(h, dt); vel *= .5f; return; }
            if (!Inexact && Hold(p)) { if (Tracing) Trace = "held on"; vel *= .5f; return; }
            Grounded = false; air = 0;
        }
        /// <summary>No bark where the next step should be, often in a fork where two limbs touch. Nobody lets go of a tree for that: take the nearest bark round about instead of falling.</summary>
        bool Hold(Vector3 p)
        {
            if (Ground == "litter") return false; float near = 1e9f; RaycastHit best = default; Vector3 a = Vector3.Cross(Up, Mathf.Abs(Up.y) < .9f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(Up, a);
            foreach (float high in new[] { .25f, .8f, 1.5f })
            {
                Vector3 o = p + Up * (high * S); if (Physics.Linecast(p + Up * (.1f * S), o, mask, QueryTriggerInteraction.Ignore)) break;
                for (int i = 0; i < 26; i++) { float y = i < 2 ? (i == 0 ? -1 : 1) : ((i - 2) / 8 - 1) * .7f, t = i * Mathf.PI / 4; Vector3 d = i < 2 ? Up * y : (Up * y + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * Mathf.Sqrt(1 - y * y)).normalized; if (Physics.Raycast(o, d, out var h, 3.2f * S, mask, QueryTriggerInteraction.Ignore) && Name(h) != "litter" && Vector3.Dot(h.normal, d) < -.15f && h.distance < near) { near = h.distance; best = h; } }
                if (near < 1e8f) break;
            }
            if (near > 1e8f) return false; Turn(Quaternion.FromToRotation(Up, best.normal)); transform.position = best.point; on = best.collider.transform; Ground = Name(best); return true;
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
            guided = Landing(mv, out var gv, out var ga); if (!guided && Guides && Time.time - ringT < .2f && Path(ringV, out var rh) && Name(rh) != "litter") { guided = true; gv = ringV; ga = rh.point; } if (guided) LandAt = ga;
            vel = guided ? gv : Launch(mv, 0, 1); HasLand = false; Grounded = false; air = 0; grabWait = .12f; Stamina = Mathf.Max(0, Stamina - .10f); transform.position += Up * (.35f * S); Jumped?.Invoke();
        }
        protected virtual void Fly(float dt)
        {
            air += dt; grabWait -= dt; Vector3 v0 = vel; vel += Vector3.down * (gravity * dt); vel *= 1 - .22f * dt; if (vel.y < -88) vel.y = -88; // a small animal never falls very fast
            if (guided) transform.position += Up * R; Up = Vector3.Slerp(Up, Vector3.up, 1 - Mathf.Exp(-dt * 2.2f)); if (guided) transform.position -= Up * R; var mv = Locked ? Vector2.zero : Pad.Move; if (guided && air > 1.8f) guided = false; if (!guided) vel += (Fwd * mv.y + Vector3.Cross(smoothUp, Fwd) * mv.x) * (13 * dt);
            Vector3 p = transform.position + Up * R; Vector3 go = (v0 + vel) * .5f;
            if (guided)
            {   // exactly the way that was looked at before the jump, so that the ring is a promise
                int i = (int)(air / .06f); if (i >= wayN - 1) { Vector3 d = LandAt - p; if (d.magnitude < 6 * S && Physics.SphereCast(p, R * .5f, d.normalized, out var end, d.magnitude + 1, mask, QueryTriggerInteraction.Ignore)) { on = end.collider.transform; Catch(end.point, end.normal, Name(end)); return; } guided = false; }
                else { float s = air - i * .06f, k = s / .06f; Vector3 q = wayP[i] + wayV[i] * s + (wayV[i + 1] - wayV[i]) * (s * k * .5f); go = (q - p) / dt; vel = Vector3.Lerp(wayV[i], wayV[i + 1], k); }
            }
            float len = go.magnitude * dt; Speed = vel.magnitude;
            if (Physics.SphereCast(p - go.normalized * .1f, grabWait > 0 ? R * .4f : R, go.normalized, out var h, len + .15f * S, mask, QueryTriggerInteraction.Ignore) && (grabWait <= 0 || h.distance > .3f * S))
            {
                on = h.collider.transform; Catch(h.point, h.normal, Name(h)); return;
            }
            transform.position += go * dt;
        }
        protected void Catch(Vector3 p, Vector3 n, string what) { float hit = Mathf.Max(0, -Vector3.Dot(vel, n)); transform.position = p; Turn(Quaternion.FromToRotation(Up, n)); vel = Vector3.ProjectOnPlane(vel, Up) * .35f; Grounded = true; guided = false; landT = 1.2f; edgeT = 0; Ground = what; dip = Mathf.Min(.42f, hit * .008f); Landed?.Invoke(hit); }

        protected virtual float Tall => 1; /* from how high the feet look for bark */ protected virtual float EyeAt => .72f; protected virtual float EyeFwd => .12f;
        protected void Pose(float dt)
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
