using UnityEngine;

namespace Prehistoric
{
    // You as an owl. In the air you go where you look; without beating your wings you are silent and sink slowly, beating them is fast, climbs and is heard.
    // The owl keeps clear of trunks and limbs by itself. A: to the branch you look at, or the strike at what you look at.
    public sealed class Flier : MonoBehaviour
    {
        public enum S { Perched, Flying, Landing } public S State { get; private set; } public static Flier I { get; private set; } public Camera cam; public OwlBody body; public bool Locked; public float Yaw, Pitch, Stamina = 1, Shake, Near; public float Speed { get; private set; } public float Noise { get; private set; } public bool Listening { get; private set; } public bool Beating { get; private set; } public bool Striking { get; private set; } public bool Edge { get; private set; } public Vector3 Vel { get; private set; } public Vector3 Perch { get; private set; }
        public bool HasPerch { get; private set; } public Vector3 PerchAt { get; private set; } public int PerchIx { get; private set; } = -1; public OwlTarget Target { get; private set; } public OwlTarget[] targets = new OwlTarget[0]; public int? only; /* the one perch the story asks for is found from further away */ public bool Full; /* carries something */
        public System.Action TookOff, Landed, Missed, Brushed; public System.Action<float> Bumped; public System.Action<OwlTarget> Caught; public Vector3 Eye => pos; public Vector3 Look => Quaternion.Euler(Pitch, Yaw, 0) * Vector3.forward; public Vector3 Dir => dir; public float Height { get; private set; }
        Vector3 pos, dir = Vector3.forward, n = Vector3.up, p0, v0, p1, detour; float s, landT, landLen, strikeT, climb, daze, roll, yawWas, puff, fov = 80, bob, free; int tick; readonly int mask = ~(1 << 2); public const float Tall = 4.9f;
        void Awake() => I = this;
        public void Place(Vector3 foot, Vector3 up, Vector3 look) { State = S.Perched; Perch = foot; n = up; pos = foot + Vector3.up * Tall; Face(look); dir = look.normalized; s = 0; Vel = Vector3.zero; Striking = false; Feet(0); body.fold = 1; body.Snap(); PerchIx = OwlLand.I.perches.Nearest(foot, 3); }
        public void Face(Vector3 d) { Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; Pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
        public void Soft(Vector3 at, float k) { Vector3 d = at - pos; Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, k); Pitch = Mathf.Lerp(Pitch, -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg, k); }
        void Feet(float k) => body.claws = k;
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; var look = Locked ? Vector2.zero : Pad.Look; var mv = Locked ? Vector2.zero : Pad.Move; float slow = State == S.Perched ? .8f : 1; Yaw += look.x + mv.x * 82 * slow * dt; Pitch = Mathf.Clamp(Pitch - look.y - mv.y * 48 * slow * dt, -75, 80);
            puff = Mathf.MoveTowards(puff, 0, dt); Listening = State == S.Perched && !Locked && Pad.Freeze; if ((tick++ & 1) == 0) Seek(); if (State == S.Perched) Sit(dt); else if (State == S.Landing) Land(dt); else Fly(dt);
            Noise = State != S.Flying ? 0 : Striking ? .12f : Beating ? 1 : puff > 0 ? .35f : s > 100 ? .4f : .07f; Height = pos.y - OwlLand.Y(pos.x, pos.z);
        }
        // ---------------------------------------------------------------- what the eye rests on
        void Seek()
        {
            Target = null; if (Locked || State == S.Landing) { HasPerch = false; return; } Vector3 f = Look; float bs = 1e9f; if (!Striking && !Full) foreach (var t in targets) { if (!t || !t.isActiveAndEnabled || !t.Open) continue; Vector3 d = t.At - pos; float l = d.magnitude; if (l > t.Far || l < 3) continue; float a = Vector3.Angle(f, d); if (a > 26 || a * .5f + l * .1f > bs) continue; if (Physics.Linecast(pos, t.At + Vector3.up, out var h, mask, QueryTriggerInteraction.Ignore) && (h.point - t.At).magnitude > 6) continue; bs = a * .5f + l * .1f; Target = t; }
            float far = State == S.Perched ? 120 : 105; int best = -1, was = HasPerch ? PerchIx2 : -1; bs = 1e9f; var D = OwlLand.I.perches; void Try(int i, float reach, float wide) { Vector3 q = D.p[i] + Vector3.up * 3, d = q - pos; float l = d.magnitude; if (l > reach || l < 11) return; float a = Vector3.Angle(f, d); if (a > wide) return; float c = a + l * .06f - (i == was ? 3 : 0) - (i == only ? 12 : 0); if (c > bs) return; if (Physics.Linecast(pos + f * 1.5f, q, mask, QueryTriggerInteraction.Ignore)) return; bs = c; best = i; }
            D.Each(pos + f * far * .5f, far * .56f, i => Try(i, far, 13)); if (only.HasValue) Try(only.Value, 170, 20); HasPerch = best >= 0; PerchIx2 = best; if (best >= 0) PerchAt = D.p[best];
        }
        int PerchIx2 = -1;
        // ---------------------------------------------------------------- on a branch
        void Sit(float dt)
        {
            Speed = 0; Stamina = Mathf.Min(1, Stamina + dt * .22f); Vel = Vector3.zero; Vector3 want = Perch + Vector3.up * (Tall + Mathf.Sin(Time.time * 1.5f) * .03f); pos = Vector3.Lerp(pos, want, 1 - Mathf.Exp(-dt * 9)); body.fold = 1; body.beat = 0; Feet(0); if (!Locked && Pad.Jump) Off();
        }
        public void Off()
        {
            State = S.Flying; Vector3 f = Look; if (f.y < -.3f) f.y = -.3f; dir = (f + Vector3.up * .22f).normalized; // never straight into the branch it stands on
            for (int i = 0; i < 9; i++) { Vector3 q = Quaternion.AngleAxis((i + 1) / 2 * 22 * (i % 2 == 0 ? 1 : -1), Vector3.up) * dir; if (Physics.SphereCast(pos + Vector3.up, 1.5f, q, out _, 24, mask, QueryTriggerInteraction.Ignore)) continue; dir = q; break; }
            s = 48; puff = .5f; climb = .3f; body.fold = 0; HasPerch = false; PerchIx = -1; TookOff?.Invoke();
        }
        void Settle() { State = S.Perched; Speed = s = 0; Striking = false; Feet(0); Landed?.Invoke(); }
        void Land(float dt)
        {
            landT += dt / landLen; float k = Mathf.Clamp01(landT), k2 = k * k, k3 = k2 * k; Vector3 was = pos; pos = p0 * (2 * k3 - 3 * k2 + 1) + v0 * (k3 - 2 * k2 + k) + p1 * (3 * k2 - 2 * k3) + Vector3.up * (4 * (k3 - k2)); Vel = (pos - was) / dt; Speed = Vel.magnitude; if (Vel.sqrMagnitude > 1) dir = Vel.normalized; Feet(k > .55f ? 1 : 0); body.beat = k > .5f ? .8f : .1f; if (k >= 1) Settle();
        }
        // ---------------------------------------------------------------- in the air
        bool Clear(Vector3 d, float l, float r = 3.1f) => !Physics.SphereCast(pos, r, d, out _, l, mask, QueryTriggerInteraction.Ignore);
        void Fly(float dt)
        {
            bool brake = !Locked && Pad.Freeze; Beating = !Locked && Pad.Run && Stamina > .02f && !Striking; Stamina = Mathf.Clamp01(Stamina + dt * (Beating ? -.055f : .05f)); daze -= dt; climb -= dt; free += dt; Vector3 want = Look;
            if (Striking)
            {
                strikeT += dt; var t = Target0; if (!t || !t.isActiveAndEnabled || !t.Open || strikeT > 1.5f) { Striking = false; Feet(0); climb = .8f; Missed?.Invoke(); }
                else
                {
                    Vector3 to = t.At + Vector3.up * 1.1f - pos; float l = to.magnitude; Soft(t.At + Vector3.up, 1 - Mathf.Exp(-dt * 6)); dir = Vector3.RotateTowards(dir, to / l, dt * 5.5f, 0).normalized; s = Mathf.MoveTowards(s, 86, dt * 120); Feet(1); body.beat = 0;
                    if (l < s * dt + t.Wide) { Striking = false; climb = 1.2f; s = Mathf.Min(s, 64); if (t.Struck()) Full = true; Feet(Full ? 1 : 0); Caught?.Invoke(t); dir = (Vector3.ProjectOnPlane(dir, Vector3.up).normalized + Vector3.up * .25f).normalized; Pitch = Mathf.Min(Pitch, 5); }
                    else if (strikeT > .35f && Vector3.Dot(dir, to) < 0) { Striking = false; Feet(0); climb = .8f; Missed?.Invoke(); }
                    Step(dt, 0); return;
                }
            }
            else Feet(Full ? 1 : 0);
            // the owl itself keeps clear of what is in the way
            if (daze > 0) want = dir; float ahead = Mathf.Clamp(s * .6f, 20, 62); if (daze <= 0 && !Clear(want, ahead)) { float bw = 1e9f; Vector3 b = want; for (int r = 1; r <= 4; r++) { for (int q = 0; q < 8; q++) { float a = q * .785f; Vector3 rt = Vector3.Cross(Vector3.up, want).normalized, up = Vector3.Cross(want, rt), g = (want + (rt * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Tan(r * 11 * Mathf.Deg2Rad)).normalized; float w = r * 11 + Vector3.Angle(g, detour == Vector3.zero ? g : detour) * .25f + (Mathf.Sin(a) < -.2f && pos.y < 14 ? 30 : 0); if (w < bw && Clear(g, ahead)) { bw = w; b = g; } } if (bw < 1e8f) break; } detour = b; want = b; } else detour = Vector3.zero;
            // the edge of the hunting ground, and not too high
            Vector3 flat = new Vector3(pos.x, 0, pos.z); float over = flat.magnitude - OwlLand.I.half; Edge = over > 0; if (Edge) { want = Vector3.Slerp(want, -flat.normalized, Mathf.Clamp01(over / 60)).normalized; if (over > 30) Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-flat.x, -flat.z) * Mathf.Rad2Deg, dt * 1.5f); } if (pos.y > 250) want.y = Mathf.Min(want.y, -.05f); if (climb > 0) want.y = Mathf.Max(want.y, .18f);
            dir = Vector3.Slerp(dir, want.normalized, 1 - Mathf.Exp(-dt * (detour != Vector3.zero ? 5 : brake ? 4 : 3))).normalized; float aim = brake ? 30 : Beating ? 104 : 64; s = Mathf.Lerp(s, aim, 1 - Mathf.Exp(-dt * (Beating ? 1.3f : brake ? 1.5f : .45f))) - dir.y * 52 * dt * (Beating ? .35f : 1); s = Mathf.Clamp(s, 22, 140); body.beat = Beating || puff > 0 || climb > 0 ? 1 : brake ? .5f : 0;
            float sink = Beating || climb > 0 ? -5 : brake ? 9 : 4.5f; if (s < 40 && !Beating && !brake && climb <= 0) sink += (40 - s) * .9f; Step(dt, sink);
            if (Locked || State != S.Flying) return; if (Pad.Jump && free > .25f) { if (Target) { Striking = true; strikeT = 0; Target0 = Target; } else if (HasPerch) { State = S.Landing; landT = 0; p0 = pos; PerchIx = PerchIx2; Perch = PerchAt; n = Vector3.up; p1 = Perch + Vector3.up * Tall; float l = (p1 - p0).magnitude; landLen = Mathf.Clamp(l / Mathf.Max(s * .8f, 46), .45f, 2.4f); v0 = Vel.normalized * Mathf.Min(Vel.magnitude * landLen, l * 1.3f); HasPerch = false; } }
        }
        OwlTarget Target0;
        void Step(float dt, float sink)
        {
            Vel = dir * s - Vector3.up * sink; Vector3 d = Vel * dt; float l = d.magnitude; for (int i = 0; i < 3 && l > 1e-4f; i++)
            {
                if (!Physics.SphereCast(pos, 1.5f, d / l, out var h, l + .15f, mask, QueryTriggerInteraction.Ignore)) { pos += d; break; } float into = -Vector3.Dot(d / l, h.normal); pos += d / l * Mathf.Max(0, h.distance - .15f); bool floor = h.normal.y > .55f;
                if (floor && !Striking) { if (s < 36 && !Full || s < 30) { Perch = h.point; PerchIx = -1; n = Vector3.up; Settle(); return; } dir = Vector3.ProjectOnPlane(dir, h.normal).normalized; dir.y = Mathf.Max(dir.y, .02f); s *= 1 - dt * .6f; climb = Mathf.Max(climb, .25f); if (Pitch > 4) Pitch = Mathf.Lerp(Pitch, 4, dt * 5); }
                else if (into > .62f && s > 52 && daze <= 0) { Bumped?.Invoke(s); s *= .4f; daze = .45f; Shake = .7f; Striking = false; dir = (Vector3.ProjectOnPlane(dir, h.normal).normalized + h.normal * .5f + Vector3.up * .2f).normalized; climb = .6f; }
                else { dir = (Vector3.ProjectOnPlane(dir, h.normal).normalized + h.normal * .12f).normalized; s *= 1 - dt * 1.2f; if (Time.time > brush) { brush = Time.time + .8f; Brushed?.Invoke(); } } d = Vector3.ProjectOnPlane(d * Mathf.Clamp01(1 - h.distance / l), h.normal); l = d.magnitude;
            }
            if (pos.y < OwlLand.I.level + 2.6f) { pos.y = OwlLand.I.level + 2.6f; dir.y = Mathf.Max(dir.y, .1f); } Speed = Vel.magnitude;
        }
        float brush, clear, show;
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; float rate = Mathf.DeltaAngle(yawWas, Yaw) / Mathf.Max(dt, .001f); yawWas = Yaw; roll = Mathf.Lerp(roll, State == S.Flying ? Mathf.Clamp(-rate * .11f, -13, 13) : 0, 1 - Mathf.Exp(-dt * 3.5f)); Shake = Mathf.MoveTowards(Shake, 0, dt * 1.6f); bob = Mathf.Lerp(bob, State == S.Flying ? -body.Stroke * body.beat * .35f : 0, 1 - Mathf.Exp(-dt * 12)); fov = Mathf.Lerp(fov, Listening ? 58 : 78 + Mathf.Clamp((Speed - 64) * .12f, -2, 7), 1 - Mathf.Exp(-dt * 4));
            transform.position = pos; clear = Mathf.Lerp(clear, Held || OwlRules.I.Ending ? 0 : State == S.Perched ? Listening ? 62 : 46 : 20, 1 - Mathf.Exp(-dt * 3)); Shader.SetGlobalFloat("_PsClear", clear); if (!cam.enabled || Held) return; Vector3 j = Random.insideUnitSphere * Shake * .35f; cam.transform.SetPositionAndRotation(pos + Vector3.up * bob + j, Quaternion.Euler(Pitch, Yaw, roll)); cam.fieldOfView = fov;
            // your own body hangs under and a little before your eyes: wings at the sides, feet when they strike
            Vector3 f = State == S.Perched ? Quaternion.Euler(0, Yaw, 0) * Vector3.forward : Vector3.Slerp(dir, Look, .5f); var q = Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, roll * 2); bool reach = Striking && strikeT > .05f || Full && State == S.Flying; show = Mathf.MoveTowards(show, Striking ? 1 : reach ? .8f : 0, dt * (reach ? 4 : 7)); body.reach = 55 * show; body.transform.SetPositionAndRotation(pos + q * (State == S.Perched ? new Vector3(0, -3.1f, -2.6f) : Vector3.Lerp(new Vector3(0, -3.4f, .7f), new Vector3(0, -.6f, -1), Mathf.SmoothStep(0, 1, show))), q);
        }
        /// <summary>The story moves the eye.</summary>
        public bool Held;
    }
}
