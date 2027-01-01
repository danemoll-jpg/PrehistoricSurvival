using UnityEngine;

namespace Prehistoric
{
    // Darwinopterus over the lake: circles high up, calls when it has picked you, and comes down in one long line. It cannot follow a sharp turn, and not behind a trunk.
    public sealed class Ptero : MonoBehaviour
    {
        public enum S { Away, Round, Aim, Dive, Past } public S State { get; private set; } = S.Away; public Flutter wings; public float side; public float Since { get; private set; } public int Hits { get; private set; } public int Missed { get; private set; } public bool Hot => State is S.Aim or S.Dive; Vector3 v, to; float ang, wait; Glider P => Glider.I; public Vector3 Middle => transform.position; public Vector3 Dir => v.normalized; public const float AimFor = 1.5f;
        void Set(S s) { State = s; Since = 0; } public void Go() { Set(S.Away); gameObject.SetActive(false); }
        public void Come(Vector3 mid, float start, float delay) { gameObject.SetActive(true); ang = start; wait = delay; Hits = Missed = 0; transform.position = Ring(mid); v = transform.forward * 40; Set(S.Round); }
        Vector3 Ring(Vector3 c) => new Vector3(c.x + Mathf.Cos(ang) * 95, Mathf.Max(c.y + 42, 105), c.z + Mathf.Sin(ang) * 95);
        void Update()
        {
            float dt = Time.deltaTime; if (State == S.Away || !P || dt <= 0) return; Since += dt; wait -= dt; Vector3 e = P.Eye, p = transform.position, goal; float speed = 42, turn = 1.6f; bool over = e.z > GlideLand.I.lakeA - 12 && e.z < GlideLand.I.lakeB + 12;
            switch (State)
            {
                case S.Round: ang += dt * .45f; goal = Ring(e); if (wait <= 0 && over && GlideRules.I.Turn(this) && See(e) && (P.Flying || P.Grounded && Since > 9)) { Set(S.Aim); Sfx.At("bird_cry", p, 1, 420); GlideRules.I.Aims(); } break;
                case S.Aim: { Vector3 h = (e - p).normalized; goal = e + Vector3.up * 30 - h * 20; speed = 52; if (Since > AimFor) { if (!See(e)) { Set(S.Past); wait = 5; goal = Ring(e); break; } Set(S.Dive); to = e + P.Vel * .5f; Sfx.At("bird_pass", p, 1, 300); } break; }
                case S.Dive: speed = 92; turn = Since < .45f ? 2.4f : .55f; to = e; goal = e + P.Vel * Mathf.Clamp((e - p).magnitude / 110, 0, .5f); { Vector3 d = e - p; if (d.magnitude < 5.5f) { if (See(e)) { Hits++; GlideRules.I.Snatched(this, v.normalized); } Set(S.Past); wait = 7; } else if (Since > .5f && Vector3.Dot(d, v) < 0 || Since > 3.5f || Hit(p)) { Missed++; if (d.magnitude < 60) GlideRules.I.Dodged(); Set(S.Past); wait = 6.5f; } } break;
                default: goal = p + new Vector3(v.x, 30, v.z); speed = 60; turn = 1.2f; if (Since > 2.4f) Set(S.Round); break;
            }
            v = Vector3.RotateTowards(v, (goal - p).normalized * speed, turn * dt, 60 * dt); if (p.y < 8 && v.y < 0) v.y = 4; transform.position += v * dt; float bank = Mathf.Clamp(Vector3.SignedAngle(new Vector3(v.x, 0, v.z), new Vector3(goal.x - p.x, 0, goal.z - p.z), Vector3.up), -50, 50); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, -bank), dt * 5); wings.fold = State == S.Dive ? .35f : 0; wings.beat = State is S.Aim or S.Past ? 1 : State == S.Round ? .35f : 0;
        }
        bool See(Vector3 e) => !Physics.Linecast(transform.position, e, ~(1 << 2), QueryTriggerInteraction.Ignore) || P.Flying && (transform.position - e).magnitude < 7; bool Hit(Vector3 p) => Physics.Raycast(p, v.normalized, 6, ~(1 << 2), QueryTriggerInteraction.Ignore);
    }
}
