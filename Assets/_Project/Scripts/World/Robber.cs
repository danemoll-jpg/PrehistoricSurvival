using UnityEngine;

namespace Prehistoric
{
    // A Moschorhinus that wants your kill. Alone it would not dare; it waits until you eat or look the other way, darts in, and tears at the meat. It fears your teeth, and your eyes.
    public sealed class Robber : Heavy
    {
        public enum S { Away, Wait, Dash, Tear, Nip, Yelp, Leave } public S State { get; private set; } = S.Away; public int nerve = 2, brave = 2; public int slot; public Vector3 meat; public float t; public bool Here => State is not (S.Away or S.Leave); public bool Near => State is S.Dash or S.Tear or S.Nip; public Vector3 Head => At + Fwd * 7 + Vector3.up * 7; public System.Action Hit, Gone; float cool, ang, dir = 1; Vector3 flee; bool struck;
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Prowler.I; if (Shown && P && (p - P.Feet).magnitude < 90) Sfx.At("grass_step", p, sp > 20 ? .6f : .2f, 100, .15f); if (Shown && sp > 20 && GorgonAir.I) GorgonAir.I.Dust(p, 2); }; }
        void Set(S s) { State = s; t = 0; } public void Away() { Set(S.Away); Show(false); } public void Come(Vector3 p, Vector3 m, int n) { meat = m; nerve = brave = n; Put(p, Quaternion.LookRotation(Flat(m - p)).eulerAngles.y); cool = 3 + slot * 2.5f; ang = slot * 120; dir = slot % 2 == 0 ? 1 : -1; Set(S.Wait); }
        /// <summary>Your teeth, or your shoulder.</summary>
        public void Bitten() { if (!Here) return; nerve--; flee = Flat(At - Prowler.I.At).normalized; Sfx.At("moscho_yelp", Head, 1, 400, .08f); if (nerve <= 0) { Set(S.Leave); Gone?.Invoke(); } else { Set(S.Yelp); cool = Random.Range(4f, 7); } }
        /// <summary>Your voice: it lets go and jumps back, and comes again.</summary>
        public void Roared() { if (!Near) { cool = Mathf.Max(cool, 2.5f); return; } flee = Flat(At - Prowler.I.At).normalized; Set(S.Yelp); cool = Random.Range(3f, 5); }
        public void Turn(bool eating, bool free)
        {   // may it start now?
            if (State != S.Wait || !free || cool > 0) return; var P = Prowler.I; Vector3 d = Flat(At - P.At); if (!eating && Vector3.Angle(P.Fwd, d) < 50) return; Set(eating && Random.value < .3f ? S.Nip : S.Dash); struck = false; Sfx.At("moscho_snarl", Head, .9f, 260, .08f);
        }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Prowler.I; if (dt <= 0 || !P || State == S.Away) return; t += dt; cool -= dt; Vector3 you = P.At, d = Flat(you - At), to = Fwd; float m = d.magnitude, want = 0, turn = 170, jaw = 0; Vector3? look = P.Eye;
            switch (State)
            {
                case S.Wait: { ang += dir * dt * 7; Vector3 away = Flat(meat - you); if (away.sqrMagnitude < 1) away = P.Fwd; Vector3 g = meat + Quaternion.Euler(0, (slot - 1) * 62 + 24 * Mathf.Sin(ang * .05f + slot), 0) * away.normalized * 62; to = Flat(g - At); want = to.magnitude > 30 ? 26 : to.magnitude > 7 ? 11 : 0; if (want == 0) to = Flat(meat - At); if (m < 34) { to = -d; want = 32; } break; }
                case S.Dash: to = Flat(meat - At); want = 40; jaw = .4f; if (to.magnitude < 12) Set(S.Tear); else if (t > 4) Set(S.Wait); else if (t > .25f && m < 42 && !P.Holding && Vector3.Angle(P.Fwd, -d) < 26 && P.Speed > 8) { flee = -d.normalized; Set(S.Yelp); cool = 2; } break;
                case S.Tear: to = Flat(meat - At); turn = 120; jaw = .35f + .35f * Mathf.Sin(t * 11); look = meat; if (t > 9) { flee = -d.normalized; Set(S.Yelp); cool = 4; } break;
                case S.Nip: to = Flat(you - P.Fwd * 9 - At); want = 38; jaw = .8f; if (!struck && Far(At + Fwd * 8, you - P.Fwd * 5) < 9) { struck = true; Hit?.Invoke(); } if (struck || t > 4) { flee = -d.normalized; Set(S.Yelp); cool = 5; } break;
                case S.Yelp: to = flee; want = 44; if (t > 1.5f) Set(S.Wait); break;
                case S.Leave: to = flee; want = 46; look = null; if (t > 9 || t > 4 && m > 260) { Away(); return; } break;
            }
            Move(to, want, turn, 120, dt, true, 110); body.strideLength = Mathf.Lerp(stepWalk, stepRun, Mathf.InverseLerp(14, 30, sp)); body.lookAt = look; body.jawOpen = Mathf.MoveTowards(body.jawOpen, jaw, dt * 7); body.lunge = Mathf.MoveTowards(body.lunge, State == S.Tear ? .35f + .12f * Mathf.Sin(t * 8) : 0, dt * 2.5f); { Vector3 q = Flat(At - meat); float k = q.magnitude; if (k < 10.5f && k > .01f) transform.position += q / k * (10.5f - k); }
        }
    }
}
