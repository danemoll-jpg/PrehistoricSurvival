using UnityEngine;

namespace Prehistoric
{
    // Ambulocetus, the walking whale. It lies in the stream like a crocodile, only its eyes above the water, and feels through its jaw what moves. It takes animals from the bank as well as in the water.
    // Lying still on the bottom it loses you; into thin water, a thicket of trunks or a hollow trunk it does not follow; from the bank it can only reach a little way. Every attack is announced.
    public sealed class Ambulo : MonoBehaviour
    {
        public enum S { Lurk, Creep, Hunt, Wind, Strike, Away } public Animal body; public S State { get; private set; } public float Alert { get; private set; } public int Strikes, Hits, Lost; public float hold = 1e9f; public const float Reach = 15, Need = 5; Transform head; Vector3 vel, goal, felt, aim; float t, goalT, shy, quiet, yaw, swirl, lie; bool struck, bank; Renderer[] rs; bool shown = true;
        public Vector3 HeadAt => head ? head.position + transform.forward * 1.8f : transform.position + Vector3.up * 2; public bool Hot => State is S.Hunt or S.Wind or S.Strike; public bool FromBank => bank; public bool Here => hold < Time.time;
        void Awake() => rs = GetComponentsInChildren<Renderer>(); void Start() { head = body.Bone("head"); Show(Here); }
        void Show(bool b) { if (shown == b) return; shown = b; foreach (var r in rs) r.enabled = b; }
        void Go(S s) { if (Pad.Scripted) Debug.Log($"[Ambulocetus] {State} -> {s} after {t:0.0} s, alert {Alert:0.00}, {(Wader.I.Feet - transform.position).magnitude:0} away"); State = s; t = 0; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        /// <summary>A place in deep water, some way off but not out of the game.</summary>
        Vector3 Deep(Vector3 near, float lo, float hi) { var R = River.I; Vector3 best = R.pools[R.PoolAt(near)].at; best = new Vector3(best.x, 0, best.y); for (int i = 0; i < 40; i++) { Vector3 p = near + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(lo, hi); if (Mathf.Abs(p.x) < 150 && p.z > -120 && p.z < 940 && R.Depth(p) > 7) { best = p; break; } } best.y = 0; return best; }
        /// <summary>Put somewhere else, calm (after you have died or slept).</summary>
        public void Restart(Vector3 from, Vector3? at = null) { State = S.Lurk; Alert = 0; shy = 14; goalT = 26; lie = 8; var p = at ?? Deep(from, 85, 150); p.y = River.I.level - 6; transform.position = p; goal = p; vel = Vector3.zero; Show(Here); }
        void Update()
        {
            var P = Wader.I; var Q = StreamRules.I; var R = River.I; if (!P || !Q || !R) return; Show(Here); if (!Here) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; shy -= dt; goalT -= dt; Vector3 me = transform.position, you = P.Feet; float dist = Flat(HeadAt - P.Eye).magnitude, deep = R.Depth(you), shore = P.Wet ? 0 : StreamLand.Shore(you); bool off = Q.Dead || Q.Resting || Q.Ending || Q.Hidden, dry = !P.Wet, safe = dry ? shore > Reach : deep < 3.9f && StreamLand.Shore(you) > 8;
            float range = (P.Notice > .8f ? 92 : 60) * (dry ? .8f : 1) * (Daylight.I.rain > .4f ? .7f : 1), feel = off || safe ? 0 : P.Notice * Mathf.Clamp01(1.25f - dist / range); if (shy > 0) feel *= .2f; Alert = Mathf.Clamp01(Alert + dt * (feel > .06f ? feel * .6f : -.2f)); if (feel > .09f) { felt = you; quiet = 0; } else quiet += dt; float fast = 0; Vector3 to = goal;
            switch (State)
            {
                case S.Lurk: fast = 5.5f; if (Flat(goal - me).magnitude < 6 || goalT < 0) { fast = 0; if ((lie -= dt) < 0) { lie = Random.Range(6f, 16); goal = Deep(you, 26, 80); goalT = 26; } } if (Alert > .32f) Go(S.Creep); break;
                case S.Creep: fast = 7.5f; to = felt; if (Alert < .1f) { Go(S.Lurk); goalT = 0; } else if (Alert >= .95f && !safe) { Go(S.Hunt); Q.Hunted(dry); } break;
                case S.Hunt:
                    fast = 17; to = felt; if (off || quiet > 1.7f) { Lost++; Go(S.Away); Alert = .1f; Q.Escaped(Q.Hidden ? 1 : dry ? 0 : 2); break; } if (safe && t > 1) { Lost++; Go(S.Away); Alert = .15f; Q.Escaped(0); break; }
                    bank = dry; if (t > 2 && dist < (dry ? Reach + 5 : 17) && Vector3.Angle(transform.forward, Flat(you - me)) < 60) { Go(S.Wind); Sfx.At("ambulo_growl", HeadAt, 1, 110); Q.Drawn(dry); } if (t > 24) { Lost++; Go(S.Away); Alert = 0; } break;
                case S.Wind: to = you; aim = you + P.Vel * .15f; if (off || P.Frozen && !dry && quiet > 1.4f) { Lost++; Go(S.Away); Alert = .1f; Q.Escaped(Q.Hidden ? 1 : 2); break; } if (t > .8f) { Go(S.Strike); struck = false; Strikes++; vel = Flat(aim - HeadAt).normalized * 40; Sfx.At("lunge_splash", me, 1, 150); R.Ring(HeadAt, 1.6f); Sfx.At("protero_snap", HeadAt, .9f, 120); } break;
                case S.Strike: if (!struck && !off && (HeadAt - P.Eye).magnitude < 4.6f && !(dry && shore > Reach)) { struck = true; Hits++; shy = 12; Q.Hurt(.38f, "Ambulocetus caught you.", HeadAt); P.Push(vel.normalized * 13); } if (t > .55f) { Go(S.Away); shy = Mathf.Max(shy, 6); } break;
                case S.Away: fast = 10; if (t < .1f) goal = Deep(you, 60, 120); if (t > 8) { Go(S.Lurk); goalT = 20; Alert = Mathf.Min(Alert, .2f); } break;
            }
            // steering: never into water too thin for it, but for the lunge itself
            if (State == S.Strike) vel *= 1 - dt * 1.3f; else { Vector3 d = Flat(to - me); d = d.sqrMagnitude > 1 ? d.normalized : transform.forward; float look = 9 + vel.magnitude * .4f; Vector3 ah = me + transform.forward * look; if (R.Depth(ah) < Need && fast > 0) d = (d * .4f + R.Deeper(ah, 10) * 1.4f).normalized; if (R.Depth(me) < Need) { d = R.Deeper(me, 12); fast = Mathf.Max(fast, 7); } if (fast > 0) d = StreamLand.I.Round(me, d, 3); if (State == S.Hunt && dist < 14 && dry) fast = 3; vel = Vector3.Lerp(vel, d * fast, 1 - Mathf.Exp(-dt * (State == S.Hunt ? 2.4f : 1.2f))); }
            Vector3 was = me; me += Flat(vel) * dt; if (State == S.Strike && StreamLand.Shore(me) > 11) { me = was; vel = Vector3.zero; } float bed = R.Bed(me.x, me.z), top = R.level - (bank && State is S.Wind or S.Strike ? 4.8f : 6.6f), wantY = State is S.Lurk or S.Creep || bank && State != S.Away ? top : Mathf.Clamp(you.y - .5f, bed + .4f, top); wantY = Mathf.Max(bed, wantY); me.y = Mathf.Lerp(me.y, wantY, 1 - Mathf.Exp(-dt * (State == S.Strike ? 9 : 1.8f))); if (me.y < bed) me.y = bed; transform.position = me;
            Vector3 face = State == S.Wind ? Flat(you - me) : vel.sqrMagnitude > 1 ? Flat(vel) : transform.forward; float ty = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, wasYaw = yaw; yaw = Mathf.MoveTowardsAngle(yaw, ty, dt * (Hot ? 150 : 45)); body.turn = Mathf.Lerp(body.turn, Mathf.DeltaAngle(wasYaw, yaw) / dt / 60 + Mathf.Sin(Time.time * (Hot ? 6 : 2)) * .5f, .15f); bool floats = me.y > bed + 1.5f; var up = floats ? Vector3.up : Vector3.Slerp(Vector3.up, R.Normal(me), .7f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0, yaw, 0) * Vector3.forward, up), up), 1 - Mathf.Exp(-dt * 8));
            body.airborne = floats; body.speed = floats ? 0 : vel.magnitude; body.stride += vel.magnitude * dt / body.strideLength; body.lookAt = Alert > .3f || Hot ? P.Eye : (Vector3?)null; body.jawOpen = Mathf.MoveTowards(body.jawOpen, State == S.Wind ? 1 : State == S.Strike && t < .3f ? 1 : 0, dt * 6); body.lunge = Mathf.MoveTowards(body.lunge, State == S.Strike ? .6f : 0, dt * 4); if (vel.magnitude > 3 && me.y > top - 1 && (swirl -= dt) < 0) { swirl = .5f; R.Ring(HeadAt, Hot ? 1 : .5f); }
        }
    }
}
