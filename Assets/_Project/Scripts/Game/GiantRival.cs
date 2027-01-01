using UnityEngine;

namespace Prehistoric
{
    // Another Basilosaurus, bigger than you. He comes for your calf. His run is straight and announced; afterwards he is slow for a while, and then his side is open.
    public sealed class GiantRival : SeaKin
    {
        public enum S { Gone, Come, Circle, Wind, Run, Slow, Hurt, Leave } public S State { get; private set; } public SeaKin calf; public int Bites, Struck, Missed, AtCalf; public const int Need = 3; float t, groan, side = 1; bool hit, ran = true; /* after a bite he has to have made a run before he can be bitten again */ public float Since => t; public bool Hot => State is S.Wind or S.Run; public bool Open => ran && State is S.Slow or S.Circle or S.Come; Vector3 from;
        protected override void Start() { base.Start(); noBreath = true; low = 16; if (State == S.Gone) Show(false); }
        void Set(S s) { State = s; t = 0; }
        public void Come(Vector3 at) { Bites = AtCalf = 0; ran = true; Put(at, calf.Middle - at); Show(true); Set(S.Come); groan = 0; }
        public void Go() { Show(false); Set(S.Gone); transform.position = new Vector3(0, -900, 4000); }
        /// <summary>How far a point is from the line of his body.</summary>
        public float Off(Vector3 p) { Vector3 a = HeadAt, d = TailAt - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
        /// <summary>You snap at him: it counts from the side and from behind, never into his open jaws.</summary>
        public bool Bite(Vector3 mouth, Vector3 eye) { if (State is S.Gone or S.Hurt or S.Leave or S.Run || !ran || Off(mouth) > 13 * size) return false; if (State == S.Wind && Vector3.Angle(dir, eye - Middle) < 50) return false; Bites++; ran = false; Sfx.At("titan_hurt", HeadAt, 1, 500); vel = dir * 70; Set(Bites >= Need ? S.Leave : S.Hurt); from = eye; return true; }
        protected override void Update()
        {
            var P = Fluke.I; var Q = GiantRules.I; var R = River.I; if (State == S.Gone || !P || !Q || !R) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; groan -= dt; Vector3 me = Middle, you = P.Eye, to = me + dir * 100; float d = (you - me).magnitude, fast = 20, mouth = -.55f; turnRate = 30;
            switch (State)
            {
                case S.Come: to = calf.Middle; fast = 42; if (groan < 0) { groan = 9; Sfx.At("titan_groan", HeadAt, 1, 1200); } if (d < 220) { Set(S.Circle); side = Vector3.Dot(Vector3.Cross(Vector3.up, dir), you - me) > 0 ? 1 : -1; } else if ((calf.Middle - Mouth).magnitude < 26) { AtCalf++; Q.CalfBitten(); from = calf.Middle; Set(S.Hurt); } break;
                case S.Circle: { Vector3 o = me - you; o.y *= .3f; to = you + (Quaternion.Euler(0, 34 * side, 0) * o.normalized) * 165; to.y = you.y; if ((me - calf.Middle).magnitude > 330) to += (calf.Middle - me).normalized * 190; /* the fight stays near your calf */ fast = d < 125 ? 72 : 44; turnRate = 48; if (t > (Bites == 0 ? 3.5f : 2.4f) && d > 105) { Set(S.Wind); Sfx.At("titan_charge", HeadAt, 1, 900); Q.Winds(); } break; }
                case S.Wind: to = you; fast = 10; turnRate = 95; mouth = .45f; if (t > 1.6f && Vector3.Angle(dir, you - me) < 14 || t > 4) { hit = false; ran = true; Set(S.Run); } break;
                case S.Run: to = you + P.Vel * Mathf.Clamp(d / 96, 0, .7f) * .6f; fast = 96; turnRate = 20; mouth = .45f; if (!hit && Mathf.Min((Mouth - you).magnitude, (Mouth - P.Body).magnitude) < 15) { hit = true; Struck++; Q.Bitten(HeadAt); P.Push(dir * 40 + Vector3.Cross(Vector3.up, dir) * 20); Set(S.Slow); } else if (Vector3.Dot(you - me, dir) < 0 || t > 5) { if (!hit) { Missed++; Q.Dodged(); } Set(S.Slow); } break;
                case S.Slow: to = t < 1.2f ? me + dir * 100 : you; fast = t < .8f ? 60 : 17; turnRate = 15; if (t > 7.5f) { Set(S.Circle); side = -side; } break;
                case S.Hurt: to = me + (me - from).normalized * 100 + dir * 40 + ((me - calf.Middle).magnitude > 330 ? (calf.Middle - me).normalized * 130 : Vector3.zero); fast = 76; turnRate = 60; if (t > 2.6f) Set((calf.Middle - me).magnitude < d && d > 300 ? S.Come : S.Circle); break;
                case S.Leave: to = me + (me - calf.Middle).normalized * 200 + Vector3.down * 25; fast = 70; turnRate = 50; if (t > 14) Go(); break;
            }
            if (State == S.Gone) return; Vector3 q = to - me; q = q.sqrMagnitude > 1 ? q.normalized : dir; Vector3 a = me + dir * 90; if (R.Depth(a) < 52 && State != S.Run) q = (q * .5f + R.Deeper(a, 60) * 1.5f).normalized; Swim(q, fast, dt); body.jawOpen = Mathf.MoveTowards(body.jawOpen, mouth, dt * 2.4f);
        }
    }
}
