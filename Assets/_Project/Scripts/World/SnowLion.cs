using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // A cave lion that wants the calf. It goes round the herd where nobody stands, growls, goes low, and only then it runs. Whoever stands in its way with tusks turns it back; after a few times it has had enough.
    public sealed class SnowLion : Heavy
    {
        public enum S { Away, Round, Crouch, Rush, Back, Gone } public S State { get; private set; } = S.Away; public float nerve = 3; public const float Full = 3; public Vector3 ring, gap; /* the calf in the middle, and the open side */ public float side0 = 1; public GameObject eyes; public System.Action<SnowLion> Bit, Turned, Low; public bool Left => State == S.Gone; public int Rushes, Bites; bool bitten; float t, wait, growl, low, angle, goal, hitT; public float patience = 4; public Vector3 Head => At + Fwd * 10 + Vector3.up * 9; public bool Hot => State is S.Crouch or S.Rush;
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Matriarch.I; if (Shown && P && (p - P.Feet).magnitude < 130) Sfx.At("snow_step", p, sp > 25 ? .9f : .5f, 130, .12f); if (sp > 30) IceAir.I.Snow(p, 3); }; }
        void Set(S s) { State = s; t = 0; } public void Away() { Set(S.Away); Show(false); if (eyes) eyes.SetActive(false); }
        public void Come(Vector3 mid, Vector3 open, float s, float first) { ring = mid; gap = open.normalized; side0 = s; nerve = Full; Rushes = Bites = 0; angle = goal = 50 * s; wait = first; Vector3 p = ValleyLand.I.Keep(mid + Quaternion.Euler(0, angle, 0) * gap * 150, 5); Put(p, 0); Set(S.Round); growl = 1 + Random.value * 2; }
        /// <summary>Pushed back: by your charge, by your tusks (then it hurts), or by a call.</summary>
        public void Turn(float much) { if (State is S.Away or S.Gone or S.Back || hitT > 0) return; hitT = .8f; nerve -= much; Sfx.At(much > 1 ? "lion_hurt" : "lion_growl", Head, 1, 400, .06f); if (nerve <= 0) Set(S.Gone); else Set(S.Back); Turned?.Invoke(this); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Matriarch.I; if (dt <= 0 || !P || !ValleyLand.I || State == S.Away) return; t += dt; growl -= dt; hitT -= dt; Vector3 me = At, d = Flat(ring - me), to = Fwd, you = Flat(P.Feet + P.Fwd * 14 - me); float m = d.magnitude, want = 0, turn = 200, stoop = .6f, gain = 60; Vector3 dir = d / Mathf.Max(m, .1f); float ahead = Vector3.Angle(P.Fwd, -you);
            switch (State)
            {
                case S.Round:
                    {
                        if (growl < 0) { growl = Random.Range(4f, 8); Sfx.At("lion_growl", Head, .8f, 320, .06f); } if (Mathf.Abs(Mathf.DeltaAngle(angle, goal)) < 6) goal = side0 * Random.Range(8f, 74); angle = Mathf.MoveTowards(angle, goal, dt * 13); Vector3 p = ring + Quaternion.Euler(0, angle, 0) * gap * 98; to = p - me; want = to.magnitude > 30 ? 26 : to.magnitude > 4 ? 12 : 0; if (want == 0) to = d;
                        if (you.magnitude < 34 && ahead < 60 && P.Speed > 24) { Turn(1); break; } if ((wait -= dt) < 0 && m < 125) { Set(S.Crouch); Sfx.At("lion_growl", Head, 1, 420, .04f); Low?.Invoke(this); } break;
                    }
                case S.Crouch: to = d; stoop = 1; if (you.magnitude < 34 && ahead < 60 && P.Speed > 24) { Turn(1); break; } if (t > 1.9f) { Rushes++; Set(S.Rush); Sfx.At("lion_roar", Head, 1, 600); } break;
                case S.Rush:
                    stoop = 0; to = d; want = 47; gain = 110; if (you.magnitude < 29 && P.Swinging) { Turn(1.6f); break; } if (you.magnitude < 22 && ahead < 75) { Turn(1); break; } if (m < 11) { Bites++; bitten = true; Bit?.Invoke(this); Set(S.Back); } if (t > 6) Set(S.Back); break;
                case S.Back: stoop = 0; to = -dir; want = 44; gain = 90; if (m > 110 || t > 4) { wait = patience * Random.Range(.8f, 1.4f) + (bitten ? 6 : 0); bitten = false; angle = Vector3.SignedAngle(gap, -dir, Vector3.up); goal = side0 * Random.Range(8f, 74); Set(S.Round); } break;
                case S.Gone: stoop = 0; to = -dir; want = 40; if (m > 260 || t > 9) Show(false); break;
            }
            low = Mathf.MoveTowards(low, stoop, dt * 3); Move(to, want, turn, gain, dt, true, 60); body.strideLength = sp > 28 ? 30 : 15; body.lift = sp > 28 ? .4f : .25f; body.crouch = low * 1.7f; body.lookAt = State is S.Back or S.Gone ? (Vector3?)null : ring + Vector3.up * 7; body.jawOpen = Mathf.MoveTowards(body.jawOpen, State == S.Rush ? 1 : State == S.Crouch ? .6f : 0, dt * 4);
            if (eyes) { bool on = Shown && Daylight.I.Night && State is not (S.Back or S.Gone) && Vector3.Dot(Fwd, P.Eye - me) > -6; eyes.SetActive(on); var h = body.Bone("head"); if (h) eyes.transform.position = h.position + (P.Eye - h.position).normalized * 2.5f; eyes.transform.rotation = P.cam.transform.rotation; }
        }
    }
}
