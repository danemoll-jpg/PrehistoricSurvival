using UnityEngine;

namespace Prehistoric
{
    // Basilosaurus: sixteen metres of whale that hunts whales. He is fast straight ahead and slow to turn, and he cannot follow you into shallow water.
    // Every rush is announced. Swim aside at the last moment, go into the shallows, hide in the grass or behind a rock; grown, call the family together.
    public sealed class Titan : SeaKin
    {
        public enum S { Far, Stalk, Wind, Rush, Turn, Away } public S State { get; private set; } public float Alert { get; private set; } public int Rushes, Hits, Dodged, Lost, Driven, Rams; public float hold; public SeaKin prey; /* the calf, in the year after */ float t, shy = 20, quiet, groan, goalT; int passes; bool struck; Vector3 goal, felt; public float Shallow = 46;
        public bool Hot => State is S.Wind or S.Rush or S.Turn; public bool Here => hold < Time.time; public float Since => t; public const float Fast = 96;
        protected override void Start() { base.Start(); noBreath = true; turnRate = 26; low = 16; Show(Here); }
        void Set(S s) { if (Pad.Scripted && SeaCheck.Talk) Debug.Log($"[Titan] {State} -> {s} after {t:0.0} s, alert {Alert:0.00}, {(Fluke.I.Eye - HeadAt).magnitude:0} away"); State = s; t = 0; }
        Vector3 Deep(Vector3 near, float lo, float hi) { var R = River.I; Vector3 best = new Vector3(0, -160, 2700); for (int i = 0; i < 60; i++) { Vector3 p = near + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(lo, hi); if (p.x < R.lo.x || p.x > R.hi.x || p.z > R.hi.y || p.z < SeaLand.Ridge + 120) continue; float d = R.Depth(p); if (d < 80) continue; best = new Vector3(p.x, R.level - Mathf.Min(d * .62f, 190), p.z); break; } return best; }
        public void Restart(Vector3 from, Vector3? at = null) { State = S.Far; t = 0; Alert = 0; shy = 14; passes = 0; goalT = 0; var p = at ?? Deep(from, 380, 620); Put(p, Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward); goal = p; Show(Here); }
        public void Wake(Vector3 at) { hold = 0; Show(true); shy = 0; Alert = .5f; felt = at; passes = 0; Set(S.Stalk); }
        /// <summary>He passes by and does not see you (the lesson).</summary>
        public void Pass(Vector3 from, Vector3 to) { hold = 0; Show(true); Put(from, to - from); goal = to; shy = 1e9f; State = S.Far; t = 0; goalT = 1e9f; passing = true; } bool passing; public bool Passed => passing && (goal - Middle).magnitude < 60; public void EndPass() { passing = false; shy = 40; goalT = 0; }
        public void Leave(float s = 60) { shy = s; Alert = 0; Set(S.Away); }
        /// <summary>The whole family comes at him.</summary>
        public void Drive() { Driven++; Sfx.At("titan_hurt", HeadAt, 1, 400); Leave(110); }
        /// <summary>Somebody runs into his side while he rushes: it throws him off.</summary>
        public bool Ram() { if (!(State is S.Rush or S.Wind or S.Turn) || t < .1f && State == S.Turn) return false; Rams++; Sfx.At("titan_hurt", HeadAt, 1, 400); vel *= .4f; dir = Vector3.Slerp(dir, Vector3.Cross(Vector3.up, dir), .4f).normalized; passes++; Set(S.Turn); return true; }
        /// <summary>Nearest distance from a point to his body.</summary>
        public float Off(Vector3 p) { Vector3 a = HeadAt, b = TailAt, d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude - 7 * 1.6f; }
        protected override void Update()
        {
            var P = Fluke.I; var Q = SeaRules.I; var R = River.I; if (!P || !Q || !R) return; Show(Here); if (!Here) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; shy -= dt; goalT -= dt; groan -= dt; Vector3 me = Middle, you = prey ? prey.Middle : P.transform.position, eye = prey ? prey.HeadAt : P.Eye; float dist = (you - me).magnitude, deep = R.Depth(you); bool off = Q.Dead || Q.Resting || Q.Ending || Q.Peace, safe = deep < Shallow || you.z < SeaLand.Ridge - 40 && !prey;
            bool blind = SeaLand.I.Behind(HeadAt, eye); float hide = P.Speed < 11 ? SeaLand.I.Cover(you) : 0, feel = off || safe ? 0 : prey ? 1 : P.Notice * (1 - .92f * hide) * (blind ? .12f : 1) * Mathf.Clamp01(1.25f - dist / (P.Flying ? 620 : P.Running ? 520 : 330)); if (shy > 0) feel = 0; Alert = Mathf.Clamp01(Alert + dt * (feel > .06f ? feel * .26f : blind || hide > .4f ? -.20f : -.10f)); if (feel > .1f || !off && !safe && dist < 90 && !blind && hide < .4f) { felt = you + P.Vel * .3f; quiet = 0; } else quiet += dt; float fast = 0; Vector3 to = goal; turnRate = 26; open = .0f;
            switch (State)
            {
                case S.Far: fast = passing ? 30 : 17; if (!passing && ((goal - me).magnitude < 60 || goalT < 0)) { goal = Deep(you.z < SeaLand.Ridge ? new Vector3(you.x, 0, SeaLand.Ridge + 300) : you, 260, 560); goalT = 45; } to = goal; if (Alert > .35f) { Set(S.Stalk); Sfx.At("titan_groan", HeadAt, 1, 900); } else if (groan < 0 && dist < 700) { groan = Random.Range(24, 44f); Sfx.At("titan_groan", HeadAt, .8f, 900); } break;
                case S.Stalk: { Vector3 b = you - (P.Speed > 6 && !prey ? P.Vel.normalized : (you - me).normalized) * 170; b.y = Mathf.Max(you.y - 70, R.Bed(b.x, b.z) + 24); to = b; bool close = dist < 125 && t < 16; /* he needs room for his run, and you need time to see it */ if (close) to = me + (me - you).normalized * 100 + Vector3.Cross(Vector3.up, me - you).normalized * 60; fast = 40; turnRate = 40; if (!prey && t > 6 && (quiet > 7 || t > 45)) { Lose(Q, 1); break; } /* nothing seen or heard of you for a while: he gives up looking */ if (Alert < .06f) Set(S.Far); else if (Alert > .86f && !close && dist < 260 && !safe && !blind) { passes = 0; Set(S.Wind); Q.Hunted(this); Sfx.At("titan_charge", HeadAt, 1, 900); } break; }
                case S.Wind: to = you; fast = 14; turnRate = 75; open = 1; if (off || safe && !prey) { Lose(Q, 0); break; } if (t > 1.7f && Vector3.Angle(dir, you - me) < 12 || t > 4) { struck = false; Rushes++; Set(S.Rush); } break;
                case S.Rush:
                    to = you + (prey ? prey.Way : P.Vel) * Mathf.Clamp(dist / Fast, 0, .8f) * .7f; fast = Fast; turnRate = 25; open = 1; { float miss = (Mouth - eye).magnitude, body0 = (Mouth - you).magnitude; if (!struck && !off && Mathf.Min(miss, body0) < 13.5f) { struck = true; Hits++; if (prey) Q.CalfHurt(this); else { Q.Hurt(.42f, "Basilosaurus caught you.", HeadAt); P.Push(dir * 40 + Vector3.Cross(Vector3.up, dir) * 25); } passes++; Set(S.Turn); break; } }
                    if (Vector3.Dot(you - me, dir) < 0 || t > 7) { if (!struck) { Dodged++; Q.Missed(this); } passes++; Set(S.Turn); break; } if (safe && !prey && dist > 60) Lose(Q, 0); break;
                case S.Turn: fast = 62; to = me + dir * 100 + Vector3.up * (you.y > me.y ? 10 : 0); if (t > 1.6f) { to = you; turnRate = 46; fast = 42; } if (passes >= (prey ? 99 : 3)) { Lose(Q, 2); break; } if (off || safe && !prey) { Lose(Q, 0); break; } if (quiet > 3.2f && t > 2) { Lose(Q, 1); break; } if (t > 3 && dist > 110 && Vector3.Angle(dir, you - me) < 40) { Set(S.Wind); Sfx.At("titan_charge", HeadAt, 1, 900); Q.Again_(this); } else if (t > 16) Lose(Q, 2); break;
                case S.Away: fast = 46; if (t < .1f) goal = Deep(you, 480, 760); to = goal; if (t > 14 || (goal - me).magnitude < 70) { Set(S.Far); goalT = 0; } break;
            }
            Vector3 d = to - me; d = d.sqrMagnitude > 1 ? d.normalized : dir; if (!passing) { Vector3 a = me + dir * (70 + vel.magnitude * .7f); if (R.Depth(a) < Shallow + 8 && !(State == S.Rush && dist < 70)) { d = (d * .5f + R.Deeper(a, 60) * 1.6f).normalized; turnRate = Mathf.Max(turnRate, 60); } } if (R.Depth(me) < Shallow - 6 && !passing) { d = R.Deeper(me, 80); turnRate = 90; if (State == S.Rush) Lose(Q, 0); }
            Swim(d, fast, dt); /* its picture was made with the mouth open: -.55 is shut */ body.jawOpen = Mathf.MoveTowards(body.jawOpen, open > .5f ? .45f : -.55f, dt * 2.4f);
        }
        void Lose(SeaRules Q, int how) { Lost++; Alert = 0; shy = how == 2 ? 60 : 34; Set(S.Away); Q.Escaped(this, how); }
    }
}
