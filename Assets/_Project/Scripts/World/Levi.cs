using UnityEngine;

namespace Prehistoric
{
    // Livyatan, a sperm whale with teeth longer than a hand. He finds you in the dark with clicks: slow while he searches, faster and faster when he has you, and then he comes. Now and then he has to go up for air, and you do not.
    public sealed class Levi : SeaKin
    {
        public enum S { Gone, Search, Aim, Run, Past, Up, Breathe, Eat, Leave } public S State { get; private set; } public int Hits, Missed, Bitten, Ate; public bool Hot => State is S.Aim or S.Run; public float Since => t; /// <summary>0..1: how fast his clicks come.</summary>
        public float Rate { get; private set; } public float Flash { get; private set; } float t, click, side = 1, chew; int runs; bool hit; Vector3 C => MegaRules.I.Carcass;
        protected override void Start() { base.Start(); noBreath = true; low = 18; if (State == S.Gone) Show(false); } void Set(S s) { State = s; t = 0; }
        public void Come(Vector3 at) { Hits = Missed = Bitten = Ate = runs = 0; Put(at, C - at); Show(true); Set(S.Search); click = 0; } public void Go() { Show(false); Set(S.Gone); transform.position = new Vector3(0, -2000, 6000); }
        public float Off(Vector3 p) { Vector3 a = HeadAt, d = TailAt - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
        /// <summary>You bite him while he lies at the surface: he goes away for a while.</summary>
        public bool Bite(Vector3 m) { if (State is not (S.Breathe or S.Up or S.Past or S.Eat) || Off(m) > 19) return false; Bitten++; vel = dir * 60; runs = 0; Sfx.At("titan_hurt", HeadAt, 1, 700); Set(S.Leave); return true; }
        public void End() { if (State != S.Gone) { Set(S.Leave); gone = true; } } bool gone;
        protected override void Update()
        {
            var P = Fluke.I; var Q = MegaRules.I; var R = River.I; if (State == S.Gone || !P || !Q || !R) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; Vector3 me = Middle, you = P.Eye, to = me + dir * 100; float d = (you - me).magnitude, fast = 26, mouth = 0; turnRate = 30; Rate = State switch { S.Search => .12f, S.Aim => .25f + .75f * Mathf.Clamp01(t / 3.2f), S.Run => 1, _ => 0 };
            if (Rate > 0 && (click -= dt) < 0) { click = Mathf.Lerp(1.1f, .055f, Mathf.Pow(Rate, .6f)); Flash = 1; Sfx.At("levi_click", HeadAt, Mathf.Lerp(.6f, 1, Rate), 1400); } Flash = Mathf.MoveTowards(Flash, 0, dt * 6);
            switch (State)
            {
                case S.Search: { Vector3 o = me - C; o.y = 0; to = C + Quaternion.Euler(0, 32 * side, 0) * o.normalized * 270; to.y = -120; fast = 50; turnRate = 45; if (t > (runs == 0 ? 5 : 3.5f)) { if (Q.Away) { Set(S.Eat); break; } if (d > 120) { Set(S.Aim); Q.Aims(); } } break; }
                case S.Aim: to = you; fast = 16; turnRate = 80; mouth = .3f; if (t > 3.4f && Vector3.Angle(dir, you - me) < 12 || t > 6) { hit = false; Set(S.Run); } break;
                case S.Run: to = you + P.Vel * .2f; fast = 102; turnRate = 16; mouth = 1; if (!hit && Mathf.Min((Mouth - you).magnitude, (Mouth - P.Body).magnitude) < 19) { hit = true; Hits++; P.Push(dir * 60); Q.Rammed(HeadAt); } if (hit || Vector3.Dot(you - me, dir) < 0 || t > 6) { if (!hit) { Missed++; Q.Dodged(); } runs++; Set(S.Past); } break;
                case S.Past: fast = t < 1 ? 70 : 34; turnRate = 22; to = me + dir * 100 + Vector3.up * (me.y < -150 ? 40 : 0); if (t > 2.6f) { side = -side; if (runs >= 2) { Set(S.Up); Q.Needs(); } else Set(S.Search); } break;
                case S.Up: { Vector3 o = me - C; o.y = 0; to = C + o.normalized * 190; to.y = R.level; fast = 62; turnRate = 60; if (me.y > R.level - 24) { Set(S.Breathe); Blow(); } else if (t > 12) Set(S.Breathe); break; }
                case S.Breathe: to = me + Vector3.ProjectOnPlane(dir, Vector3.up) * 40; to.y = R.level - 9; fast = 7; if (puffs < (int)(t / 3)) { puffs++; Blow(); } if (t > 12) { puffs = runs = 0; Set(S.Search); } break;
                case S.Eat: to = C; fast = 55; turnRate = 70; mouth = d < 999 && (Mouth - C).magnitude < 40 ? 1 : .2f; if ((Mouth - C).magnitude < 30) { fast = 6; if ((chew += dt) > 2.6f) { chew = 0; Ate++; Q.HeEats(Mouth); } } if (!Q.Away || t > 24) { chew = 0; Set(S.Search); } break;
                case S.Leave: to = me + (me - C).normalized * 200; to.y = -230; fast = 76; turnRate = 60; if (gone && t > 9) { gone = false; Go(); return; } if (!gone && t > 17) Set(S.Search); break;
            }
            Vector3 w = to - me, a = me + dir * 90; w = w.sqrMagnitude > 1 ? w.normalized : dir; if (R.Depth(a) < 90 && State != S.Run) w = (w * .5f + R.Deeper(a, 60) * 1.5f).normalized; Swim(w, fast, dt); body.jawOpen = Mathf.MoveTowards(body.jawOpen, mouth, dt * 2.4f);
        }
        int puffs;
    }
}
