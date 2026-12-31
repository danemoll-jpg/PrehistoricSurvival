using UnityEngine;

namespace Prehistoric
{
    // Your young one, half grown: lighter and quicker than you. It follows you; when you call it goes round behind the herd in a wide bow and drives them to you.
    public sealed class Youngster : Heavy
    {
        public enum S { Follow, Round, Drive, Come, Eat, Stay, Fight, Drink } public S State { get; private set; } public Vector3 Head => At + Fwd * 9 + Vector3.up * 8; public Rival foe; public System.Action Behind, Snapped; Duckbills herd; Vector3 spot, look; float t, turnSide = 1, snap, voice;
        void Set(S s) { State = s; t = 0; } public void Follow() => Set(S.Follow); public void EatAt(Vector3 p) { spot = p; Set(S.Eat); } public void DrinkAt(Vector3 p, Vector3 l) { spot = p; look = l; Set(S.Drink); } public void Stay(Vector3 p) { spot = p; Set(S.Stay); } public void Fight() => Set(S.Fight); public bool There => Far(At, spot) < 9; public bool Busy => State is S.Round or S.Drive;
        public void Drive(Duckbills h) { herd = h; Vector3 c = h.Centre, y = Flat(Tyrant.I.Feet - c), m = Flat(At - c); turnSide = Vector3.SignedAngle(m, -y, Vector3.up) >= 0 ? 1 : -1; Set(S.Round); Sfx.At("rex_voice", Head, .5f, 400, .02f); }
        public void Voice(float v = .7f) { if (voice > 0) return; voice = 1.5f; Sfx.At("stalker_growl", Head, v, 420, .06f); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Tyrant.I; if (dt <= 0 || !P || !ValleyLand.I) return; t += dt; voice -= dt; snap -= dt; Vector3 you = P.Feet, right = Vector3.Cross(Vector3.up, P.Fwd), to = Fwd; float want = 0, turn = 120, jaw = 0, bend = 0; Vector3? see = null;
            void Reach(Vector3 p, float v, float near = 5) { Vector3 d = Flat(p - At); float m = d.magnitude; if (m > near) { to = d; want = Mathf.Min(v, m * 1.1f + 3); } }
            switch (State)
            {
                case S.Follow: { Vector3 a = you - P.Fwd * 20 + right * 19, b = you - P.Fwd * 20 - right * 19; Vector3 p = Far(At, a) < Far(At, b) ? a : b; float m = Far(At, p); Reach(p, m > 60 ? 40 : m > 20 ? Mathf.Max(20, P.Speed + 5) : P.Speed + 3, m < 14 && P.Speed < 3 ? 14 : 5); see = P.Speed < 3 ? P.Eye : (Vector3?)null; break; }
                case S.Round:
                    {   // on a circle round the herd until it is opposite you
                        Vector3 c = herd.Centre, y = Flat(you - c).normalized, m = Flat(At - c); float r = m.magnitude, a = Vector3.SignedAngle(m, -y, Vector3.up); if (Mathf.Abs(a) < 20 && r < 150 || t > 26 || herd.State == Duckbills.S.Bolt && t > 3) { Set(S.Drive); Behind?.Invoke(); Sfx.At("rex_voice", Head, .8f, 700, .02f); break; } Vector3 g = Quaternion.Euler(0, turnSide * 34, 0) * m.normalized * 128; if (Mathf.Abs(a) < 30) g = -y * 122; to = c + g - At; want = 42; break;
                    }
                case S.Drive: { herd.driven = Time.time + 12; var h = herd.Nearest(At); if (!h || t > 11) { Set(S.Come); break; } to = Flat(h.At - At); want = Far(h.At, At) > 26 ? 41 : 30; jaw = .5f + .5f * Mathf.Sin(t * 7); if (herd.State != Duckbills.S.Bolt && Far(At, herd.Centre) < 105 || t is > .8f and < 1 && herd.State != Duckbills.S.Bolt) herd.Scare(At); break; }
                case S.Come: Reach(you - P.Fwd * 14, 40, 26); if (Far(At, you) < 40 || t > 20) Set(S.Follow); break;
                case S.Eat: Reach(spot, 24, 7); if (want <= 0) { bend = 1; jaw = .35f + .35f * Mathf.Sin(t * 5); if (snap < 0) { snap = Random.Range(1.4f, 2.6f); Sfx.At("crunch", Head, .4f, 140, .12f); } } break;
                case S.Drink: Reach(spot, 18, 4); if (want <= 0) { to = look; bend = 1; } break;
                case S.Stay: Reach(spot, 24, 8); see = P.Eye; break;
                case S.Fight:
                    {
                        if (!foe || foe.Done) { Set(S.Follow); break; } bool open = foe.State == Rival.S.Reel && snap < 0; Vector3 b = foe.At - foe.Fwd * (open ? 12 : 34) + Vector3.Cross(Vector3.up, foe.Fwd) * 6; Reach(b, 38, 5); see = foe.At + Vector3.up * 9; jaw = .4f; if (open && Far(At, foe.At - foe.Fwd * 10) < 15) { snap = 7; jaw = 1; Sfx.At("raptor_snap", Head, .9f, 260); Snapped?.Invoke(); } break;
                    }
            }
            { Vector3 q = Flat(At - you); float m = q.magnitude; if (m < 12 && m > .01f) transform.position += q / m * ((12 - m) * dt * 3); }
            Move(to, want, turn, 34, dt); body.jawOpen = Mathf.MoveTowards(body.jawOpen, jaw, dt * 5); body.lookAt = bend > 0 ? At + Fwd * 15 - Vector3.up * 3 : see; body.lunge = Mathf.MoveTowards(body.lunge, bend * .42f, dt * .8f);
        }
    }
}
