using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Hyneria. It hunts by what it feels moving in the water, not by sight: lie still on the bottom and it loses you; where it is shallow it cannot follow.
    // Every attack is announced: first the chill and the heartbeat, then the news, then it draws back before it strikes.
    public sealed class BigFish : MonoBehaviour
    {
        public enum S { Roam, Curious, Hunt, Wind, Strike, Away }
        public Fish body; public int pool; public float size = 1; public S State { get; private set; } public float Alert { get; private set; } public Vector3 HeadAt => body && body.Head ? body.Head.position : transform.position; public int Strikes, Hits, Lost; public float hold;
        public static readonly List<BigFish> All = new List<BigFish>(); Vector3 vel, goal, lastFelt, aim; float t, goalT, shy, quiet, swish; System.Random r;
        float Need => 4.6f * size; void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public static BigFish Nearest(Vector3 p) { BigFish b = null; float d = 60 * 60; foreach (var x in All) { float e = (x.transform.position - p).sqrMagnitude; if (e < d) { d = e; b = x; } } return b; }
        void Start() { r = new System.Random(pool * 7 + 3); transform.position = Deep(); goal = Deep(); vel = Vector3.forward; }
        Vector3 Deep() { var R = River.I; Vector3 best = Vector3.zero; float bd = -1; for (int i = 0; i < 24; i++) { var p = R.In(pool, r, 0, .85f); float d = R.Depth(p); if (d > Need + 2) { p.y = Mathf.Lerp(p.y + 2.4f * size, R.level - 2.4f * size, (float)r.NextDouble()); return p; } if (d > bd) { bd = d; best = p; } } best.y += 2.4f * size; return best; }
        /// <summary>Away for a while, at the far end of its pool (after you have died, or slept).</summary>
        public void Restart(Vector3 from) { State = S.Roam; Alert = 0; shy = 25; for (int i = 0; i < 12; i++) { var p = Deep(); if (i == 0 || (p - from).sqrMagnitude > (transform.position - from).sqrMagnitude) transform.position = p; } goal = Deep(); }
        void Go(S s) { if (Pad.Scripted) Debug.Log($"[Hyneria {pool}] {State} -> {s} after {t:0.0} s, alert {Alert:0.00}, {(Swimmer.I.transform.position - transform.position).magnitude:0} away"); State = s; t = 0; }
        public bool InPool => River.I.PoolAt(Swimmer.I.transform.position) == pool;

        void Update()
        {
            var P = Swimmer.I; var Q = RiverRules.I; var R = River.I; if (!P || !Q || !R) return; float dt = Mathf.Min(Time.deltaTime, .05f); t += dt; shy -= dt; goalT -= dt; Vector3 me = transform.position, you = P.transform.position; float dist = (HeadAt - you).magnitude, deep = R.Depth(you); bool out_ = Q.Dead || Q.Resting || Q.Ending || Q.Hidden || P.OnLand || hold > Time.time || !InPool, shallow = deep < 3.1f * size;
            float feel = out_ ? 0 : P.Notice * Mathf.Clamp01(1.25f - dist / (P.Notice > .8f ? 95 : 62)); if (shy > 0) feel *= .25f; Alert = Mathf.Clamp01(Alert + dt * (feel > .05f ? feel * .62f : -.22f)); if (feel > .08f) { lastFelt = you; quiet = 0; } else quiet += dt;
            float fast = 6.5f; Vector3 to = goal;
            switch (State)
            {
                case S.Roam: if (goalT < 0 || (goal - me).magnitude < 9) { goal = Deep(); goalT = 16; } if (Alert > .30f) Go(S.Curious); break;
                case S.Curious: fast = 8.5f; to = lastFelt; if (Alert < .1f) { Go(S.Roam); goalT = 0; } else if (Alert >= .95f && !shallow) { Go(S.Hunt); Q.Hunted(this); } break;
                case S.Hunt:
                    fast = 18.5f; to = lastFelt; if (quiet > 2.6f) { Lost++; Go(S.Away); Alert = .1f; Q.Escaped(P.OnLand || Q.Hidden ? 1 : 2); break; } if (shallow && t > 1.5f && dist < 26) { Lost++; Go(S.Away); Alert = .15f; Q.Escaped(0); break; }
                    if (t > 1.2f && dist < 16 * size && !out_ && quiet < .5f && Vector3.Angle(transform.forward, you - me) < (dist < 12 * size ? 125 : 40)) { Go(S.Wind); Sfx.At("hyneria_draw", HeadAt, 1, 90); } if (t > 26) { Go(S.Away); Alert = 0; } break;
                case S.Wind: fast = dist < 11 * size ? 9 : 1; to = dist < 11 * size ? me - (you - me).normalized * 20 : you; aim = you + P.Vel * .16f; if (t > .62f) { Go(S.Strike); Strikes++; vel = (aim - HeadAt).normalized * 44; Sfx.At("hyneria_strike", HeadAt, 1, 120); } break;
                case S.Strike:
                    fast = 0; if (!out_ && dist < 2.7f * size + .6f && Hits < 1000) { Hits++; Go(S.Away); shy = 9; P.Push(vel.normalized * 16); Q.Hurt(.38f, "A Hyneria caught you.", HeadAt); } else if (t > .5f) { Go(S.Away); shy = Mathf.Max(shy, 5); } break;
                case S.Away: fast = 12; if (t < .1f) { goal = Deep(); } if (t > 7) { Go(S.Roam); goalT = 0; Alert = Mathf.Min(Alert, .2f); } break;
            }
            // steering: towards the goal, but never into water too thin for it
            if (State != S.Strike)
            {
                Vector3 d = to - me; d = d.normalized; float look = 10 * size + vel.magnitude * .5f; Vector3 ahead = me + transform.forward * look; if (R.Depth(ahead) < Need) { var dp = R.Deeper(ahead, 10); d = (d * .35f + dp * 1.5f).normalized; } if (R.Depth(me) < Need) d = R.Deeper(me, 12); vel = Vector3.Lerp(vel, d * fast, 1 - Mathf.Exp(-dt * (State == S.Hunt ? 2.4f : 1.2f)));
            }
            else vel *= 1 - dt * 1.1f;
            // you cannot be inside it: its flank shoves you aside
            if (State != S.Strike) { Vector3 ax = transform.forward, rel = you - me; float al = Mathf.Clamp(Vector3.Dot(rel, ax), -15 * size, 12 * size); Vector3 away = rel - ax * al; float gap = 3.6f * size - away.magnitude; if (gap > 0) P.Push(away.normalized * (gap * 40 * dt)); }
            me += vel * dt; float bed = R.Bed(me.x, me.z), lo = bed + 2.3f * size, hi = R.level - (State == S.Strike || State == S.Hunt ? 1.4f : 2.6f) * size; me.y = hi > lo ? Mathf.Clamp(me.y, lo, hi) : (lo + hi) / 2; if (State == S.Strike && R.Depth(me) < 2.2f * size) vel *= 1 - dt * 9; transform.position = me;
            Vector3 face = State == S.Wind ? (you - me).normalized : vel.sqrMagnitude > .1f ? vel.normalized : transform.forward; face.y = Mathf.Clamp(face.y, -.5f, .5f); var q = Quaternion.LookRotation(face); float yaw = Vector3.SignedAngle(transform.forward, face, Vector3.up); transform.rotation = Quaternion.Slerp(transform.rotation, q, 1 - Mathf.Exp(-dt * (State == S.Strike || State == S.Wind ? 9 : 2.2f))); body.turn = Mathf.Clamp(yaw / 35, -1, 1); body.speed = State == S.Strike ? 40 : vel.magnitude; body.strike = Mathf.MoveTowards(body.strike, State == S.Wind ? .5f : State == S.Strike ? 1 : 0, dt * 5);
            if (me.y > R.level - 2.6f * size && (swish -= dt) < 0) { swish = .45f; R.Ring(me + transform.forward * 4, .8f); }
        }
    }
}
