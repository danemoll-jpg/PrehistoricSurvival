using UnityEngine;

namespace Prehistoric
{
    // Another T. rex that wants your kill. It walks round you, opens its jaws for a warning, lunges, and is open to a bite until it has its balance back. It wants a meal, not to die: when its nerve is gone, it goes.
    public sealed class Rival : Heavy
    {
        public enum S { Away, Come, Circle, Warn, Lunge, Reel, Flee } public S State { get; private set; } public float nerve = 5; public const float Full = 5; public Vector3 Head => At + Fwd * 17 + Vector3.up * 14; public bool Done => State is S.Away or S.Flee; public System.Action<S> Now; public System.Action Hit; public int Lunges, Missed; public Vector3 prize; Vector3 way, from; float t, wait, turnSide = 1, jaw; bool struck;
        void Set(S s) { State = s; t = 0; Now?.Invoke(s); } public void Away() { State = S.Away; Show(false); } public void Come(Vector3 p, Vector3 to) { from = p; prize = to; nerve = Full; Lunges = Missed = 0; Put(p, Quaternion.LookRotation(Flat(to - p)).eulerAngles.y); Set(S.Come); Sfx.At("rex_voice", Head, 1, 1400, .03f); }
        /// <summary>A bite: it counts fully while it is off its balance; at any other moment it turns the skull and snaps back (false).</summary>
        public bool Bitten(float k = 1) { bool good = State == S.Reel; if (Done) return false; nerve -= good ? k : .3f * k; Sfx.At("titan_hurt", Head, 1, 600, .06f); if (nerve <= .01f) { Set(S.Flee); Sfx.At("titan_groan", Head, 1, 900); return true; } if (good && k >= 1) { Set(S.Circle); wait = Random.Range(1.6f, 2.4f); turnSide = -turnSide; } return good; }
        /// <summary>Your roar makes it think again.</summary>
        public void Roared() { if (State is S.Circle or S.Come) { nerve = Mathf.Max(.6f, nerve - .35f); wait += 1; } }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Tyrant.I; if (dt <= 0 || !P || State == S.Away) return; t += dt; Vector3 you = P.Feet, d = Flat(you - At), dir = d.normalized, to = dir; float m = d.magnitude, want = 0, turn = 95, open = 0, gain = 30; bool round = true;
            switch (State)
            {
                case S.Come: to = Flat(prize - At); want = 17; if (m < 88 || to.magnitude < 40) { wait = 2; Set(S.Circle); Sfx.At("rex_voice", Head, 1, 1000, .03f); } break;
                case S.Circle: { Vector3 r = -dir, g = Quaternion.Euler(0, turnSide * 24, 0) * r * 46; to = Flat(you + g - At); if (!ValleyLand.I.Free(At + to.normalized * 16, 6)) turnSide = -turnSide; want = m > 70 ? 26 : 13; wait -= dt; if (t > 1) to = Vector3.Slerp(to.normalized, dir, m > 60 ? .2f : .35f); if (wait < 0) { to = dir; want = m > 50 ? 13 : 5; } if (wait < 0 && m < 74 && Vector3.Angle(Fwd, dir) < 70) Set(S.Warn); break; }
                case S.Warn: open = 1; turn = 130; if (t < .05f + dt && t >= dt) { } if (t - dt <= 0) Sfx.At("titan_charge", Head, 1, 600, .05f); if (t > Mathf.Lerp(.85f, 1.15f, nerve / Full)) { way = Flat(you + Flat(P.Vel) * .25f - At).normalized; struck = false; Lunges++; Set(S.Lunge); } break;
                case S.Lunge: open = t < .75f ? 1 : 0; to = way; want = 62; gain = 170; turn = 40; round = false; { Vector3 s = At + Fwd * 19, b = you + P.Fwd * 5; float c = Mathf.Min(Far(s, you), Far(s, b)); if (!struck && c < 8.5f) { struck = true; Hit?.Invoke(); P.Push(way * 46); } } if (t > .95f || struck && t > .3f) { if (!struck) Missed++; Sfx.At("raptor_snap", Head, 1, 400, .05f); Set(S.Reel); } break;
                case S.Reel: want = 0; to = Fwd; if (t > (struck ? .9f : 2.3f)) { wait = Random.Range(1.5f, 3.1f) * Mathf.Lerp(.8f, 1.1f, nerve / Full); turnSide = Random.value < .5f ? 1 : -1; Set(S.Circle); } break;
                case S.Flee: to = Flat(from - At); want = 36; turn = 140; if (t > 14 || t > 5 && to.magnitude < 40) Away(); break;
            }
            if (State == S.Away) return; Move(to, want, turn, gain, dt, round, State == S.Reel ? 110 : 40); { Vector3 q = Flat(At - you); float mm = q.magnitude; if (mm < 14 && mm > .01f && State != S.Lunge) transform.position += q / mm * ((14 - mm) * dt * 3); } jaw = Mathf.MoveTowards(jaw, open, dt * (open > jaw ? 5 : 9)); body.jawOpen = jaw; body.lookAt = State is S.Flee ? null : State == S.Reel ? At + Fwd * 40 - Vector3.up * 6 : P.Eye; body.lunge = Mathf.MoveTowards(body.lunge, State == S.Warn ? .18f : State == S.Lunge ? .3f : State == S.Reel && !struck ? .38f : 0, dt * 1.6f); body.crouch = State == S.Warn ? 1 : 0;
        }
    }
}
