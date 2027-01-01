using UnityEngine;

namespace Prehistoric
{
    // A Pareiasaurus at the last water. Bone lies in its skin, and it is not afraid of you. While it drinks it takes no notice; when it lifts its head, be still or be gone.
    public sealed class Shield : Heavy
    {
        public enum S { Drink, Lift, Watch, Lower, Charge, Rest } public S State { get; private set; } public Vector3 place, look; public float Anger { get; private set; } /// <summary>Somebody who drinks or walks about near it.</summary>
        public bool busy; public Vector3 Head => At + Fwd * 12 + Vector3.up * 8; public bool Sees => State is S.Watch or S.Lift && t > .7f; public System.Action Hit; public System.Action<S> Now; public int Charges, Looks; float t, span, up; Vector3 way; bool struck;
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Prowler.I; if (!Shown || !P) return; float m = (p - P.Feet).magnitude; if (m < 200) Sfx.At("giant_step", p, sp > 15 ? .9f : .35f, 220, .12f); if (m < 80) P.Shake = (sp > 15 ? .22f : .05f) * (1 - m / 80); if (GorgonAir.I && sp > 15) GorgonAir.I.Dust(p, 5); }; }
        void Set(S s, float n = 0) { State = s; t = 0; span = n; Now?.Invoke(s); } public void Begin() { Put(place, Quaternion.LookRotation(look).eulerAngles.y); Anger = 0; Charges = Looks = 0; up = 0; Set(S.Drink, 5); }
        /// <summary>Teeth do not go through its skin.</summary>
        public void Bitten() { Anger = 1; if (State is S.Drink or S.Lower) Set(S.Lift); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Prowler.I; if (dt <= 0 || !P || !Shown) return; t += dt; Vector3 d = Flat(P.At - At), home = Flat(place - At), to = look; float m = d.magnitude, want = 0, turn = 45, gain = 22; if (home.magnitude > 8 && State is S.Drink or S.Rest && t > 1.5f) { to = home; want = 8; } Vector3? eye = null;
            switch (State)
            {
                case S.Drink: up = Mathf.MoveTowards(up, 0, dt * 1.5f); Anger = Mathf.MoveTowards(Anger, 0, dt * .15f); if (t > span && home.magnitude < 14) Set(S.Lift); break;
                case S.Lift: up = Mathf.MoveTowards(up, 1, dt * 1.1f); if (t < dt * 1.5f) Sfx.At("pareia_snort", Head, .9f, 300, .08f); if (t > 1.2f) { Looks++; Set(S.Watch, Random.Range(2.2f, 3.6f)); } break;
                case S.Watch: up = 1; eye = P.Eye; to = m < 130 ? Vector3.Slerp(look, d.normalized, .6f) : look; Anger = Mathf.Clamp01(Anger + dt * (m > 140 ? -.3f : busy ? .62f : P.low > .6f && P.Speed < 2 ? -.35f : m < 45 ? .22f : .02f)); if (Anger >= 1) { way = d.normalized; struck = false; Charges++; Sfx.At("pareia_bellow", Head, 1, 500, .05f); Set(S.Charge); } else if (t > span && Anger < .6f) Set(S.Lower); break;
                case S.Lower: up = Mathf.MoveTowards(up, 0, dt * 1.2f); if (t > .8f) Set(S.Drink, Random.Range(3.6f, 5.8f)); break;
                case S.Charge: up = .6f; to = t < .7f || m > 40 && Vector3.Dot(d.normalized, Fwd) > .5f ? d : Fwd; turn = t < .7f ? 120 : 34; want = t < .7f ? 0 : 37; gain = 60; if (!struck && Far(At + Fwd * 13, P.At) < 11 && t > .7f) { struck = true; Hit?.Invoke(); P.Push((Fwd + Vector3.Cross(Vector3.up, Fwd) * Mathf.Sign(Vector3.Dot(d, transform.right) + .01f)) * 46); } if (t > 3.1f || struck && t > 1.2f || t > 1.2f && Vector3.Dot(d, Fwd) < 0) { Anger = .2f; Set(S.Rest, 2.6f); } break;
                case S.Rest: up = .5f; if (t > span && home.magnitude < 16) Set(S.Drink, 4); break;
            }
            Move(to, want, turn, gain, dt, State != S.Charge, 40); body.lookAt = eye ?? Vector3.Lerp(At + Fwd * 20 - Vector3.up * 5, At + Fwd * 50 + Vector3.up * 9, up); body.jawOpen = State == S.Charge ? .6f : State == S.Drink ? .1f + .1f * Mathf.Sin(Time.time * 5) : 0; { Vector3 q = Flat(P.At - At); float k = q.magnitude; if (k < 14 && k > .01f) P.Push(q / k * (90 * dt)); }
        }
    }
}
