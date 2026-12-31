using UnityEngine;

namespace Prehistoric
{
    // What is a danger to you at the river mouth: a crocodile that comes for the blood of your kill, and an old bull of your own kind who wants you out of his water.
    // Every attack is announced. You can always do something: show your teeth, bite first, let go of the kill, lie still, or go up the bank.
    public sealed class Hunter : Cetus
    {
        public enum S { Lurk, Creep, Hunt, Wind, Strike, Away } public bool bull; public S State { get; private set; } public float Alert { get; private set; } public int Strikes, Hits, Lost, Daunted, Bitten; public float hold; Vector3 goal, felt, aim; float t, goalT, shy, quiet, daunt, dauntT; bool struck; public const float Reach = 13; static Hunter busy;
        public bool Hot => State is S.Hunt or S.Wind or S.Strike; public bool Here => hold < Time.time; public int Need => bull ? 14 : 8; /// <summary>Grown enough that showing your teeth sends it away.</summary>
        public bool Fears => EstuaryRules.I.D.strength >= Need; float Deepest => 5.2f * size;
        protected override void Start() { base.Start(); Show(Here); }
        void Go(S s) { if (Pad.Scripted && EstuaryCheck.Talk) Debug.Log($"[Hunter] {(bull ? "bull" : "crocodile")} {State} -> {s} after {t:0.0} s, quiet {quiet:0.0}, felt {Lurker.I.Notice:0.00}, still {Lurker.I.Frozen}, alert {Alert:0.00}, {(Lurker.I.Eye - HeadAt).magnitude:0} away"); State = s; t = 0; if (s == S.Hunt) busy = this; else if (busy == this && !Hot) busy = null; }
        Vector3 Deep(Vector3 near, float lo, float hi) { var R = River.I; Vector3 best = new Vector3(R.pools[bull ? 2 : 0].at.x, 0, R.pools[bull ? 2 : 0].at.y); for (int i = 0; i < 50; i++) { Vector3 p = near + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(lo, hi); if (Mathf.Abs(p.x) < 230 && p.z > (bull ? 300 : -150) && p.z < 1010 && R.Depth(p) > 9) { best = p; break; } } best.y = 0; return best; }
        public void Restart(Vector3 from, Vector3? at = null) { State = S.Lurk; Alert = 0; shy = 16; goalT = 0; if (busy == this) busy = null; var p = at ?? Deep(from, 110, 200); p.y = River.I.level - Float; Put(p, Random.Range(0, 360)); goal = p; Show(Here); }
        /// <summary>You open your mouth at it. True: it gives way.</summary>
        public bool Dare() { if (!Here || State is S.Strike or S.Away || !(Hot || State == S.Creep)) return false; if (Fears) { Daunted++; shy = 55; Alert = 0; Go(S.Away); return true; } if (dauntT <= 0) { daunt = 2.6f; dauntT = 14; if (State == S.Wind) Go(S.Hunt); } return false; }
        /// <summary>It has the scent already.</summary>
        public void Wake() { shy = 0; Alert = .5f; felt = Lurker.I.transform.position; Go(S.Creep); }
        public void Bite() { if (State == S.Away && shy > 30) return; Bitten++; shy = 60; Alert = 0; vel = -transform.forward * 9; Go(S.Away); }
        public void Leave(float s = 50) { shy = s; Alert = 0; if (State != S.Away) Go(S.Away); }
        protected override void Update()
        {
            var P = Lurker.I; var Q = EstuaryRules.I; var R = River.I; if (!P || !Q || !R) return; Show(Here); if (!Here) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; shy -= dt; goalT -= dt; daunt -= dt; dauntT -= dt; Vector3 me = transform.position, you = P.transform.position; float dist = Flat(HeadAt - P.Eye).magnitude, shore = P.Wet ? 0 : MouthLand.Shore(you); bool off = Q.Dead || Q.Resting || Q.Ending || Q.Peace, safe = !P.Wet && shore > Reach, meat = Q.Carry && Q.Blood > 0, scent = Q.Blood > 4 && (Q.Carry || !Hot); // blood leads it near, but once you have let go it hunts by what it feels: lying still works
            float feel = off || safe ? 0 : P.Notice * (P.Speed < 9 && MouthLand.I.Cover(you) > .5f ? .15f : 1) * Mathf.Clamp01(1.25f - dist / (bull ? P.Running ? 105 : 72 : 52)); if (!off && !safe && !bull && scent) feel = Mathf.Max(feel, .42f * Mathf.Clamp01(1.4f - dist / 260)); if (bull && you.z < 285) feel = 0; if (shy > 0) feel *= shy > 20 ? 0 : .2f; if (busy && busy != this) feel *= .3f; Alert = Mathf.Clamp01(Alert + dt * (feel > .045f ? feel * (bull ? .55f : .42f) : -.16f)); if (feel > .07f) { felt = you; quiet = 0; } else quiet += dt; float fast = 0; Vector3 to = goal;
            switch (State)
            {
                case S.Lurk: fast = 5.5f * size; if (Flat(goal - me).magnitude < 9 || goalT < 0) { goal = Deep(you, 45, 150); goalT = 30; } if (Alert > .34f) Go(S.Creep); break;
                case S.Creep: fast = dist < 34 ? 1.5f : 11; to = felt; if (Alert < .08f) { Go(S.Lurk); goalT = 0; } else if (Alert >= .9f && !safe && dist < 95 && !(busy && busy != this)) { Go(S.Hunt); Q.Hunted(this); } break;
                case S.Hunt:
                    fast = daunt > 0 ? 1.5f : 18; to = felt; if (off || quiet > 1.5f) { Lost++; Go(S.Away); shy = 22; Alert = 0; Q.Escaped(this, off ? -1 : 2); break; } if (safe && t > 1) { Lost++; Go(S.Away); shy = 16; Alert = .1f; Q.Escaped(this, 0); break; }
                    if (daunt <= 0 && t > 3.0f /* time to read the warning */ && dist < 20 + 4 * size && Vector3.Angle(transform.forward, Flat(you - me)) < 55) { Go(S.Wind); Sfx.At(bull ? "bull_roar" : "protero_hiss", HeadAt, 1, 130); Q.Drawn(this); } if (t > 30) { Lost++; Go(S.Away); shy = 25; Alert = 0; } break;
                case S.Wind: aim = P.Eye + P.Vel * .15f; if (off || quiet > .8f || safe) { Lost++; Go(S.Away); shy = 18; Alert = 0; Q.Escaped(this, safe ? 0 : 2); break; } if (t > 1.0f) { Go(S.Strike); struck = false; Strikes++; vel = Flat(aim - HeadAt).normalized * (40 + 3 * size); Sfx.At("lunge_splash", me, 1, 150); R.Ring(HeadAt, 1.6f); Sfx.At("protero_snap", HeadAt, .9f, 120); } break;
                case S.Strike: if (!struck && !off && !safe && Mathf.Min((Mouth - P.Eye).magnitude, (Mouth - P.Mouth).magnitude) < 5.2f * size) { struck = true; Hits++; shy = 26; if (meat && !bull) { Q.Robbed(this); } else { Q.Hurt(bull ? .34f : .30f, bull ? "The old bull caught you." : "The crocodile caught you.", HeadAt); P.Push(vel.normalized * 15); } } if (t > .6f) { Go(S.Away); shy = Mathf.Max(shy, 9); Alert = Mathf.Min(Alert, .4f); } break;
                case S.Away: fast = 13; if (t < .1f) goal = Deep(you, 90, 190); if (t > 9) { Go(S.Lurk); goalT = 20; Alert = 0; } to = goal; break;
            }
            if (State == S.Strike) { vel *= 1 - dt * 1.4f; Vector3 nx = me + Flat(vel) * dt * 2; if (R.Depth(nx) < 2) vel = Vector3.zero; Step(vel, 0, R.level - Float + 1.2f, dt, 200, true, vel.sqrMagnitude > 1 ? Flat(vel) : (Vector3?)null); }
            else { Vector3 d = Flat(to - me); d = d.sqrMagnitude > 1 ? d.normalized : transform.forward; Vector3 ah = me + transform.forward * (12 + vel.magnitude * .5f); if (R.Depth(ah) < Deepest && fast > 0) d = (d * .4f + R.Deeper(ah, 10) * 1.4f).normalized; if (R.Depth(me) < Deepest) { d = R.Deeper(me, 12); fast = Mathf.Max(fast, 7); } if (State is S.Hunt or S.Wind) { float gap = 13 + 3 * size; if (dist < gap - 3) { d = Flat(HeadAt - P.Eye).normalized; fast = 9; if (R.Depth(me + d * 14) < Deepest) fast = 0; } else if (dist < gap + 6) fast = State == S.Wind ? 1 : Mathf.Min(fast, 2 + Mathf.Max(0, dist - gap) * 1.5f); else if (State == S.Wind) fast = 3; } Step(d, fast, P.Under && Hot ? Mathf.Min(you.y - 6 * size, R.level - Float) : (float?)null, dt, Hot ? 135 : 60, false, State == S.Wind || State == S.Hunt && dist < 24 || daunt > 0 ? Flat(P.Eye - me) : (Vector3?)null); }
            open = State == S.Wind ? 1 : State == S.Strike ? t < .34f ? 1 : 0 : daunt > 0 ? .7f : 0; body.lookAt = Hot || Alert > .4f ? P.Eye : (Vector3?)null; body.lunge = Mathf.MoveTowards(body.lunge, State == S.Strike ? .5f : 0, dt * 4);
        }
    }
}
