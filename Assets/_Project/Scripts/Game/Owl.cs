using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Primoptynx, the owl with the feet of a hawk. Its wings make no sound, so its call is the only warning: then get under thick leaves, hold dead still, or leap at the last moment.
    public sealed class Owl : MonoBehaviour
    {
        public enum S { Away, Calling, Coming, Past } public S State { get; private set; } public Transform model; public Vector3 centre; public float upright = 50; public string Result { get; private set; } = ""; public int Strikes { get; private set; } public bool Threat => State is S.Calling or S.Coming; public float Left => State == S.Coming ? len - along : 1e9f;
        const float Speed = 40; float wait = 60, t, along, len, flap, claws; Vector3 a, b, c, dir = Vector3.forward; bool lost, eyed; int called; readonly int mask = ~(1 << 2); readonly Dictionary<string, Transform> B = new Dictionary<string, Transform>(); readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); Vector3 perch;
        public Vector3 At => State == S.Calling ? perch : transform.position;
        void Start() { foreach (var x in model.GetComponentsInChildren<Transform>()) { B[x.name] = x; rest[x] = x.localRotation; } gameObject.AddComponent<SkyProbe>().up = 1; Show(false); }
        void Show(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
        public void Hold(float secs) { wait = secs; if (State != S.Away) { State = S.Away; Show(false); } }
        /// <summary>Can it get at you here?</summary>
        public static bool Open(Leaper p) { var W = Canopy.I; return !CanopyRules.I.Dead && W.Den(p.Eye) < 0 && W.Cover(p.Eye) < .35f && p.Up.y > -.2f; }
        public void Call()
        {
            var p = Leaper.I; State = S.Calling; t = (CanopyRules.I.Has(1) ? 8 : 6) + (CanopyRules.I.D.young ? 2.5f : 0); Result = ""; Vector3 f = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward; perch = p.Eye + f * Random.Range(85, 120) + Vector3.up * Random.Range(14, 34); Sfx.At("owl_hoot", p.Eye + f * 40 + Vector3.up * 14, 1, 260); CanopyRules.I.OwlCalled(called++);
        }
        public bool Come()
        {
            var p = Leaper.I; Vector3 e = p.Eye; float turn = Random.Range(0, 360f); for (int i = 0; i < 40; i++)
            {
                Vector3 f = Quaternion.Euler(0, turn + i * 137.5f, 0) * Vector3.forward, from = (f + Vector3.up * Random.Range(.25f, .75f)).normalized; float far = Physics.SphereCast(e + from * 2.5f, 1.3f, from, out var h, 130, mask, QueryTriggerInteraction.Ignore) ? h.distance - 4 : 130; if (far < 62) continue;
                for (int j = 0; j < 11; j++) { Vector3 g = Quaternion.Euler(0, (j + 1) / 2 * 15 * (j % 2 == 0 ? 1 : -1), 0) * -f, o = (g + Vector3.up * .5f).normalized; if (Physics.SphereCast(e + Vector3.up * 1.6f + o * 2, 1.5f, o, out _, 75, mask, QueryTriggerInteraction.Ignore)) continue; a = e + from * far; b = e; c = e + o * 80; along = 0; len = far; lost = eyed = false; claws = 0; transform.position = a; dir = -from; State = S.Coming; Show(true); Sfx.At("owl_wings", Vector3.Lerp(e, a, .3f), .55f, 60); return true; }
            }
            return false;
        }
        public void Tick(float dt, float lo, float hi)
        {
            var p = Leaper.I; var R = CanopyRules.I; switch (State)
            {
                case S.Away: if (!R.Safe && !R.Dead && !p.Swims && (wait -= dt) < 0) Call(); break;
                case S.Calling: if ((t -= dt) > 0) break; if (!Open(p)) { Result = "hidden"; Quiet(lo, hi); if (Canopy.I.Den(p.Eye) < 0) R.Say("It has passed over. The leaves hid you."); break; } if (!Come()) { Result = "no way in"; Quiet(lo * .4f, hi * .4f); } break;
                default: Glide(dt, p, R, lo, hi); break;
            }
        }
        void Quiet(float lo, float hi) { State = S.Away; Show(false); wait = Random.Range(lo, hi); }
        void Glide(float dt, Leaper p, CanopyRules R, float lo, float hi)
        {
            along += Speed * dt; Vector3 was = transform.position, at; float left = len - along; if (State == S.Coming)
            {
                if (left > 14) { if (p.Frozen && left < 90 && left > 22) { lost = true; Result = "lost you"; } if (!Open(p)) { lost = true; Result = "hidden"; } if (!lost) b = Vector3.Lerp(b, p.Eye, 1 - Mathf.Exp(-dt * 3.2f)); } if (left < 48 && !eyed) { eyed = true; Sfx.At("owl_screech", transform.position, .9f, 160); R.OwlNear(); }
                float k = Mathf.Clamp01(along / len); at = Vector3.Lerp(a, b + Vector3.up * (lost ? 6 : .9f), k) - Vector3.up * (Mathf.Sin(k * Mathf.PI) * len * .06f); claws = Mathf.MoveTowards(claws, !lost && left < 30 ? 1 : 0, dt * 3.4f);
                if (left <= 0) { State = S.Past; along = 0; a = at; if (!lost) { Strikes++; if (Vector3.Distance(p.Eye, at) < 2.9f && Open(p)) { Result = "hit"; R.Hurt(.42f, "An owl took you from the branch.", dir); } else { Result = "missed"; R.Say("It struck where you had been."); } } else R.Say(Result == "hidden" ? "The leaves hid you, and it flew on." : "You held still, and it lost you."); }
            }
            else { float k = along / 80; claws = Mathf.MoveTowards(claws, 0, dt); at = Vector3.Lerp(a, c, k); if (k >= 1) { Quiet(lo, hi); return; } }
            Vector3 v = at - was; if (v.sqrMagnitude > 1e-6f) dir = Vector3.Slerp(dir, v.normalized, 1 - Mathf.Exp(-dt * 7)).normalized; transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, Vector3.up)); Pose(dt, State == S.Past || left > 90);
        }
        void Pose(float dt, bool beat)
        {
            foreach (var r in rest) if (r.Key != model) r.Key.localRotation = r.Value; flap += dt * (beat ? 3.4f : .9f); float w = Mathf.Sin(flap * 6.283f) * (beat ? 32 : 4), lag = Mathf.Sin(flap * 6.283f - .9f) * (beat ? 22 : 3); model.localRotation = Quaternion.Euler(Mathf.Lerp(upright, upright - 34, claws), 0, 0); model.localPosition = -(model.localRotation * centre); Vector3 ax = transform.forward, rt = transform.right;
            foreach (var s in new[] { ".L", ".R" }) { float k = Side(s); Turn("wing1" + s, ax, k * (w + 8)); Turn("wing2" + s, ax, k * lag * .5f); Turn("wing3" + s, ax, k * lag * .6f); Turn("wing4" + s, ax, k * lag * .5f); Turn("legU" + s, rt, Mathf.Lerp(-22, -62, claws)); Turn("legL" + s, rt, Mathf.Lerp(48, 8, claws)); Turn("foot" + s, rt, Mathf.Lerp(20, -35, claws)); } Turn("neck", rt, Mathf.Lerp(-20, -5, claws)); Turn("head", rt, Mathf.Lerp(-26, -5, claws)); Turn("tail1", rt, Mathf.Lerp(-14, 26, claws));
        }
        float Side(string s) => B.TryGetValue("wing1" + s, out var x) && Vector3.Dot(x.position - transform.position, transform.right) < 0 ? -1 : 1; void Turn(string n, Vector3 axis, float deg) { if (B.TryGetValue(n, out var x)) x.Rotate(axis, deg, Space.World); }
    }
}
