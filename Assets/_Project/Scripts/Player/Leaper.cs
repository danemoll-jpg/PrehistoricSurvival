using UnityEngine;

namespace Prehistoric
{
    // The little primate: climbs like the Climber, and above all leaps. It always knows the best place to land near where it looks; A takes it exactly there, hands first. A in the air grabs what is near.
    public sealed class Leaper : Climber
    {
        public static new Leaper I { get; private set; } public const float Reach = 44; public bool HasTarget { get; private set; } public Vector3 Target { get; private set; } public Vector3 TargetUp { get; private set; } public bool Aimed { get; private set; } public bool Swims { get; private set; } public int Leaps { get; private set; } public float Far { get; private set; } public System.Action<bool> Wet; public System.Action Grabbed;
        public float Range => Reach * leg * (Swims ? .4f : Mathf.Lerp(.72f, 1, Stamina * 2)); Vector3 from, v0; float T, tt; readonly (float s, int i)[] best = new (float, int)[4]; int tick;
        protected override bool Guides => false;
        protected override void Awake() { base.Awake(); I = this; grip = true; walk = 10; run = 28; }
        protected override void Update() { if (Time.deltaTime > 0 && (tick++ & 1) == 0) Seek(); base.Update(); }
        public new void Place(Vector3 p, Vector3 fwd) { Aimed = Swims = HasTarget = false; base.Place(p, fwd); }

        // ---------------------------------------------------------------- where to
        Vector3 Hands => transform.position + Up * .5f;
        Vector3 Solve(Vector3 a, Vector3 b, out float t) { Vector3 d = b - a; t = Mathf.Clamp(d.magnitude / 37, .28f, 1.35f); while (t < 1.4f && d.y / t + gravity * t * .5f < 5) t += .03f; /* always up and off the limb first */ return d / t + Vector3.up * (gravity * t * .5f); }
        bool Free(Vector3 a, Vector3 b)
        {
            Vector3 v = Solve(a, b, out float t), p = a; for (int i = 1; i <= 7; i++) { float s = t * i / 7 * .97f; Vector3 q = a + v * s - Vector3.up * (gravity * s * s * .5f), d = q - p; float l = d.magnitude; if (l > .01f && Physics.SphereCast(p, .22f, d / l, out var h, l, mask, QueryTriggerInteraction.Ignore) && (h.point - b).sqrMagnitude > 5) return false; p = q; } return true;
        }
        void Seek()
        {
            if (Locked || Aimed || !(Grounded || Swims) || !Canopy.I) { HasTarget = false; return; } Vector3 e = Eye, f = cam.transform.forward; float r = Range; float keep = 1e9f; if (HasTarget) { Vector3 d = Target - e; float a = Vector3.Angle(f, d); if (d.magnitude < r && d.magnitude > 4.5f && a < 13) keep = a; }
            // what the eye rests on
            if (Physics.SphereCast(e + f * .8f, .28f, f, out var h, r, mask, QueryTriggerInteraction.Ignore) && h.distance > 4 && h.normal.y > -.45f && Name(h) != "litter" && Ok(h.point, h.normal)) { Set(h.point, h.normal); return; }
            // or the best hold near it
            var D = Canopy.I.perches; for (int i = 0; i < best.Length; i++) best[i] = (1e9f, -1); D.Each(e + f * (r * .5f), r * .56f, i => { Vector3 d = D.p[i] - e; float l = d.magnitude; if (l < 4.5f || l > r || D.n[i].y < -.3f) return; float a = Vector3.Angle(f, d); if (a > 17) return; float s = a + l * .05f - D.n[i].y * 2; for (int k = 0; k < best.Length; k++) if (s < best[k].s) { for (int m = best.Length - 1; m > k; m--) best[m] = best[m - 1]; best[k] = (s, i); break; } });
            foreach (var (s, i) in best) { if (i < 0) break; if (keep < s - 2) break; if (Ok(D.p[i], D.n[i])) { Set(D.p[i], D.n[i]); return; } } if (keep < 1e8f && Ok(Target, TargetUp)) return; HasTarget = false;
        }
        bool Ok(Vector3 p, Vector3 n) { Vector3 a = Hands, d = p - a; if (d.y > 19 * leg || Grounded && Vector3.Dot(d.normalized, Up) < -.8f) return false; return Free(a, p + n * .35f); }
        void Set(Vector3 p, Vector3 n) { Target = p; TargetUp = n; HasTarget = true; }

        // ---------------------------------------------------------------- through the air
        protected override void Leap(Vector2 mv)
        {
            Swims = false; Leaps++; if (!HasTarget) { base.Leap(mv); return; } from = Hands; v0 = Solve(from, Target + TargetUp * .1f, out T); Far = (Target - from).magnitude; tt = 0; Aimed = true; Grounded = false; air = 0; vel = v0; Stamina = Mathf.Max(0, Stamina - .05f - Far * .0016f); transform.position = from; HasTarget = false; Jumped?.Invoke();
        }
        protected override void Fly(float dt)
        {
            float level = Canopy.I ? Canopy.I.level : -1e9f; if (Swims) { Swim(dt, level); return; }
            if (Aimed)
            {
                air += dt; tt += dt; Vector3 p = transform.position, q = from + v0 * tt - Vector3.up * (gravity * tt * tt * .5f), d = q - p; float l = d.magnitude; vel = v0 - Vector3.up * (gravity * tt); Speed = vel.magnitude; Up = Vector3.Slerp(Up, Vector3.Slerp(Vector3.up, TargetUp, Mathf.Clamp01(tt / T * 1.6f - .6f)), 1 - Mathf.Exp(-dt * 5));
                if (tt > .10f && l > 1e-4f && Physics.SphereCast(p - d / l * .1f, .24f, d / l, out var h, l + .1f, mask, QueryTriggerInteraction.Ignore)) { Aimed = false; Catch(h.point, h.normal, Name(h)); return; }
                if (tt >= T) { Aimed = false; if (Physics.SphereCast(Target + TargetUp * 1.4f, .16f, -TargetUp, out h, 2.6f, mask, QueryTriggerInteraction.Ignore)) { Catch(h.point, h.normal, Name(h)); return; } } transform.position = q; if (q.y < level) { Aimed = false; Dive(level); } return;
            }
            // a hold within arm's reach can still be grabbed on the way down
            if (!Locked && Pad.Jump && air > .12f) { var D = Canopy.I.perches; int i = D.Nearest(transform.position + vel * .08f, 11); if (i >= 0 && !Physics.Linecast(transform.position, D.p[i] + D.n[i] * .6f, mask, QueryTriggerInteraction.Ignore)) { from = transform.position; Target = D.p[i]; TargetUp = D.n[i]; v0 = Solve(from, Target + TargetUp * .1f, out T); tt = 0; Aimed = true; Grabbed?.Invoke(); return; } }
            base.Fly(dt); if (!Grounded && transform.position.y < level) Dive(level);
        }
        void Dive(float level) { Swims = true; Grounded = false; vel = Vector3.zero; var p = transform.position; p.y = level - .25f; transform.position = p; Up = Vector3.up; Wet?.Invoke(true); }
        void Swim(float dt, float level)
        {
            Up = Vector3.Slerp(Up, Vector3.up, 1 - Mathf.Exp(-dt * 6)); if (!Locked && Pad.Jump && HasTarget) { Leap(Vector2.up); Wet?.Invoke(false); return; } var mv = Locked ? Vector2.zero : Pad.Move; Vector3 f = Vector3.ProjectOnPlane(Fwd, Vector3.up).normalized, want = (f * mv.y + Vector3.Cross(Vector3.up, f) * mv.x) * (Pad.Run ? 9.5f : 7); vel = Vector3.MoveTowards(vel, want, 30 * dt); Speed = vel.magnitude; Vector3 p = transform.position; p.y = Mathf.MoveTowards(p.y, level - .25f + Mathf.Sin(Time.time * 2.2f) * .05f, dt * 3); float l = Speed * dt;
            if (l > 1e-4f && Physics.SphereCast(p + Vector3.up * .35f, .28f, vel / Speed, out var h, l + .35f, mask, QueryTriggerInteraction.Ignore)) { Swims = false; Wet?.Invoke(false); Catch(h.point, h.normal, Name(h)); return; } p += vel * dt; transform.position = p; if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 1.75f, mask, QueryTriggerInteraction.Ignore)) { Swims = false; Wet?.Invoke(false); Catch(h.point, h.normal, Name(h)); }
        }
        void LateUpdate() { if (Grounded && Ground == "litter" && Canopy.I && transform.position.y < Canopy.I.level - .75f) Dive(Canopy.I.level); }
    }
}
