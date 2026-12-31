using UnityEngine;

namespace Prehistoric
{
    // The old Triceratops bull at the water. It warns, it stamps, and only then it charges, straight ahead. In front are the horns; its side is open, above all while it gets its breath back.
    public sealed class Threehorn : Heavy
    {
        public enum S { Stand, Warn, Stamp, Charge, Rest, Leave, Away } public S State { get; private set; } public float heart = 4; public const float Full = 4; public Vector3[] places; public Vector3 goal; public Vector3 Head => At + Fwd * 11 + Vector3.up * 9; public bool Gone => State is S.Leave or S.Away; public System.Action<S> Now; public System.Action Hit; public int Charges, Missed; int spot; float t, breath, dust; bool struck, awake;
        void Set(S s) { State = s; t = 0; Now?.Invoke(s); } public override void Put(Vector3 p, float face) { base.Put(p, face); heart = Full; State = S.Stand; t = 0; Charges = Missed = 0; awake = false; } public void Away() { State = S.Away; Show(false); }
        /// <summary>From where a bite comes: true in the side or the back, false against the horns and the shield.</summary>
        public bool Open(Vector3 from) => Vector3.Dot(Flat(from - At).normalized, Fwd) < .55f;
        public bool Bitten(Vector3 from) { if (Gone) return false; bool good = Open(from); awake = true; if (!good) return false; heart -= State == S.Rest ? 1 : .7f; Sfx.At("trike_voice", Head, 1, 700, .06f); if (heart <= .01f) { Sfx.At("titan_groan", Head, .9f, 700); Set(S.Leave); } else if (State is S.Rest or S.Stand or S.Warn) { Set(S.Warn); t = .4f; } return true; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Tyrant.I; if (dt <= 0 || !P || State == S.Away) return; t += dt; Vector3 you = P.Feet, d = Flat(you - At), dir = d.normalized, to = Fwd; float m = d.magnitude, want = 0, turn = 52, gain = 24; bool round = true; Vector3? look = At + Fwd * 40 + Vector3.up * 2;
            switch (State)
            {
                case S.Stand: { Vector3 g = Flat(places[spot] - At); if (g.magnitude > 9) { to = g; want = 7; } else if (t > 14) { t = 0; spot = (spot + 1) % places.Length; } if (m < 105) Set(S.Warn); break; }
                case S.Warn: to = dir; look = P.Eye; if (t > .1f && t - dt <= .1f) Sfx.At("trike_voice", Head, 1, 900, .05f); if (t > (awake ? 1.5f : 3.2f)) Set(awake || m < 84 ? S.Stamp : S.Stand); break;
                case S.Stamp: to = dir; turn = 70; look = At + Fwd * 30 - Vector3.up * 4; if ((dust -= dt) < 0) { dust = .4f; Sfx.At("giant_step", At + Fwd * 8, 1, 300, .12f); if (m < 110) P.Shake = .22f; } if (t > 1.6f) { struck = false; Charges++; awake = true; Set(S.Charge); Sfx.At("titan_charge", Head, 1, 700, .06f); } break;
                case S.Charge: { look = At + Fwd * 30 - Vector3.up * 3; to = Vector3.Dot(dir, Fwd) > .35f && m > 42 ? dir : Fwd; turn = 30; want = 50; gain = 42; round = false; Vector3 h = At + Fwd * 13; float c = Mathf.Min(Far(h, you), Far(h, P.Feet + P.Fwd * 10)); if (!struck && c < 8) { struck = true; Hit?.Invoke(); P.Push((Fwd * .8f + Vector3.Cross(Vector3.up, Fwd) * Mathf.Sign(Vector3.Dot(d, transform.right) + .01f)) * 60); } bool wall = !ValleyLand.I.Free(At + Fwd * 22, 5) || River.I.Depth(At + Fwd * 20) > 3; if (t > 3.1f || wall && t > .3f || Vector3.Dot(dir, Fwd) < -.1f && t > .6f && m > 22) { if (!struck) Missed++; breath = struck ? 1.6f : 3.6f; Set(S.Rest); } break; }
                case S.Rest: if (t > breath) Set(m > 240 ? S.Stand : S.Warn); break;
                case S.Leave: to = new Vector3(.25f, 0, 1); want = 22; turn = 60; if (t > 26 || t > 8 && m > 260) Away(); break;
            }
            if (State == S.Away) return; Move(to, want, turn, gain, dt, round, 34); body.lookAt = look; { Vector3 q = Flat(you - At); float mm = q.magnitude; if (mm < 11 && mm > .01f && State != S.Charge) P.Push(q / mm * (80 * dt)); }
        }
    }
}
