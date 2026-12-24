using UnityEngine;

namespace Prehistoric
{
    // Moves the way Thrinaxodon did: low, quick over short ground, and through the earth with its claws. 1 unit = 10 cm; the animal is 48 cm long.
    // Hold the dig button and it eats its way where you look; the tunnel is real, and so is its roof.
    public sealed class Digger : MonoBehaviour, IWalker
    {
        public static Digger I { get; private set; }
        public Camera cam; public Animal body; public float walk = 6.2f, run = 15f, leg = 1, breath = 1, claw = 1; public bool Locked;
        public Camera Cam => cam; public Vector3 Eye => cam.transform.position; public Vector3 Up { get; private set; } = Vector3.up; public Vector3 Fwd { get; private set; } = Vector3.forward; public Vector3 Feet => transform.position; public bool Grounded { get; private set; } = true; public bool Running { get; private set; } public float Speed { get; private set; } public float Stride { get; private set; } public float Claw { get; private set; }
        public float Pitch { get; private set; } public float Stamina = 1; public bool Frozen { get; private set; } public bool Digging { get; private set; } public bool Swims { get; private set; } public bool Under { get; private set; } /// <summary>Distance along the tunnel to the open air; 0 outside.</summary>
        public float Cover { get; private set; } public Earth.Got Met { get; private set; } public int Bites; public System.Action<Vector3, Vector3, Earth.Got> Bit; public System.Action Stepped, Jumped, Landed; public System.Action<bool> Wet;
        const float R = .5f, Bore = 1.22f; Vector3 vel; float swing, wait, bob, dip, roll, shake, high = 1.1f; int mask; bool wasSwim; Vector3 safe;
        public float Shake { set => shake = Mathf.Max(shake, value); } Vector3 Centre => transform.position + Vector3.up * R;
        /// <summary>0..1: how easy to see and hear. In the earth nobody sees you, but digging can be felt.</summary>
        public float Notice => Cover > 2.5f ? Digging ? .22f : .03f : Digging ? .75f : Frozen && Speed < .6f ? .12f : Speed < 1 ? .34f : Running ? 1 : .58f;
        void Awake() { I = this; mask = ~(1 << 2); }
        public void Place(Vector3 p, Vector3 f) { transform.position = safe = p; vel = Vector3.zero; Fwd = Vector3.ProjectOnPlane(f, Vector3.up).normalized; Pitch = 0; Grounded = true; Pose(1); Cover = Earth.I ? Earth.I.Open(Centre + Vector3.up * .4f) : 0; }
        public void Aim(Vector3 at) { var d = at - Eye; Fwd = Vector3.ProjectOnPlane(d, Vector3.up).normalized; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; }

        void Update()
        {
            float all = Mathf.Min(Time.deltaTime, .3f); if (all <= 0 || !Earth.I) return; var look = Locked ? Vector2.zero : Pad.Look; Fwd = Quaternion.AngleAxis(look.x, Vector3.up) * Fwd; Pitch = Mathf.Clamp(Pitch - look.y, -80, 80); wait -= all; bool jump = !Locked && Pad.Jump; Cover = Earth.I.Open(Centre + Vector3.up * .4f);
            for (int n = Mathf.CeilToInt(all / .034f), i = 0; i < n; i++) { Step(all / n, jump); jump = false; } Pose(all);
        }
        void Step(float dt, bool jump)
        {
            var E = Earth.I; Vector2 mv = Locked ? Vector2.zero : Pad.Move; Frozen = !Locked && Pad.Freeze; if (Frozen) mv = Vector2.zero; Vector3 right = Vector3.Cross(Vector3.up, Fwd); bool dig = !Locked && Pad.UseHeld && !Frozen; float deep = E.level - transform.position.y; bool swim = deep > (Swims ? .8f : 1.0f);
            if (swim != Swims) { Swims = swim; Wet?.Invoke(swim); }
            // claws
            bool hole = Cover > .9f || E.Below(transform.position) > 1.1f; bool tore = false; float claw_ = Flood ? claw * .5f : claw; /* wet mud is heavy */ if (dig) { swing += dt / .27f * claw_; if (swing >= 1) { swing -= 1; tore = Tear(); } Claw = Mathf.Repeat(Claw + dt / .54f * claw_, 1) + 1e-4f; if (Claw > 1) Claw -= 1; } else { swing = .55f; Claw = 0; } Digging = dig && (Met == Earth.Got.Earth || wait > 0 || Met == Earth.Got.Air && hole); if (tore) wait = .5f;
            Running = !Locked && Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f && !dig; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.115f * breath : Digging ? -.012f : Frozen || mv.sqrMagnitude < .02f ? .24f : .13f));
            float sp = (Running ? run * leg * (Cover > 1.5f ? .62f : 1) : walk) * (Stamina < .05f ? .75f : 1); Vector3 want = (Fwd * mv.y + right * (mv.x * .8f)) * sp; if (dig) want = mv.y < -.2f ? want * .5f : Fwd * (Digging ? 2.05f * claw_ : 0) + right * (mv.x * 1.2f);
            if (Swims)
            {
                Vector3 f = Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch, 0, 0) * Vector3.forward; want = (f * mv.y + right * (mv.x * .7f)) * (Running ? 8.5f : 6); if (dig && mv.y > -.2f) want = f * (2.6f * claw_) + right * mv.x; bool top = deep < 1.5f; if (top && dig && f.y > .15f && hole) want.y = 3 * claw_ + .6f; else if (top && f.y > -.4f) want.y = (E.level - .78f - transform.position.y) * 5; else if (mv.sqrMagnitude < .02f && !dig) want.y = 2.2f; if (jump && top) want.y = 14; vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 3.2f)); Grounded = false; Slide(vel * dt); Up = Vector3.up; Stride += vel.magnitude * dt / 5;
            }
            else
            {
                bool was = Grounded; Grounded = Physics.SphereCast(Centre + Vector3.up * .3f, R * .8f, Vector3.down, out var g, .3f + R * .2f + (was ? .34f : .08f), mask, QueryTriggerInteraction.Ignore) && vel.y < 2.5f; if (Grounded && !was) { dip = Mathf.Clamp(-vel.y / 26, 0, 1); Landed?.Invoke(); }
                if (Grounded)
                {
                    Vector3 n = g.normal; float steep = Mathf.InverseLerp(.42f, .28f, n.y); Up = Vector3.Slerp(Up, n, 1 - Mathf.Exp(-dt * 10)); Vector3 along = Vector3.ProjectOnPlane(want, n); if (along.sqrMagnitude > 1e-4f) along = along.normalized * want.magnitude; along += Vector3.ProjectOnPlane(Vector3.down, n) * (steep * 9); vel = Vector3.Lerp(vel, along, 1 - Mathf.Exp(-dt * 13));
                    if (jump && Stamina > .1f) { vel += Vector3.up * (12.5f * Mathf.Sqrt(leg)) + Fwd * 3; Grounded = false; Stamina -= .08f; Jumped?.Invoke(); }
                }
                else { vel = new Vector3(Mathf.Lerp(vel.x, want.x, dt * 2.2f), Mathf.Max(vel.y - 40 * dt, -46), Mathf.Lerp(vel.z, want.z, dt * 2.2f)); Up = Vector3.Slerp(Up, Vector3.up, dt * 4); }
                // digging upwards the body braces itself between the walls and climbs after its paws, however steep
                bool brace = dig && Digging && hole && Pitch < -14 && mv.y > -.2f; if (brace) { vel = Quaternion.LookRotation(Fwd) * Quaternion.Euler(Mathf.Max(Pitch, -58), 0, 0) * Vector3.forward * (2.05f * claw_) + right * (mv.x * 1.2f); }
                Slide(vel * dt); if (Grounded && !brace && Physics.SphereCast(Centre + Vector3.up * .3f, R * .8f, Vector3.down, out g, 1.1f, mask, QueryTriggerInteraction.Ignore)) { float y = Centre.y + .3f - g.distance - R * .8f; float now = transform.position.y; if (Mathf.Abs(y - now) < .5f) transform.position += Vector3.up * ((y - now) * (1 - Mathf.Exp(-dt * 24))); }
                float before = Stride; if (Grounded) Stride += new Vector3(vel.x, vel.y * .5f, vel.z).magnitude * dt / (Running ? 4.6f : 2.7f); if (Mathf.Floor(Stride * 2) != Mathf.Floor(before * 2)) Stepped?.Invoke();
            }
            // never inside the earth: pushed out along the way it gets thinner
            for (int k = 0; k < 3; k++) { var c = Centre; float s = E.Field(c); if (s < -R * .72f) break; const float e = .15f; Vector3 q = new Vector3(E.Field(c - Vector3.right * e) - E.Field(c + Vector3.right * e), E.Field(c - Vector3.up * e) - E.Field(c + Vector3.up * e), E.Field(c - Vector3.forward * e) - E.Field(c + Vector3.forward * e)); if (s > 1.6f) { transform.position = safe; vel = Vector3.zero; break; } if (q.sqrMagnitude < 1e-6f) q = Vector3.up; transform.position += q.normalized * Mathf.Min(.25f, s + R * .72f); }
            if (E.Field(Centre) < -.3f) safe = transform.position; var p = transform.position; float edge = 214; p.x = Mathf.Clamp(p.x, -edge, edge); p.z = Mathf.Clamp(p.z, -edge, edge); transform.position = p; Vector3 v = vel; Speed = Swims ? v.magnitude : new Vector2(v.x, v.z).magnitude;
        }
        bool Tear()
        {
            float pitch = Mathf.Clamp(Pitch, -58, 78); Vector3 d = Quaternion.LookRotation(Fwd) * Quaternion.Euler(pitch, 0, 0) * Vector3.forward; var at = transform.position + Vector3.up * Bore + d * 1.12f; Met = Earth.I.Dig(at, Bore, Flood);
            // a ledge or a low roof holds the body back: scrape wider, close by, so that a tunnel never gets stuck
            if (Met == Earth.Got.Air) { var c = transform.position + Vector3.up * Bore; Met = Earth.I.Dig(c + d * .75f + Vector3.up * .15f, Bore + .14f, Flood); if (Met == Earth.Got.Air) Met = Earth.I.Dig(c + new Vector3(d.x, 0, d.z).normalized * .9f + Vector3.up * (pitch < 0 ? .45f : .1f), Bore + .1f, Flood);
                // still held: clear the way the body itself has to go, from where it is
                for (float a = .25f; a < 1.3f && Met == Earth.Got.Air; a += .32f) Met = Earth.I.Dig(Centre + d * a, .82f, Flood);
            }
            if (Met == Earth.Got.Earth) Bites++; Bit?.Invoke(Eye + d * 1.4f, d, Met); return Met == Earth.Got.Earth;
        }
        public bool Flood; public string Held { get; private set; }
        void Slide(Vector3 step)
        {
            for (int i = 0; i < 3 && step.sqrMagnitude > 1e-9f; i++)
            {
                float l = step.magnitude; Vector3 d = step / l; if (!Physics.SphereCast(Centre, R * .84f, d, out var h, l + .06f, mask, QueryTriggerInteraction.Ignore)) { transform.position += step; return; } Held = h.collider.name;
                float go = Mathf.Max(0, h.distance - .05f); transform.position += d * go; Vector3 n = h.normal; if (Grounded && n.y < .3f) n = new Vector3(n.x, Mathf.Max(0, n.y * .4f), n.z).normalized; step = Vector3.ProjectOnPlane(step - d * go, n); if (h.normal.y < .3f || !Grounded) vel = Vector3.ProjectOnPlane(vel, n);
            }
        }
        void Pose(float dt)
        {
            float ph = Stride * Mathf.PI * 2, go = Mathf.Clamp01(Speed / 7), t = Time.time; Vector3 rt = Vector3.Cross(Vector3.up, Fwd); dip = Mathf.MoveTowards(dip, 0, dt * 3); high = Mathf.Lerp(high, Frozen ? .72f : Swims ? 1.0f : 1.14f, 1 - Mathf.Exp(-dt * 8)); float jerk = Claw > 0 ? Mathf.Sin(Claw * Mathf.PI * 4) : 0;
            Vector3 c = Centre, eye = transform.position + Vector3.up * (high - dip * .35f + Mathf.Sin(ph * 2) * .045f * go + Mathf.Sin(t * 1.5f) * .012f) + Fwd * (.30f + jerk * .03f) + rt * (Mathf.Sin(ph) * .05f * go); if (Physics.SphereCast(c, .17f, (eye - c).normalized, out var h, (eye - c).magnitude, mask, QueryTriggerInteraction.Ignore)) eye = c + (eye - c).normalized * h.distance;
            float lv = Earth.I ? Earth.I.level : -99, gap = eye.y - lv; if (Swims && Mathf.Abs(gap) < .13f) eye.y = lv + (gap > 0 ? .13f : -.13f); Under = eye.y < lv; roll = Mathf.Lerp(roll, Mathf.Sin(ph) * (Running ? 1.1f : .7f) * go + (Claw > 0 ? Mathf.Sin(Claw * Mathf.PI * 2) * 1.6f : 0), 1 - Mathf.Exp(-dt * 9)); shake = Mathf.MoveTowards(shake, 0, dt * 1.4f); float s = shake * shake * 2.4f, q = t * 27;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Fwd) * Quaternion.Euler(Pitch + dip * 5 + jerk * .5f + (Mathf.PerlinNoise(q, 1) - .5f) * s * 2, (Mathf.PerlinNoise(2, q) - .5f) * s * 2, roll + (Mathf.PerlinNoise(q, 7) - .5f) * s)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 75 + (Running ? 7 : 0) - (Frozen ? 4 : 0), 1 - Mathf.Exp(-dt * 5));
            if (body) { body.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(Fwd, Up).normalized, Up)); body.speed = Speed; body.stride = Stride; body.airborne = !Grounded; body.crouch = Frozen ? 1 : 0; }
        }
    }
}
