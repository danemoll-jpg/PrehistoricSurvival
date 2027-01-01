using UnityEngine;

namespace Prehistoric
{
    // Proterosuchus: a crocodile-like hunter as long as a car. It lies by the water in the heat and walks the land at dawn and dusk. It hunts by sight and hearing.
    // Every attack is announced; under the ground it can only push its snout in; and a bite on the snout sends it away.
    public sealed class Protero : MonoBehaviour
    {
        public enum S { Rest, Walk, Look, Chase, Wind, Snap, Wait, Probe, Thrust, Away }
        public Animal body; public int hole; public float size = 1, hold; public S State { get; private set; } public float Alert { get; private set; } public bool Sees { get; private set; } public int Chases, Hits, Lost, BittenN, Snaps, Probes; Transform head; Vector3 goal, last; float t, yaw, sp, shy, goalT, lunge, voice = 20; int thrusts; bool struck; const int Mask = ~(1 << 2);
        public Vector3 HeadAt => head ? head.position + transform.forward * (1.6f * size) : transform.position + Vector3.up * 3; public float Reach => 6.2f * size; public bool Hot => State >= S.Chase && State <= S.Thrust; public bool Winding => State == S.Wind || State == S.Probe;
        void Start() { head = body.Bone("head"); body.FootDown = p => { var P = Digger.I; if (!P) return; float d = Vector3.Distance(p, P.Eye); if (d < 95) { Sfx.At("protero_step", p, P.Cover > 2 ? .25f : .55f, 95); if (d < 22 && sp > 8) P.Shake = .22f * (1 - d / 22); } }; Restart(); }
        public void Restart() { State = S.Rest; t = 0; Alert = 0; shy = 12; lunge = 0; var W = DryLand.I; if (!W) return; Vector3 p = Shore(); transform.position = p; yaw = Random.Range(0, 360f); goal = p; Put(1); }
        Vector3 Shore() { var W = DryLand.I; var E = Earth.I; Vector3 c = W.holes[hole]; for (int i = 0; i < 40; i++) { float a = Random.value * 6.283f, r = W.holeR[hole] * Random.Range(.7f, 1.25f); var p = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); p.y = E.H(p); if (p.y > W.level - .4f && p.y < W.level + 3.2f && Clear(p, 5)) return p; } c.x += W.holeR[hole]; c.y = E.H(c); return c; }
        static bool Clear(Vector3 p, float m) { foreach (var h in DryLand.I.hard) { float x = h.x - p.x, z = h.y - p.z, r = h.z + m; if (x * x + z * z < r * r) return false; } return true; }
        void Go(S s) { if (Pad.Scripted) Debug.Log($"[Protero {hole}] {State} -> {s} after {t:0.0} s, alert {Alert:0.00}, {Flat(Digger.I.Feet - transform.position).magnitude:0} away, cover {Digger.I.Cover:0.0}"); State = s; t = 0; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        /// <summary>You bit it. While it draws back for a strike it cannot take that.</summary>
        public void Bitten() { BittenN++; Sfx.At("protero_hurt", HeadAt, 1, 140); lunge = 0; shy = 40; Alert = 0; Go(S.Away); }

        void Update()
        {
            var P = Digger.I; var Q = BurrowRules.I; var W = DryLand.I; var E = Earth.I; float dt = Mathf.Min(Time.deltaTime, .1f); if (!P || !Q || !W || !E || dt <= 0) return; t += dt; shy -= dt; goalT -= dt; Vector3 me = transform.position, you = P.Feet, to = you - me; float flat = Flat(to).magnitude, cover = P.Cover, h = Daylight.I.hour; bool off = Q.Dead || Q.Resting || Q.Ending || Q.Stormy || hold > Time.time || P.Swims && Q.Flooded;
            // what it notices
            Vector3 eye = HeadAt + Vector3.up * .8f; float ang = Vector3.Angle(transform.forward, Flat(to)), range = (Daylight.I.Night ? 62 : 104) * P.Notice * (ang < 75 ? 1 : .42f); if (P.Digging && cover < 3) range = Mathf.Max(range, 34); Sees = !off && cover < 1.8f && flat < range && !Physics.Linecast(eye, P.Eye + Vector3.up * .25f, Mask, QueryTriggerInteraction.Ignore);
            float up = Sees ? Mathf.Lerp(.35f, 1.7f, 1 - flat / Mathf.Max(range, 1)) * (shy > 0 ? .25f : 1) : -.16f; Alert = Mathf.Clamp01(Alert + dt * up); body.lookAt = Alert > .25f || Hot ? P.Eye : (Vector3?)null; float want = 0; Vector3 at = me + transform.forward * 10; bool awake = h > 5.8f && h < 9.3f || h > 16.6f && h < 21.5f; if (hole == 1 && Q.D.day < 2) awake = false;
            switch (State)
            {
                case S.Rest: if (Alert > .4f) { Go(S.Look); break; } if (awake && t > 9 || t > 70) { Next(); Go(S.Walk); } break;
                case S.Walk: at = goal; want = 5.6f * size; if (Alert > .4f) { Go(S.Look); break; } if (Flat(goal - me).magnitude < 9 || goalT < 0) { if (awake) Next(); else { goal = Shore(); goalT = 60; if ((goal - me).magnitude < 26) Go(S.Rest); } } break;
                case S.Look: at = you; if (Alert > .97f && shy <= 0) { Chases++; Sfx.At("protero_voice", HeadAt, 1, 260); last = you; Go(S.Chase); Q.Hunted(this); } else if (Alert < .12f || t > 14) Go(awake ? S.Walk : S.Rest); break;
                case S.Chase:
                    if (Sees || flat < 20 && cover < 1.8f) last = you; at = last; want = 13.4f * Mathf.Sqrt(size); if (cover >= 1.8f) { thrusts = 0; Go(S.Wait); break; }
                    if (off || t > 17 && flat > 16 || t > 26 || !Sees && Flat(last - me).magnitude < 8) { Lost++; Q.Escaped(0); Go(S.Away); break; } if (flat < 17.5f * size && ang < 38) { Sfx.At("protero_hiss", HeadAt, 1, 110); Go(S.Wind); Q.Drawn(this); } break;
                case S.Wind: at = you; want = 0; lunge = Mathf.MoveTowards(lunge, -.25f, dt * 1.4f); if (cover >= 1.8f) { thrusts = 0; Go(S.Wait); } else if (t > .85f) { struck = false; Snaps++; Sfx.At("protero_snap", HeadAt, 1, 120); Go(S.Snap); } break;
                case S.Snap: want = t < .2f && flat > 9.5f * size ? 34 : 0; lunge = t < .5f ? Mathf.Sin(Mathf.Clamp01(t / .5f) * Mathf.PI) : 0; if (!struck && t < .4f && !off && (HeadAt - P.Eye).magnitude < 4.1f * size) { struck = true; Hits++; Q.Hurt(.36f, "A Proterosuchus caught you.", HeadAt); } if (t > 1.1f) { if (struck) { shy = 14; Alert = .2f; Go(S.Away); } else Go(S.Chase); } break;
                case S.Wait:
                { Vector3 m = E.Mouth(you + Vector3.up * .8f), d = Flat(me - m); d = d.sqrMagnitude < 1 ? -transform.forward : d.normalized; Vector3 st = m + d * (11.2f * size); at = Flat(st - me).magnitude > 4 ? st : m; want = Flat(st - me).magnitude > 4 ? 11 : 0; if (off || cover < .8f && t > .3f) { Alert = 1; last = you; Go(off ? S.Away : S.Chase); break; } if (want == 0 || t > 6) { if (cover < Reach && Flat(m - HeadAt).magnitude < 11 * size) { if (t > (thrusts > 0 ? 2.4f : .6f)) { /* after the first bite there is time to go deeper */ Probes++; Sfx.At("protero_snout", m, 1, 90); Go(S.Probe); Q.Probed(this); } } else if (t > (thrusts > 0 ? 1.5f : 5)) { Lost++; Q.Escaped(1); Go(S.Away); } } break; }
                case S.Probe: { Vector3 m = E.Mouth(you + Vector3.up * .8f); at = m; body.lookAt = m + (you - m).normalized * 2 - Vector3.up * 2; lunge = Mathf.MoveTowards(lunge, .55f, dt * .7f); if (cover < .6f) { last = you; Go(S.Chase); } else if (t > 1.5f) { struck = false; Sfx.At("protero_snap", (HeadAt + you) / 2, 1, 90); Go(S.Thrust); } break; }
                case S.Thrust: { Vector3 m = E.Mouth(you + Vector3.up * .8f); at = m; body.lookAt = m + (you - m).normalized * 2 - Vector3.up * 2; lunge = t < .45f ? .55f + .6f * Mathf.Sin(t / .45f * Mathf.PI) : Mathf.MoveTowards(lunge, 0, dt * 2); if (!struck && t > .12f) { struck = true; if (cover < Reach && !off) { Hits++; Q.Hurt(.28f, "A Proterosuchus dug you out.", m); } else if (!off) Q.Escaped(1); } if (t > 1.2f) { if (++thrusts >= 2) { shy = 20; Alert = .1f; Go(S.Away); } else Go(S.Wait); } break; }
                case S.Away: if (t < .1f) { goal = Shore(); goalT = 60; } at = goal; want = t < 6 ? 9 : 6; Alert = Mathf.Min(Alert, .35f); if (t > 9 || Flat(goal - me).magnitude < 8) { Next(); Go(S.Walk); } break;
            }
            if (State is not (S.Wind or S.Snap or S.Probe or S.Thrust)) lunge = Mathf.MoveTowards(lunge, 0, dt * 2); if (State is S.Chase or S.Look && flat < 11 * size) want = 0;
            // steering round stones and trunks
            Vector3 g = Flat(at - me); if (want > 0 && g.sqrMagnitude > .1f) { g = g.normalized; Vector3 push = Vector3.zero; foreach (var o in W.hard) { Vector3 q = new Vector3(me.x - o.x, 0, me.z - o.y); float r = o.z + 5.5f * size, d = q.magnitude; if (d > r + 14 || d < .01f) continue; float f = Mathf.Clamp01((r + 12 - d) / 12); if (Vector3.Dot(-q, g) > -2) { Vector3 s = Vector3.Cross(Vector3.up, q / d); if (Vector3.Dot(s, g) < 0) s = -s; push += s * (f * 1.3f) + q / d * (f * (d < r ? 1.2f : .35f)); } } g = bark.Turn((g + push).normalized); }
            float ty = g.sqrMagnitude > .1f ? Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg : yaw, was = yaw; if (State == S.Rest) ty = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, (Hot ? 125 : 45) * dt); body.turn = Mathf.Lerp(body.turn, Mathf.DeltaAngle(was, yaw) / dt / 70, .12f); sp = Mathf.MoveTowards(sp, want * Mathf.Clamp01(1.25f - Mathf.Abs(Mathf.DeltaAngle(yaw, ty)) / 80), (want < sp ? 60 : State == S.Snap ? 260 : 15) * dt);
            me += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (sp * dt); me = bark.Keep(body, me, yaw, sp, dt); me.x = Mathf.Clamp(me.x, -205, 205); me.z = Mathf.Clamp(me.z, -205, 205); transform.position = me; Put(dt * 8);
            body.speed = sp; body.stride += sp * dt / body.strideLength; body.lunge = lunge; body.crouch = Mathf.MoveTowards(body.crouch, State == S.Rest ? 1.6f : State is S.Probe or S.Thrust or S.Wind ? .9f : 0, dt * 1.2f); if (!Hot && (voice -= dt) < 0) { voice = Random.Range(35, 80); if (flat < 170) Sfx.At("protero_voice", HeadAt, .35f, 230); }
        }
        readonly Bark bark = new Bark(); void Next() { var E = Earth.I; Vector3 c = DryLand.I.holes[hole]; for (int i = 0; i < 30; i++) { bool by = i < 12 && Digger.I && shy <= 0 && Random.value < .45f; /* now and then it searches where you are */ var p = (by ? Digger.I.Feet : c) + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * (by ? Random.Range(38, 62) : Random.Range(35, 125)); if (Mathf.Abs(p.x) > 195 || Mathf.Abs(p.z) > 195 || !Clear(p, 8)) continue; if ((p - DryLand.I.den).magnitude < 34) continue; goal = p; goalT = 40; return; } goal = c; goalT = 40; }
        void Put(float k)
        {
            var E = Earth.I; Vector3 p = transform.position, f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, r = Vector3.Cross(Vector3.up, f); float a = E.H(p + f * (5.5f * size)), b = E.H(p - f * (2 * size)), l = E.H(p - r * 2), q = E.H(p + r * 2), y = Mathf.Lerp(a, b, .6f); if (DryLand.I) y = Mathf.Max(y, DryLand.I.level - 1.6f * size); p.y = Mathf.Lerp(p.y, y, Mathf.Clamp01(k)); transform.position = p;
            var n = Vector3.Cross(f * (7.5f * size) + Vector3.up * (a - b), r * 4 + Vector3.up * (q - l)).normalized; if (n.y < 0) n = -n; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(f, n), n), Mathf.Clamp01(k));
        }
    }
}
