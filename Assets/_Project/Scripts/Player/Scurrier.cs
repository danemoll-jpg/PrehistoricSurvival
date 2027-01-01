using UnityEngine;

namespace Prehistoric
{
    // Hylonomus: a small, quick lizard-like animal with claws. It runs on the ground, up trunks and over logs like the Climber, swims a little, and can ride on the giant millipede.
    public sealed class Scurrier : Climber
    {
        public static new Scurrier I { get; private set; } public bool Swims { get; private set; } public bool Rides { get; private set; } public float RA { get; private set; } public float RL { get; private set; } public System.Action<bool> Wet; public System.Action Mounted; float off, rideT; Vector3 dirWas; public Vector3 Safe => lastSafe; public Vector2 lo, hi;
        /// <summary>Flat on the ground: hard to see from above, and out of reach of whatever flies over.</summary>
        public bool Flat => Frozen;
        protected override void Awake() { base.Awake(); I = this; S = .7f; grip = true; walk = 7.5f; run = 17; jumpUp = 19; jumpOut = 24; }
        protected override float EyeAt => .80f; protected override float EyeFwd => .30f;
        public new void Place(Vector3 p, Vector3 fwd) { Swims = Rides = false; base.Place(p, fwd); }
        public void AimSoft(Vector3 at, float k) { Vector3 d = at - Eye; Vector3 f = Vector3.ProjectOnPlane(d, smoothUp).normalized; if (f.sqrMagnitude > .1f) Fwd = Vector3.Slerp(Fwd, f, k).normalized; Pitch = Mathf.Lerp(Pitch, -Mathf.Asin(Mathf.Clamp(Vector3.Dot(d.normalized, smoothUp), -1, 1)) * Mathf.Rad2Deg, k); }
        /// <summary>Torn free or knocked away.</summary>
        public void Fling(Vector3 v) { Swims = Rides = false; Grounded = false; air = 0; grabWait = .15f; vel = v; transform.position += Vector3.up * .5f; Jumped?.Invoke(); }
        public void Mount(float a, float l) { Rides = true; Swims = false; Grounded = true; RA = Mathf.Clamp(a, 1, Manylegs.Long - 1); RL = Mathf.Clamp(l, -1.6f, 1.6f); off = 0; rideT = 0; vel = Vector3.zero; Up = Vector3.up; dirWas = Vector3.zero; Ground = "bark"; Mounted?.Invoke(); }
        protected override void Update()
        {
            if (Rides) { Ride(Mathf.Min(Time.deltaTime, .04f)); return; } base.Update(); var M = Manylegs.I; if (Time.deltaTime <= 0) return;
            if (M && (Grounded || Swims) && !Locked && M.Over(transform.position, .35f, out float a, out float l, out float top) && Vector3.Dot(vel, M.Mid - transform.position) > .5f) { if (Swims) Wet?.Invoke(false); Mount(a, l); return; }
            if (!Rides && hi.x > lo.x) { var p = transform.position; float x = Mathf.Clamp(p.x, lo.x, hi.x), z = Mathf.Clamp(p.z, lo.y, hi.y); if (x != p.x || z != p.z) transform.position = new Vector3(x, p.y, z); }
        }
        void Ride(float dt)
        {
            if (dt <= 0) return; var M = Manylegs.I; rideT += dt; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -82, 82); Vector2 mv = Locked ? Vector2.zero : Pad.Move; Frozen = !Locked && Pad.Freeze; if (Frozen) mv = Vector2.zero; Running = Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.085f : .16f));
            Vector3 at = M.Point(RA, RL, out var dir); if (dirWas != Vector3.zero) Fwd = Quaternion.AngleAxis(Vector3.SignedAngle(dirWas, dir, Vector3.up), Vector3.up) * Fwd; dirWas = dir; smoothUp = Vector3.Slerp(smoothUp, Vector3.up, 1 - Mathf.Exp(-dt * 7)).normalized; Fwd = Vector3.ProjectOnPlane(Fwd, smoothUp).normalized; Vector3 f = Vector3.ProjectOnPlane(Fwd, Vector3.up).normalized, want = (f * mv.y + Vector3.Cross(Vector3.up, f) * mv.x) * (Running ? run * .8f : walk); vel = Vector3.MoveTowards(vel, want, 110 * dt); Speed = vel.magnitude; Vector3 r = Vector3.Cross(Vector3.up, dir); float da = -Vector3.Dot(vel, dir) * dt, dl = Vector3.Dot(vel, r) * dt; RA += da; RL += dl; float e = Manylegs.Edge(RA) - .35f; bool over = false;
            // the edge holds you back; only who keeps pushing goes over it
            if (Mathf.Abs(RL) > e) { RL = Mathf.Sign(RL) * e; over = Mathf.Abs(dl) > .3f * vel.magnitude * dt && vel.magnitude > 2; } if (RA < .8f || RA > Manylegs.Long - .6f) { RA = Mathf.Clamp(RA, .8f, Manylegs.Long - .6f); over |= vel.magnitude > 2 && Mathf.Abs(da) > .5f * vel.magnitude * dt; } off = over ? off + dt : 0; at = M.Point(RA, RL, out _); transform.position = at; Up = Vector3.up; Grounded = true; Vel = vel + dir * M.speed;
            if (!Locked && Pad.Jump && !Frozen) { Rides = false; Leap(mv); vel += dir * M.speed; } else if (off > .55f && rideT > .8f) { Rides = false; Grounded = false; air = 0; grabWait = .1f; vel = (want.normalized * 9) + Vector3.up * 6; transform.position += Vector3.up * .4f + want.normalized * .4f; } Pose(dt);
        }
        // ---------------------------------------------------------------- falling and swimming
        protected override void Fly(float dt)
        {
            float level = River.I ? River.I.level : -1e9f; if (Swims) { Swim(dt, level); return; } var M = Manylegs.I;
            if (M && vel.y < 0 && M.Over(transform.position, .2f, out float a, out float l, out float top) && transform.position.y < top + .35f) { Landed?.Invoke(6); Mount(a, l); return; } base.Fly(dt); if (!Grounded && transform.position.y < level) Dive(level);
        }
        void Dive(float level) { Swims = true; Rides = false; Grounded = false; vel *= .2f; vel.y = 0; var p = transform.position; p.y = level - .18f; transform.position = p; Up = Vector3.up; Wet?.Invoke(true); }
        void Swim(float dt, float level)
        {
            Up = Vector3.Slerp(Up, Vector3.up, 1 - Mathf.Exp(-dt * 6)); var mv = Locked ? Vector2.zero : Pad.Move; Vector3 f = Vector3.ProjectOnPlane(Fwd, Vector3.up).normalized, want = (f * mv.y + Vector3.Cross(Vector3.up, f) * mv.x) * (Pad.Run ? 9 : 7); vel = Vector3.MoveTowards(vel, want, 30 * dt); Speed = vel.magnitude; Vector3 p = transform.position; p.y = Mathf.MoveTowards(p.y, level - .18f + Mathf.Sin(Time.time * 2.2f) * .03f, dt * 3); float l = Speed * dt;
            if (l > 1e-4f && Physics.SphereCast(p + Vector3.up * .3f, .2f, vel / Speed, out var h, l + .35f, mask, QueryTriggerInteraction.Ignore)) { Swims = false; Wet?.Invoke(false); on = h.collider.transform; Catch(h.point, h.normal, Name(h)); return; } p += vel * dt; transform.position = p; if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 1.38f, mask, QueryTriggerInteraction.Ignore)) { Swims = false; Wet?.Invoke(false); on = h.collider.transform; Catch(h.point, h.normal, Name(h)); }
        }
        public static int Dug; /* how often it had to be lifted out of the ground */
        void LateUpdate()
        {
            if (!Rides && River.I) { var q = transform.position; float g = River.I.Bed(q.x, q.z); if (g > River.I.level && q.y < g - 1.3f) { Dug++; Debug.Log($"[Scurrier] under the ground at {q:0.0}, lifted to {g:0.0}"); if (Swims) Wet?.Invoke(false); Swims = Grounded = false; vel = Vector3.zero; Up = Vector3.up; transform.position = new Vector3(q.x, g + .5f, q.z); } }
            if (Grounded && !Rides && River.I && transform.position.y < River.I.level - .42f) Dive(River.I.level);
        }
    }
}
