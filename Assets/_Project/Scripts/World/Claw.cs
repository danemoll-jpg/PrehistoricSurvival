using UnityEngine;

namespace Prehistoric
{
    // Innovatiocaris, five times as long as you. It hunts by sight from above: between sponges, or in muddy water, it loses you.
    // Every attack is announced: it turns towards you, then it stops and spreads its arms, and only then it strikes.
    public sealed class Claw : MonoBehaviour
    {
        public enum S { Away, Roam, Look, Hunt, Wind, Strike, Hurt, Leave } public Flaps body; public S State { get; private set; } = S.Away; public float Alert { get; private set; } public int Strikes, Hits, Lost; public Vector3[] beat; public bool keen; /* hungry: finds you by itself */ public Vector3 HeadAt => body.Head.position; public Vector3 Mouth => body.Head.position + transform.forward * 6; public bool Here => State != S.Away; public float T => t; public System.Action<S> Now; Vector3 vel, last, aim; int k; float t, blind, shy, groan;
        void Go(S s) { State = s; t = 0; Now?.Invoke(s); } public void Off() { State = S.Away; Alert = 0; gameObject.SetActive(false); }
        public void Come(Vector3 from, Vector3[] path) { gameObject.SetActive(true); beat = path; k = 0; transform.SetPositionAndRotation(from, Quaternion.LookRotation(path[0] - from)); vel = transform.forward * 10; Alert = 0; shy = 0; State = S.Roam; t = 0; }
        /// <summary>Goes away, pricked by spines.</summary>
        public void Pricked() { Go(S.Hurt); Alert = 0; vel = (-transform.forward + Vector3.up * .6f) * 30; }
        public void Lose() { if (State is S.Hunt or S.Look or S.Wind) { Go(S.Leave); Alert = 0; } }
        float Seen(Fry P, DawnRules Q, float d) { if (Q.Safe || shy > 0) return 0; float h = Q.Hidden; if (h > .6f) return P.Running && d < 30 && State == S.Hunt ? .15f : 0; bool front = Vector3.Angle(transform.forward, P.Pos - HeadAt) < 70 || d < 20; float v = front ? P.Notice * (1 - h) * Mathf.Clamp01(1.35f - d / 92) : 0; return keen ? Mathf.Max(v, d < 170 ? .55f * (1 - h) : 0) : v; }
        void Update()
        {
            var P = Fry.I; var Q = DawnRules.I; float dt = Mathf.Min(Time.deltaTime, .05f); if (!P || !Q || dt <= 0) return; t += dt; shy -= dt; Vector3 me = transform.position, you = P.Pos; float d = (Mouth - you).magnitude, v = Seen(P, Q, d); if (State is S.Roam or S.Look) Alert = Mathf.Clamp01(Alert + dt * (v > .04f ? v * .95f : -.28f)); if (v > .05f) { last = you; blind = 0; } else blind += dt; float fast = 12, bed = River.I.Bed(me.x, me.z); Vector3 to = beat != null && beat.Length > 0 ? beat[k] : me;
            switch (State)
            {
                case S.Roam: if (new Vector2(to.x - me.x, to.z - me.z).magnitude < 14) k = (k + 1) % beat.Length; if (Alert > .35f) Go(S.Look); break;
                case S.Look: fast = 7; to = last; if (Alert < .05f) Go(S.Roam); else if (Alert >= 1) Go(S.Hunt); break;
                case S.Hunt: bool past = d < 32 && Vector3.Angle(transform.forward, you - HeadAt) > 50; fast = past ? 5 : 21.5f; to = last; if (blind > 2.8f || t > 14) { Lost++; Alert = 0; Go(S.Leave); shy = 3; } else if (t > .8f && d < 27 && blind < .4f && Vector3.Angle(transform.forward, you - HeadAt) < 60) { Go(S.Wind); Sfx.At("claw_spread", HeadAt, 1, 110); } break;
                case S.Wind: fast = d < 18 ? -7 : 2; to = you; aim = you + P.Vel * .14f; if (t > .75f) { Go(S.Strike); Strikes++; vel = (aim - Mouth).normalized * 56; Sfx.At("hyneria_strike", HeadAt, 1, 140); } break;
                case S.Strike: if (Q.Spines(Mouth)) { Q.Prick(); Pricked(); break; } if (d < 5.2f && Q.Hidden < .7f && !Q.Safe) { Hits++; P.Push(vel.normalized * 18); Go(S.Leave); shy = 5; Q.Caught(); } else if (t > .5f) { Go(S.Leave); shy = Mathf.Max(shy, keen ? 2.2f : 4); } break;
                case S.Hurt: fast = 26; to = me + (me - you).normalized * 60 + Vector3.up * 30; if (t > 3.2f) { Go(S.Roam); shy = 2.5f; } break;
                case S.Leave: fast = 15; if (t > (keen ? 2.5f : 5)) Go(S.Roam); if (new Vector2(to.x - me.x, to.z - me.z).magnitude < 14) k = (k + 1) % beat.Length; break;
            }
            if (State == S.Strike) vel *= 1 - dt * 1.2f; else { Vector3 g = to - me; float want = State is S.Hunt or S.Wind or S.Look ? Mathf.Max(you.y - 1, bed + 3.5f) + (State == S.Look ? 10 : State == S.Hunt && blind > .5f ? 14 : 0) : State == S.Hurt ? bed + 44 : bed + 25; if (State == S.Roam && Alert > .1f) want -= 3; g.y = 0; Vector3 w = DawnLand.I.Round(me, g.normalized, State == S.Hunt ? 5 : 10) * fast; w.y = Mathf.Clamp(want - me.y, -14, 14); vel = Vector3.Lerp(vel, w, 1 - Mathf.Exp(-dt * (State == S.Hunt ? 2.3f : State == S.Wind ? 5 : 1.3f))); }
            me += vel * dt; bed = River.I.Bed(me.x, me.z); if (me.y < bed + 2.6f) me.y = bed + 2.6f; transform.position = me; Vector3 face = State is S.Wind or S.Strike ? (aim == Vector3.zero ? you : aim) - me : State == S.Look || State == S.Hunt && d < 32 ? last - me : State == S.Hurt && t < .7f ? transform.forward : vel; if (face.sqrMagnitude < .1f) face = transform.forward; face = face.normalized; face.y = Mathf.Clamp(face.y, -.6f, .45f); float yaw = Vector3.SignedAngle(transform.forward, face, Vector3.up); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-dt * (State is S.Wind or S.Strike ? 8 : State == S.Hunt && d < 32 ? 3.4f : 2.1f))); body.turn = Mathf.Clamp(yaw / 35, -1, 1); body.speed = State == S.Strike ? 40 : Mathf.Max(5, vel.magnitude); body.grab = State == S.Wind ? -1 : State == S.Strike ? 1 : State == S.Leave && t < .8f ? .8f : 0;
            if ((groan -= dt) < 0) { groan = Random.Range(7, 12f); if (d < 130) Sfx.At("hyneria_far", me, .6f, 150, .2f); }
        }
    }
}
