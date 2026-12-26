using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // The great eagle over the ape's forest. It circles first, and you hear it; then it screams and comes down through a gap in the leaves. Close to the trunk, under a limb or hanging below a branch it cannot get you.
    public sealed class BigEagle : MonoBehaviour
    {
        public enum S { Away, Circle, Dive, Past } public Transform model; public Vector3 centre; public S State { get; private set; } public string Result { get; private set; } = ""; public int Dives, Hits; public Vector3 At => transform.position; public float Fear => State == S.Circle ? .45f : State == S.Dive ? 1 : 0;
        const float Fast = 62; float wait = 1e6f, t, along, len, flap, claws, ang, open; Vector3 a, b, c, dir = Vector3.forward, eye; bool lost, passed; const int Mask = ~(1 << 2); readonly Dictionary<string, Transform> tr = new Dictionary<string, Transform>(); readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();
        void Start() { foreach (var x in model.GetComponentsInChildren<Transform>()) { tr[x.name] = x; rest[x] = x.localRotation; } gameObject.AddComponent<SkyProbe>().up = 1; Show(false); }
        void Show(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; } public void Hold(float s) { wait = s; if (State != S.Away) { State = S.Away; Show(false); } }
        /// <summary>Can it get at you?</summary>
        public static bool Open_(Ape p) => !ApeRules.I.Peace && !Sheltered(p);
        /// <summary>Under a limb, close to a trunk, hanging by the hands, or down on the ground.</summary>
        public static bool Sheltered(Ape p) { if (p.Hanging || p.Heart.y < 45) return true; Vector3 h = p.Heart + Vector3.up * 1.5f; if (Physics.SphereCast(h, 1.6f, Vector3.up, out _, 20, Mask, QueryTriggerInteraction.Ignore)) return true; int n = 0; for (int i = 0; i < 12; i++) if (Physics.Raycast(h, Quaternion.Euler(0, i * 30, 0) * Vector3.forward, 10, Mask, QueryTriggerInteraction.Ignore)) n++; return n >= 3; }
        public void Come() { State = S.Circle; t = 0; open = 0; Result = ""; ang = Random.Range(0, 6.28f); eye = Ape.I.Eye; Show(true); Sfx.At("eagle_cry", eye + new Vector3(Mathf.Cos(ang) * 45, 60, Mathf.Sin(ang) * 45), .55f, 300); ApeRules.I.Circling(); }
        /// <summary>Looks for a clear way in and out between trunks and limbs.</summary>
        bool Dive()
        {
            var p = Ape.I; Vector3 e = p.Eye; float turn = Random.Range(0, 360f); for (int i = 0; i < 40; i++)
            {
                Vector3 f = Quaternion.Euler(0, turn + i * 137.5f, 0) * Vector3.forward, from = (f + Vector3.up * Random.Range(.30f, .8f)).normalized, o = e + from * 5; float far = Physics.SphereCast(o, 3f, from, out var h, 170, Mask, QueryTriggerInteraction.Ignore) ? h.distance : 170; if (far < 85) continue;
                for (int j = 0; j < 9; j++) { Vector3 g = Quaternion.Euler(0, (j + 1) / 2 * 14 * (j % 2 == 0 ? 1 : -1), 0) * -f, outw = (g + Vector3.up * .5f).normalized; if (Physics.SphereCast(e + Vector3.up * 3 + outw * 4, 2.6f, outw, out _, 110, Mask, QueryTriggerInteraction.Ignore)) continue; a = e + from * far; b = e; c = e + outw * 120; along = 0; len = far; lost = passed = false; claws = 0; dir = -from; transform.position = a; State = S.Dive; Dives++; Sfx.At("eagle_cry", a, 1, 420); ApeRules.I.Diving(); return true; }
            }
            return false;
        }
        void Update()
        {
            float dt = Time.deltaTime; var p = Ape.I; var Q = ApeRules.I; if (dt <= 0 || !p || !Q) return; t += dt; Vector3 was = transform.position, at = was;
            switch (State)
            {
                case S.Away: if (Q.EagleMay) wait -= dt; if (wait < 0 && Q.EagleMay && Open_(p)) { wait = Random.Range(75, 120); Come(); } return;
                case S.Circle:
                    eye = Vector3.Lerp(eye, p.Eye, dt); ang += dt * .55f; at = eye + new Vector3(Mathf.Cos(ang) * 70, 110 - t * 1.5f, Mathf.Sin(ang) * 70); bool o = Open_(p); open = Mathf.MoveTowards(open, o ? 5.5f : 0, dt * (o ? p.Frozen ? .35f : 1 : .8f)); if (t > 4 && open >= 5.4f && Dive()) return; if (t > 6 && open <= 0 || t > 24) { Result = "gave up"; State = S.Away; Show(false); Q.EagleGone(false); return; } break;
                case S.Dive:
                    along += Fast * dt; float left = len - along; if (left > 24) { if (!Open_(p)) lost = true; if (!lost) b = Vector3.Lerp(b, p.Eye + p.Vel * .22f, 1 - Mathf.Exp(-dt * 4)); } Vector3 goal = b + Vector3.up * (lost ? 9 : .6f); float k = Mathf.Clamp01(along / len); at = Vector3.Lerp(a, goal, k) - Vector3.up * (Mathf.Sin(k * Mathf.PI) * len * .04f); claws = Mathf.MoveTowards(claws, !lost && left < 40 ? 1 : 0, dt * 3); if (left < 20 && !passed) { passed = true; Sfx.At("bird_pass", b, 1, 90); }
                    if (left <= 0) { State = S.Past; along = 0; a = at; if (!lost && (p.Eye - at).magnitude < 7.5f && Open_(p)) { Hits++; Result = "hit"; Q.Clawed(dir); } else { Result = lost ? "no way to you" : "missed"; Q.EagleGone(true); } } break;
                case S.Past: along += Fast * dt; claws = Mathf.MoveTowards(claws, 0, dt); at = Vector3.Lerp(a, c, along / 120); if (along >= 120) { State = S.Away; Show(false); return; } break;
            }
            Vector3 v = at - was; if (v.sqrMagnitude > 1e-6f && v.sqrMagnitude < 900) dir = Vector3.Slerp(dir, v.normalized, 1 - Mathf.Exp(-dt * 7)).normalized; transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, Vector3.up)); Pose(dt, State == S.Past || State == S.Dive && len - along > 110);
        }
        void Pose(float dt, bool beat)
        {
            foreach (var r in rest) if (r.Key != model) r.Key.localRotation = r.Value; flap += dt * (beat ? 3.4f : .8f); float w = Mathf.Sin(flap * 6.283f) * (beat ? 30 : 4), lag = Mathf.Sin(flap * 6.283f - .9f) * (beat ? 22 : 3); model.localRotation = Quaternion.Euler(Mathf.Lerp(50, 18, claws), 0, 0); model.localPosition = -(model.localRotation * centre); Vector3 ax = transform.forward, rt = transform.right;
            foreach (var s in new[] { ".L", ".R" }) { float k = tr.TryGetValue("wing1" + s, out var q) && Vector3.Dot(q.position - transform.position, rt) > 0 ? 1 : -1; Turn("wing1" + s, ax, k * (w + 8)); Turn("wing2" + s, ax, k * lag * .5f); Turn("wing3" + s, ax, k * lag * .6f); Turn("wing4" + s, ax, k * lag * .5f); Turn("legU" + s, rt, Mathf.Lerp(-22, -62, claws)); Turn("legL" + s, rt, Mathf.Lerp(48, 8, claws)); Turn("foot" + s, rt, Mathf.Lerp(20, -35, claws)); } Turn("neck", rt, Mathf.Lerp(-20, -5, claws)); Turn("head", rt, Mathf.Lerp(-26, -5, claws));
        }
        void Turn(string n, Vector3 axis, float deg) { if (tr.TryGetValue(n, out var x)) x.Rotate(axis, deg, Space.World); }
    }
}
