using UnityEngine;

namespace Prehistoric
{
    // Acheroraptor, the hunter on the ground. It walks its round, stops to listen, and runs you down if it notices you. It cannot climb: get up a trunk or into the hollow log.
    public sealed class Raptor : MonoBehaviour
    {
        public enum S { Round, Listen, Chase, Strike, Wait, Leave } public S State { get; private set; } = S.Listen; public Animal body; public float Alert { get; private set; }
        Vector3[] path; int at; float t, yaw, sp, strike; Vector3 last; int mask = ~(1 << 2); int leaps; public bool Sees { get; private set; }
        void Start() { path = WorldInfo.I.raptorPath; at = 4; transform.position = path[at]; Drop(1); body.FootDown = p => { float d = Vector3.Distance(p, Climber.I.Eye); if (d < 90) Sfx.At("raptor_step", p, .5f, 90); }; t = 6; }
        void To(S s, float time) { State = s; t = time; }
        void Update()
        {
            float dt = Time.deltaTime; var p = Climber.I; if (!p || dt <= 0) return; var sv = Survival.I; Vector3 me = transform.position, eye = me + Vector3.up * 7.2f + transform.forward * 5, d = p.Eye - eye; float dist = d.magnitude, high = p.transform.position.y - me.y;
            float ang = Vector3.Angle(transform.forward, d), range = (Daylight.I.Night ? 74 : 92) * p.Notice * (ang < 70 ? 1 : .45f); Sees = !sv.Safe && !sv.Dead && high < 34 && dist < range && !Physics.Linecast(eye, p.Eye + Vector3.up * .2f, mask, QueryTriggerInteraction.Ignore);
            Alert = Mathf.Clamp01(Alert + dt * (Sees ? Mathf.Lerp(.5f, 2.6f, 1 - dist / range) : -.16f)); body.lookAt = Alert > .25f ? p.Eye : (Vector3?)null; t -= dt; float want = 0; Vector3 goal = me + transform.forward;
            switch (State)
            {
                case S.Round: goal = path[at]; want = 10; if (Flat(goal - me).magnitude < 7) { at = (at + 1) % path.Length; if (Random.value < .45f) To(S.Listen, Random.Range(2.5f, 5)); } if (Alert > .4f) To(S.Listen, 2.2f); break;
                case S.Listen: if (Alert > .95f && high < 22) { To(S.Chase, 16); leaps = 0; Sfx.At("raptor_call", eye, 1, 260); sv.Hunted(); } else if (t < 0) To(S.Round, 0); if (Alert > .3f) goal = p.transform.position; break;
                case S.Chase:
                    if (Sees || dist < 26) last = p.transform.position; goal = last; want = 38; float near = Flat(last - me).magnitude;
                    if (sv.Safe || high > 15 || InLog(p)) { if (near < 12) To(S.Wait, 9); } else if (dist < 11.5f && ang < 50) { State = S.Strike; strike = 0; Sfx.At("raptor_snap", eye, 1, 90); }
                    if (t < 0 || (near < 5 && !Sees)) To(S.Leave, 14); break;
                case S.Strike: strike += dt * 2.6f; body.lunge = Mathf.Sin(Mathf.Clamp01(strike) * Mathf.PI); want = 16; goal = p.transform.position; if (strike > .5f && strike - dt * 2.6f <= .5f && dist < 12 && high < 15 && !InLog(p)) sv.Hurt(.55f, "An Acheroraptor caught you.", d); if (strike > 1.5f) { body.lunge = 0; To(S.Chase, 7); } break;
                case S.Wait: goal = p.transform.position; if (Flat(goal - me).magnitude > 15) want = 12; if (t < 7 - leaps * 3 && leaps < 2) { leaps++; Sfx.At("raptor_snap", eye, .8f, 110); } if (high < 13 && Sees && !InLog(p)) To(S.Chase, 10); if (t < 0) To(S.Leave, 14); break;
                case S.Leave: goal = path[(at + 5) % path.Length]; want = 14; Alert = Mathf.Min(Alert, .3f); if (t < 0) { at = (at + 5) % path.Length; To(S.Round, 0); } break;
            }
            if ((State == S.Chase || State == S.Strike) && Flat(p.transform.position - me).magnitude < 13f) want = 0; // never stands on top of you
            // steer, round anything in the way
            Vector3 g = Flat(goal - me); float ty = g.sqrMagnitude > .1f ? Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg : yaw; if (want > 0) for (int i = 0; i < 7; i++) { float o = (i + 1) / 2 * 24 * (i % 2 == 0 ? 1 : -1); Vector3 dd = Quaternion.Euler(0, ty + o, 0) * Vector3.forward; if (!Physics.SphereCast(me + Vector3.up * 5.5f, 1.8f, dd, out var h, 10, mask, QueryTriggerInteraction.Ignore) || h.normal.y > .6f) { ty += o; break; } }
            float was = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, (State == S.Chase ? 210 : 95) * dt); body.turn = Mathf.Lerp(body.turn, Mathf.DeltaAngle(was, yaw) / dt / 100, .1f); sp = Mathf.MoveTowards(sp, want * Mathf.Clamp01(1.2f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 90), (want < sp ? 150 : 48) * dt); me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * sp * dt; transform.position = me; transform.rotation = Quaternion.Euler(0, yaw, 0); Drop(dt * 9);
            body.speed = sp; body.stride += sp * dt / body.strideLength; body.strideLength = Mathf.Lerp(7.5f, 15, Mathf.InverseLerp(10, 38, sp));
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        static bool InLog(Climber p) => WorldInfo.I.InLog(p.transform.position);
        void Drop(float k) { foreach (var h in Physics.RaycastAll(transform.position + Vector3.up * 25, Vector3.down, 80, mask, QueryTriggerInteraction.Ignore)) if (h.collider.transform.parent && h.collider.transform.parent.name == "Ground") { var p = transform.position; p.y = Mathf.Lerp(p.y, h.point.y, k); transform.position = p; return; } }
        public void Restart() { Alert = 0; body.lunge = 0; at = 7; transform.position = path[7]; Drop(1); To(S.Round, 0); }
    }
}
