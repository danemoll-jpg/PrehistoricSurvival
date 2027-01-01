using UnityEngine;

namespace Prehistoric
{
    // The grown shark that hunts in the bay. It swims its round; when it sees you it turns its head first, and only then comes. It does not fit into the clefts, and after a while it gives up.
    public sealed class Prowl : SeaKin
    {
        public enum S { Gone, Round, See, Hunt, Wait } public S State { get; private set; } public Vector3[] way; public int Seen, Bit; public float Sees { get; private set; } public float Since2 => t; float t, calm; int at; float side = 1;
        protected override void Start() { base.Start(); noBreath = true; if (State == S.Gone) Show(false); } void Set(S s) { State = s; t = 0; } public bool Hot => State is S.See or S.Hunt;
        public void Come(Vector3 from) { Put(from, MegaLand.I.bay - from); Show(true); Seen = Bit = 0; Sees = 0; calm = 0; at = 0; for (int i = 1; i < way.Length; i++) if ((way[i] - from).sqrMagnitude < (way[at] - from).sqrMagnitude) at = i; Set(S.Round); } public void Go() { Show(false); Set(S.Gone); transform.position = new Vector3(0, -2000, 6000); }
        protected override void Update()
        {
            var P = Fluke.I; var Q = MegaRules.I; var L = MegaLand.I; if (State == S.Gone || !P || !Q || !River.I) return; float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0) return; t += dt; calm -= dt; Vector3 me = Middle, you = P.Eye, to = way[at], q = you - me; float d = q.magnitude, fast = 23, mouth = 0; int c = L.In(you); turnRate = 40; bool hid = c >= 0 || SeaLand.I.Behind(me, you);
            float see = hid || calm > 0 ? 0 : Mathf.InverseLerp(270, 120, d) * (d < 60 || Vector3.Angle(dir, q) < 75 ? 1 : .25f) * (P.Quiet ? .35f : P.Running ? 1.5f : 1); Sees = Mathf.Clamp01(Sees + dt * (see > 0 ? see * .75f : -.35f));
            switch (State)
            {
                case S.Round: if ((Flat(to) - Flat(me)).magnitude < 45) at = (at + 1) % way.Length; if (Sees >= 1) { Set(S.See); Seen++; Q.Seen(); } break;
                case S.See: to = you; fast = 14; turnRate = 110; if (t > 1.3f) Set(S.Hunt); break;
                case S.Hunt: to = you; fast = 64; turnRate = 62 + 40 * Mathf.Max(0, t - 2.5f) /* turning on the spot does not save you for long */; if (t > 2 && d < 90 && Vector3.Angle(dir, q) > 50) fast = 24; mouth = d < 70 ? 1 : .3f; if (c >= 0) { side = Random.value < .5f ? -1 : 1; Set(S.Wait); Q.Safe(); } else if ((Mouth - you).magnitude < 15 || (Mouth - P.Body).magnitude < 13) { Bit++; P.Push(dir * 30); calm = 6; Sees = 0; Set(S.Round); Q.Snapped(HeadAt); } else if (t > 13 || hid && t > 5) { calm = 5; Sees = 0; Set(S.Round); } break;
                case S.Wait: { Vector3 k = c >= 0 ? L.Crack(c) : you, o = Flat(me - k); to = k + Quaternion.Euler(0, 40 * side, 0) * o.normalized * 78 + Vector3.up * 10; fast = 30; turnRate = 80; if (c < 0 && t > 1.5f && d < 200) { Set(S.Hunt); break; } if (t > 7) { calm = 7; Sees = 0; at = (at + way.Length / 2) % way.Length; Set(S.Round); Q.Gives(); } break; }
            }
            Vector3 w = to - me; foreach (var k in L.cracks) { Vector3 o = Flat(me - (Vector3)k); float n = k.w + 34; if (o.magnitude < n) w += o.normalized * ((n - o.magnitude) * 12); } Swim(w.normalized, fast, dt); body.jawOpen = Mathf.MoveTowards(body.jawOpen, mouth, dt * 3);
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
