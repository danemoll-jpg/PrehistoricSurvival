using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Avisaurus, the toothed bird. When you are out in the open it comes down through a gap in the trees. It screams first: hold still and it loses you, get behind a trunk, jump, or be caught.
    public sealed class Bird : MonoBehaviour
    {
        public Transform model; public Vector3 centre; public bool Coming { get; private set; } public string Result { get; private set; } = ""; public float Fear => Coming && !past ? Mathf.Clamp01(1.4f - Vector3.Distance(transform.position, Climber.I.Eye) / 150) : 0;
        const float Speed = 46; float wait = 80, along, len, flap, claws; Vector3 a, b, c; bool past, lost, passed; int mask = ~(1 << 2); readonly Dictionary<string, Transform> t = new Dictionary<string, Transform>(); readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); Vector3 dir = Vector3.forward;
        void Start() { foreach (var x in model.GetComponentsInChildren<Transform>()) { t[x.name] = x; rest[x] = x.localRotation; } gameObject.AddComponent<SkyProbe>().up = 1; Show(false); }
        void Show(bool on) { Coming = on; foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
        public void Hold(float secs) => wait = secs;
        static bool Open(Climber p) { var W = WorldInfo.I; return !Survival.I.Safe && !Survival.I.Dead && !W.InLog(p.transform.position) && p.Up.y > .45f; }
        /// <summary>Looks for a clear way in and out through the trees; without one there is no attack.</summary>
        public bool Come(float least = 85)
        {
            var p = Climber.I; Vector3 e = p.Eye; float turn = Random.Range(0, 360f); for (int i = 0; i < 28; i++)
            {
                float y = turn + i * 137.5f; Vector3 f = Quaternion.Euler(0, y, 0) * Vector3.forward, from = (f + Vector3.up * Random.Range(.22f, .5f)).normalized, o = e + from * 2.5f; float far = Physics.SphereCast(o, 1.6f, from, out var h, 190, mask, QueryTriggerInteraction.Ignore) ? h.distance - 4 : 190; if (far < least) continue;
                for (int j = 0; j < 9; j++) { Vector3 g = Quaternion.Euler(0, (j + 1) / 2 * 14 * (j % 2 == 0 ? 1 : -1), 0) * -f, outw = (g + Vector3.up * .34f).normalized; if (Physics.SphereCast(e + Vector3.up * 1.6f + outw * 2, 2.2f, outw, out _, 120, mask, QueryTriggerInteraction.Ignore)) continue; a = e + from * far; b = e; c = e + outw * 125; along = 0; len = far; past = lost = passed = false; Result = ""; claws = 0; transform.position = a; dir = -from; Show(true); Sfx.At("bird_cry", a, 1, 420); return true; }
            }
            return false;
        }
        void Update()
        {
            float dt = Time.deltaTime; var p = Climber.I; if (dt <= 0 || !p) return;
            if (!Coming) { if (Open(p) && !Daylight.I.Night && Daylight.I.rain < .3f && p.transform.position.y > 40 && (wait -= dt) < 0) wait = Come() ? Random.Range(75, 140) : 4; return; }
            along += Speed * dt; Vector3 was = transform.position, at; float left = len - along;
            if (!past)
            {
                if (left > 30) { if (p.Frozen && left < 115) { lost = true; Result = "lost you"; } if (!Open(p)) { lost = true; Result = "no way to you"; } if (!lost) b = Vector3.Lerp(b, p.Eye + p.Vel * .25f, 1 - Mathf.Exp(-dt * 4)); }
                Vector3 goal = b + Vector3.up * (lost ? 7 : 1.1f); float k = Mathf.Clamp01(along / len); at = Vector3.Lerp(a, goal, k) - Vector3.up * (Mathf.Sin(k * Mathf.PI) * len * .05f); claws = Mathf.MoveTowards(claws, !lost && left < 34 ? 1 : 0, dt * 3);
                if (left < 16 && !passed) { passed = true; Sfx.At("bird_pass", b, 1, 70); }
                if (left <= 0) { past = true; along = 0; a = at; if (!lost) { if (Vector3.Distance(p.Eye, at) < 3.1f && Open(p)) { Result = "hit"; Survival.I.Hurt(.4f, "An Avisaurus took you from the limb.", dir); } else Result = "missed"; } else if (Result == "lost you") Survival.I.Tell("You held still, and it lost you."); }
            }
            else { float k = along / 125; claws = Mathf.MoveTowards(claws, 0, dt); at = Vector3.Lerp(a, c, k); if (k >= 1) { Show(false); return; } }
            Vector3 v = at - was; if (v.sqrMagnitude > 1e-6f) dir = Vector3.Slerp(dir, v.normalized, 1 - Mathf.Exp(-dt * 7)).normalized; transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, Vector3.up)); Pose(dt, past || left > 120);
        }
        void Pose(float dt, bool beat)
        {
            foreach (var r in rest) if (r.Key != model) r.Key.localRotation = r.Value; flap += dt * (beat ? 5.2f : 1.2f); float w = Mathf.Sin(flap * 6.283f) * (beat ? 30 : 4), lag = Mathf.Sin(flap * 6.283f - .9f) * (beat ? 22 : 3);
            // the model stands upright; in the air it lies along its way, and rears up with the claws forward to strike
            model.localRotation = Quaternion.Euler(Mathf.Lerp(50, 18, claws), 0, 0); model.localPosition = -(model.localRotation * centre); Vector3 ax = transform.forward, rt = transform.right;
            foreach (var s in new[] { ".L", ".R" }) { float k = Side(s); Turn("wing1" + s, ax, k * (w + 8)); Turn("wing2" + s, ax, k * lag * .5f); Turn("wing3" + s, ax, k * lag * .6f); Turn("wing4" + s, ax, k * lag * .5f); Turn("legU" + s, rt, Mathf.Lerp(-22, -62, claws)); Turn("legL" + s, rt, Mathf.Lerp(48, 8, claws)); Turn("foot" + s, rt, Mathf.Lerp(20, -35, claws)); }
            Turn("neck", rt, Mathf.Lerp(-20, -5, claws)); Turn("head", rt, Mathf.Lerp(-26, -5, claws)); Turn("tail1", rt, Mathf.Lerp(-14, 26, claws)); 
        }
        float Side(string s) => Vector3.Dot(t["wing1" + s].position - transform.position, transform.right) > 0 ? 1 : -1;
        void Turn(string n, Vector3 axis, float deg) { if (t.TryGetValue(n, out var x)) x.Rotate(axis, deg, Space.World); }
    }
}
