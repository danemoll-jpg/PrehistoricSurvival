using UnityEngine;

namespace Prehistoric
{
    // Maiopatagium: climbs like the others, and glides on the skin between its arms and legs. You fly where you look. Diving gives speed, climbing costs it, and the ring shows where this flight ends.
    // The horizon always stays level: on a trunk the head turns freely while the feet hold on.
    public sealed class Glider : Climber
    {
        public static new Glider I { get; private set; } public bool Open { get; private set; } public bool Flying => !Grounded; public Vector3 Look { get; private set; } = Vector3.forward; public float AirTime => air; public bool RingOn { get; private set; } public Vector3 RingAt { get; private set; } public bool RingLow { get; private set; } /* it would end on the ground or in the water */ public int Glides; public float Longest; public GlideBody own; public GameObject paws; public Vector3 seat = new Vector3(0, -.42f, .05f); public System.Action Opened, Splashed; public bool Steep => Grounded && Up.y < .55f; public float YawNow => yaw; public float PitchNow => pitch;
        float ease, yaw, pitch, bank, spin, q0t, flap, loose; Quaternion q0 = Quaternion.identity; Vector3 from; int beat; Vector3 eyeUp = Vector3.up; float bobbing; const float G = 40; GlideLand L => GlideLand.I;
        protected override bool Guides => false;
        protected override void Awake() { base.Awake(); I = this; grip = true; walk = 11; run = 30; }
        public new void Place(Vector3 p, Vector3 to) { base.Place(p, to); vel = Vector3.zero; Open = false; if (to.sqrMagnitude > .01f) Face(to); q0t = 0; air = 0; eyeUp = Up; View(1); }
        /// <summary>On the bark at a place for the feet, looking somewhere.</summary>
        public void Cling(Vector3 p, Vector3 n, Vector3 to) { Place(p + n * .1f, to); Up = n; transform.position = p; if (Physics.Raycast(p + n * 2, -n, out var h, 4, mask, QueryTriggerInteraction.Ignore)) { transform.position = h.point; Up = h.normal; on = h.collider.transform; Ground = Name(h); } Grounded = true; eyeUp = Up; lastSafe = transform.position; View(1); }
        void Face(Vector3 d) { d.Normalize(); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = -Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg; Look = d; }
        public new void Aim(Vector3 at) => Face(at - Eye);
        /// <summary>Something hits you: you lose your hold and fall for a moment before the skin opens again.</summary>
        public void Knock(Vector3 push, float time) { Grounded = false; vel = push; air = 0; Open = false; loose = time; grabWait = .5f; transform.position += push.normalized * .8f; from = transform.position; }
        public Vector3 Safe => lastSafe;

        protected override void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f); if (dt <= 0) return; var look = Locked ? Vector2.zero : Pad.Look; Vector2 mv = Locked ? Vector2.zero : Pad.Move; yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, -80, 80); float turn = look.x; if (ease > 0) { ease -= dt; if (look.sqrMagnitude > .002f) ease = 0; else pitch = Mathf.Lerp(pitch, -46, 1 - Mathf.Exp(-dt * 5)); } /* after landing the eyes go up the trunk, not into the bark */ if (!Grounded) { yaw += mv.x * 75 * dt; turn += mv.x * 75 * dt; } spin = Mathf.Lerp(spin, Mathf.Clamp(turn / dt / 90, -1, 1), 1 - Mathf.Exp(-dt * 5)); Look = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            Frozen = !Locked && Pad.Freeze && Grounded; if (Frozen) mv = Vector2.zero; Running = Pad.Run && mv.sqrMagnitude > .1f && Stamina > .02f && Grounded; Stamina = Mathf.Clamp01(Stamina + dt * (Running ? -.07f : .2f));
            if (Grounded)
            {
                Vector3 f, r = Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.right, Up).normalized; if (Steep) { f = Vector3.ProjectOnPlane(Vector3.up, Up).normalized * (Look.y < -.45f ? -1 : 1); } else f = Vector3.ProjectOnPlane(Look + Quaternion.Euler(0, yaw, 0) * Vector3.forward * .5f, Up).normalized; if (r.sqrMagnitude < .1f) r = Vector3.Cross(Up, f);
                Vector3 want = (f * mv.y + r * mv.x) * (Running ? run : walk) * (Steep ? .9f : 1); Fwd = Vector3.Slerp(Fwd, Steep && want.sqrMagnitude > 1 ? want.normalized : f, 1 - Mathf.Exp(-dt * 10)); if (!Steep) want = Balance(want, dt); vel = Vector3.ProjectOnPlane(Vector3.MoveTowards(vel, want, 120 * dt), Up); Speed = vel.magnitude;
                if (!Locked && Pad.Jump) Leap(mv); else { float left = Speed * dt; int n = Mathf.Clamp(Mathf.CeilToInt(left / .22f), 1, 8); for (int i = 0; i < n && Grounded; i++) Crawl(dt / n); }
            }
            else Fly(dt);
            if ((beat++ & 3) == 0) Foresee(); Vel = vel; View(dt);
        }

        // ---------------------------------------------------------------- the flight; the ring uses the same rules
        Vector3 Push(Vector3 look) { Vector3 f = look; f.y = Mathf.Clamp(f.y, -.8f, .25f); return f.normalized * 31 + Vector3.up * 9 + Up * 5; }
        bool Away => Vector3.Dot(Look, Up) > (Steep ? .12f : -.75f);
        void Step(ref Vector3 v, Vector3 p, Vector3 look, bool open, float dt)
        {
            if (!open) { v += Vector3.down * (62 * dt); v *= 1 - .2f * dt; if (v.y < -85) v.y = -85; return; } float s = Mathf.Max(v.magnitude, 4); Vector3 d = v / s, to = look; const float Best = -.27f; if (to.y > Best) { float k = Mathf.InverseLerp(30, 46, s); Vector3 h = new Vector3(to.x, 0, to.z).normalized; float y = Mathf.Lerp(Best, Mathf.Min(to.y, .6f), k); to = h * Mathf.Sqrt(1 - y * y) + Vector3.up * y; } to = Assist(p, to);
            d = Vector3.RotateTowards(d, to, 125 * Mathf.Deg2Rad * Mathf.Clamp(s / 36, .4f, 1.2f) * dt, 0); float drag = .004f * s * s + 8100 / Mathf.Max(s * s, 250); s += (-d.y * G - drag) * dt; v = d * Mathf.Clamp(s, 12, 86);
        }
        /// <summary>A trunk close to the line of flight draws you a little towards it, so that you do not miss it by a hand's breadth.</summary>
        Vector3 Assist(Vector3 p, Vector3 to)
        {
            if (!L) return to; Vector2 a = new Vector2(to.x, to.z); float flat = a.magnitude; if (flat < .2f) return to; a /= flat; float best = 1e9f, turn = 0; for (int t = 0; t < L.trunks.Length; t++) { float dx = L.trunks[t].x - p.x, dz = L.trunks[t].z - p.z; if (dx * dx + dz * dz > 8100) continue; Vector3 m = L.Mid(t, p.y - 8); Vector2 q = new Vector2(m.x - p.x, m.z - p.z); float l = q.magnitude; if (l < L.thick[t] + 1 || l > 84 || p.y - l * .3f < L.trunks[t].y + 6 || p.y > L.trunks[t].y + 145) continue; float an = Vector2.SignedAngle(a, q / l), lim = 7 + 140 / l; if (Mathf.Abs(an) > lim) continue; if (l + Mathf.Abs(an) * 2 < best) { best = l + Mathf.Abs(an) * 2; turn = an; } }
            return best > 1e8f ? to : Quaternion.AngleAxis(-turn * .8f, Vector3.up) * to;
        }
        void Foresee()
        {
            RingOn = false; if (Locked || Grounded && (!Away || Ground == "litter" && Up.y > .5f)) return; Vector3 p = Body(transform.position), v = Grounded ? Push(Look) : vel; float t = Grounded ? 0 : air, d = .09f; for (int i = 0; i < 110; i++) { t += d; Step(ref v, p, Look, t > .22f && (Grounded || loose <= 0), d); Vector3 q = p + v * d; if (q.y < (L ? L.Surf(q) : -1e9f)) { RingOn = RingLow = true; RingAt = q; return; } if (i > 1 && Physics.Linecast(p, q, out var h, mask, QueryTriggerInteraction.Ignore)) { RingOn = true; RingAt = h.point; RingLow = Name(h) == "litter"; return; } p = q; }
        }
        Vector3 Body(Vector3 p) => p + Up * .5f;

        protected override void Leap(Vector2 mv)
        {
            if (!Away) { Vector3 n = Steep ? new Vector3(Up.x, 0, Up.z).normalized : Look; q0 = cam.transform.rotation; q0t = 1; Face((n + Vector3.down * .15f).normalized); } vel = Push(Look); if (Ground == "litter" && Up.y > .5f) vel = new Vector3(vel.x * .5f, 24, vel.z * .5f); transform.position += Up * .5f; from = transform.position; Grounded = false; Open = false; air = 0; loose = 0; grabWait = .22f; Stamina = Mathf.Max(0, Stamina - .05f); Glides++; Jumped?.Invoke();
        }
        protected override void Fly(float dt)
        {
            air += dt; grabWait -= dt; loose -= dt; Up = Vector3.Slerp(Up, Vector3.up, 1 - Mathf.Exp(-dt * 6)); bool want = air > .22f && loose <= 0 && !(!Locked && Pad.Freeze); if (want && !Open) Opened?.Invoke(); Open = want; Vector3 p = transform.position + Vector3.up * .3f; Step(ref vel, p, Look, Open, dt); Speed = vel.magnitude; float l = Speed * dt; Vector3 d = vel / Mathf.Max(Speed, .01f); Fwd = Vector3.ProjectOnPlane(d, Up).normalized;
            // it spreads out to brake just before it lands
            if (Open && Speed > 30 && Physics.SphereCast(p, .4f, d, out var soon, Speed * .28f, mask, QueryTriggerInteraction.Ignore)) { vel = d * Mathf.MoveTowards(Speed, 27, 130 * dt); l = vel.magnitude * dt; }
            if (Physics.SphereCast(p - d * .2f, grabWait > 0 ? .15f : .45f, d, out var h, l + .25f, mask, QueryTriggerInteraction.Ignore) && (grabWait <= 0 || Vector3.Dot(h.normal, Up) < .3f && h.distance > .6f)) { on = h.collider.transform; Longest = Mathf.Max(Longest, new Vector2(h.point.x - from.x, h.point.z - from.z).magnitude); Open = false; Vector3 keep = Look; Catch(h.point, h.normal, Name(h)); vel *= .4f; if (h.normal.y > -.2f) lastSafe = h.point; Look = keep; if (h.normal.y < .55f && Vector3.Dot(keep, h.normal) < -.3f) ease = .8f; return; }
            transform.position += vel * dt; if (L && transform.position.y < L.Surf(transform.position)) Splashed?.Invoke();
        }

        // ---------------------------------------------------------------- the eyes, always level
        void View(float dt)
        {
            float sp = Grounded ? Speed : 0, was = stride; stride += sp * dt / (Running ? 3.4f : 1.6f); if (Mathf.Floor(stride * 2) != Mathf.Floor(was * 2)) Stepped?.Invoke(sp); bobbing = Mathf.Lerp(bobbing, Mathf.Clamp01(sp / 10), 1 - Mathf.Exp(-dt * 8)); dip = Mathf.MoveTowards(dip, 0, dt * 1.3f); eyeUp = Vector3.Slerp(eyeUp, Up, 1 - Mathf.Exp(-dt * (Grounded ? 8 : 4))).normalized; float ph = stride * Mathf.PI * 2, t = Time.time;
            Vector3 foot = transform.position, eye = foot + eyeUp * (Mathf.Lerp(Steep ? 1.05f : .78f, .5f, Frozen ? .3f : 0) - dip + Mathf.Sin(ph * 2) * .025f * bobbing) + Vector3.up * (Steep ? .35f : 0), a = foot + Up * .45f; Vector3 go = eye - a; if (go.sqrMagnitude > 1e-4f && Physics.SphereCast(a, .1f, go.normalized, out var h, go.magnitude, mask, QueryTriggerInteraction.Ignore)) eye = a + go.normalized * h.distance;
            bank = Mathf.Lerp(bank, Grounded ? 0 : -spin * 16, 1 - Mathf.Exp(-dt * 4)); shakeNow = Mathf.MoveTowards(shakeNow, 0, dt * 1.4f); float s = shakeNow * shakeNow * 3, n = t * 27; var q = Quaternion.Euler(pitch + (Mathf.PerlinNoise(n, 1) - .5f) * s * 2, yaw + (Mathf.PerlinNoise(2, n) - .5f) * s * 2, bank + (Mathf.PerlinNoise(n, 7) - .5f) * s); if (q0t > 0) { q0t = Mathf.Max(0, q0t - dt * 2.6f); q = Quaternion.Slerp(q, q0, Mathf.SmoothStep(0, 1, q0t)); }
            cam.transform.SetPositionAndRotation(eye, q); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 76 + (Running ? 5 : 0) + (Grounded ? 0 : Mathf.Clamp(Speed - 35, 0, 40) * .3f), 1 - Mathf.Exp(-dt * 4));
            if (paws && paws.activeSelf != Grounded) paws.SetActive(Grounded);
            if (own) { own.Show(!Grounded && air > .1f); Vector3 d = Grounded ? Fwd : vel.sqrMagnitude > 1 ? vel.normalized : Look; var br = Quaternion.LookRotation(Grounded ? Fwd : d, Grounded ? Up : Quaternion.AngleAxis(bank * 1.6f, d) * Vector3.up); own.transform.SetPositionAndRotation(Grounded ? foot : eye + br * seat, br); own.fold = Grounded ? 1 : Open ? 0 : .8f; own.speed = Grounded ? Speed : 0; own.stride = stride; own.wind = Grounded ? 0 : Speed; }
        }
        float shakeNow; public new float Shake { set => shakeNow = Mathf.Max(shakeNow, value); }
    }
}
