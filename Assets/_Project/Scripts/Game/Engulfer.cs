using UnityEngine;

namespace Prehistoric
{
    // The hunter: a cell six times your size that has no mouth. It flows after you, bulges towards you as a warning, and shoots out an arm. What the arm holds is drawn in, unless it tears itself loose.
    public sealed class Engulfer : MonoBehaviour
    {
        public enum S { Away, Drift, Hunt, Bulge, Arm, Hold, Recoil, Leave, Stage } public S State { get; private set; } public Cell body; public float R = 6; public float Alert { get; private set; } public string Result { get; private set; } = ""; public float hold; public int Grabs { get; private set; } public Vector3 At => transform.position; public bool Hot => State is S.Hunt or S.Bulge or S.Arm or S.Hold; public float Gap => Vector3.Distance(Floater.I.transform.position, transform.position) - R; public bool Here => State != S.Away;
        float t, wait = 20, len, still, chase; int missed; Vector3 dir = Vector3.forward, way, vel; const float Long = 9.5f; Transform prey; float preyR;
        void Start() { body.radius = R; body.Fill(new System.Random(5), 5, true); body.bits[0].c = new Color(.62f, .34f, .44f, .9f); Show(false); }
        void Show(bool b) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = b; } void To(S s) { State = s; t = 0; }
        public void Away(float secs) { wait = secs; State = S.Away; len = 0; Alert = 0; body.reach = Vector3.zero; if (Floater.I) Floater.I.Held = false; Show(false); }
        public void Come(float far = 44) { var P = Floater.I; Vector3 d = Vector3.ProjectOnPlane(P.View, Vector3.up).normalized; d = Quaternion.Euler(0, Random.Range(-60f, 60), 0) * d; Put(P.transform.position + d * far + Vector3.up * Random.Range(-3f, 5)); missed = 0; chase = 0; To(S.Drift); }
        public void Put(Vector3 p) { transform.position = Drop.I.Keep(p, R * .8f); vel = Vector3.zero; len = 0; body.reach = Vector3.zero; Show(true); To(S.Drift); }
        /// <summary>For the scene with your sister: flows to something and takes it.</summary>
        public void Swallow(Transform what, float r) { prey = what; preyR = r; To(S.Stage); }
        Vector3 Tip => transform.position + dir * (R + len);
        public void Tick(float dt, float lo, float hi)
        {
            var P = Floater.I; var Q = CellRules.I; t += dt; Vector3 to = P.transform.position - transform.position; float d = to.magnitude; Vector3 want = Vector3.zero; switch (State)
            {
                case S.Away: if (!Q.Dead && hold <= 0 && (wait -= dt) < 0) { Come(); wait = Random.Range(lo, hi); } hold -= dt; return;
                case S.Drift: if (t < .1f || (way - transform.position).magnitude < 4) way = Drop.I.Keep(P.transform.position + Random.insideUnitSphere * 14, R); want = (way - transform.position).normalized * 3.2f; bool feel = d < (P.Still ? 15 : 33); Alert = Mathf.MoveTowards(Alert, feel ? 1 : 0, dt * (feel ? Mathf.Lerp(1.1f, .35f, Mathf.InverseLerp(12, 33, d)) : .3f)); if (Alert >= 1) { To(S.Hunt); chase = 0; still = 0; Q.Hunted(); } else if (t > 45) Leave("never"); break;
                case S.Hunt: want = to / d * (P.Still && d > R + 7 ? 2.6f : 6.0f); chase += dt; still = P.Still && d > R + 7 ? still + dt : 0; if (still > 1.5f) { Leave("lost"); Q.Escaped(0); } else if (chase > 20 || d > 62) { Leave("tired"); Q.Escaped(1); } else if (still < .3f /* it reaches only for what it feels moving */ && d < R + Long * .92f + 1 && t > .5f) { To(S.Bulge); dir = to / d; Q.Bulged(); } break;
                case S.Bulge: dir = Vector3.Slerp(dir, to / d, 1 - Mathf.Exp(-dt * 3.5f)).normalized; len = Mathf.Lerp(0, 1.7f, t / .95f); if (t > .95f) { To(S.Arm); } break;
                case S.Arm: len = Mathf.Lerp(1.7f, Long, t / .34f); { float l = Mathf.Clamp(Vector3.Dot(to, dir), 0, R + len + .5f); if ((to - dir * l).magnitude < 1.5f + P.Radius * .5f && l > R * .6f) { if (Q.TooBig) { Q.Fails(); Leave("big"); } else { Grabs++; P.Held = true; To(S.Hold); Q.Caught(); } } else if (t > .42f) { missed++; To(S.Recoil); } } break;
                case S.Hold: { float k = Mathf.SmoothStep(0, 1, t / 3.4f); Vector3 at = Vector3.Lerp(P.transform.position, transform.position + dir * (R + Mathf.Lerp(Long, -2.5f, k)), 1 - Mathf.Exp(-dt * 5)); len = Mathf.Max(0, Vector3.Dot(at - transform.position, dir) - R + 1); P.transform.position = at; if (t > 3.4f) { P.Held = false; Leave("ate"); Q.Swallowed(); } } break;
                case S.Recoil: len = Mathf.MoveTowards(len, 0, dt * 9); if (t > 1.3f) { if (missed >= 3) { Leave("tired"); Q.Escaped(1); } else To(S.Hunt); } break;
                case S.Leave: want = -to / d * 7; len = Mathf.MoveTowards(len, 0, dt * 8); Alert = Mathf.MoveTowards(Alert, 0, dt); if (t > 11 || d > 58) { Away(Random.Range(lo, hi)); return; } break;
                case S.Stage: { if (!prey) { len = Mathf.MoveTowards(len, 0, dt * 6); want = Vector3.zero; break; } Vector3 v = prey.position - transform.position; float m = v.magnitude; dir = v / m; if (len < .1f && m > R + 6) want = dir * 6.5f; else { len = m > R ? Mathf.MoveTowards(len, Mathf.Max(0, m - R) + .6f, dt * 9) : Mathf.MoveTowards(len, 0, dt * 5); if (len + R >= m - .2f) prey.position = Vector3.MoveTowards(prey.position, transform.position + dir * 1.5f, dt * 4.2f); } } break;
            }
            vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * 2.5f)); transform.position = Drop.I.Keep(transform.position + vel * dt, R * .8f); transform.rotation = Quaternion.Euler(0, Time.time * 4, Mathf.Sin(Time.time * .2f) * 8); body.reach = dir * len; body.wobble = Mathf.Lerp(body.wobble, State == S.Bulge ? .13f : .075f, dt * 3); body.pace = Hot ? 1.5f : .6f;
        }
        /// <summary>You tore yourself loose.</summary>
        public void Torn() { Floater.I.Held = false; Floater.I.Push(dir * 24); missed = 9; To(S.Recoil); t = -1.5f; Result = "torn"; }
        public void Leave(string why) { Result = why; To(S.Leave); Floater.I.Held = false; }
    }
}
