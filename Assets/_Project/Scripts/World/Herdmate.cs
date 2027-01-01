using UnityEngine;

namespace Prehistoric
{
    // One of your herd: it walks behind you, eats where the snow is cleared, and stands with the others round the calf when something comes.
    public class Herdmate : Heavy
    {
        public enum S { Follow, Graze, Ring, Lost, Go } public S State { get; protected set; } public int row; public float size = 1; protected Vector3 spot, look, from; protected float t, rest, voice, lift; protected Trunk trunk; public Vector3 Head => At + Fwd * (20 * size) + Vector3.up * (22 * size); public string low = "mammoth_low"; protected float eats; protected Vector3? grab;
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Matriarch.I; if (!Shown || !P) return; float m = (p - P.Feet).magnitude; if (m < 170) { Sfx.At("giant_step", p, loud * (sp > 25 ? 1 : .55f), 220, .12f); if (sp > 20 || Random.value < .3f) IceAir.I.Snow(p, size > .5f ? 4 : 2); } }; } protected virtual void Start() { trunk = new Trunk(body); voice = Random.Range(6f, 20); }
        protected void Set(S s) { State = s; t = 0; } public void Follow() => Set(S.Follow); /// <summary>To the grass at p, coming from the side d, so that nobody stands in front of you.</summary>
        public void GrazeAt(Vector3 p, Vector3 d) { spot = p; from = d.normalized; Set(S.Graze); } /// <summary>To a place, and look that way.</summary>
        public void StandAt(Vector3 p, Vector3 l) { spot = p; look = l; Set(S.Ring); } public void Lose(Vector3 p) { Put(p, Random.Range(0, 360)); spot = p; Set(S.Lost); } public void GoTo(Vector3 p) { spot = p; Set(S.Go); } public bool There => Far(At, spot) < 12; public override void Put(Vector3 p, float face) { base.Put(p, face); grab = null; eats = 0; }
        /// <summary>It answers you.</summary>
        public void Answer(float v = .8f) { lift = 1; Sfx.At("mammoth_trumpet", Head, v, 1400, .09f); }
        protected virtual void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Matriarch.I; if (dt <= 0 || !P || !ValleyLand.I) return; t += dt; Vector3 you = P.Feet, right = Vector3.Cross(Vector3.up, P.Fwd), to = Fwd; float want = 0, turn = 55; Vector3? see = null; grab = null; lift = Mathf.MoveTowards(lift, 0, dt * .6f);
            void Reach(Vector3 p, float v, float near) { Vector3 d = Flat(p - At); float m = d.magnitude; if (m > near) { to = d; want = Mathf.Min(v, m * .9f + 2); } }
            switch (State)
            {
                case S.Follow: { Vector3 p = you - P.Fwd * (34 + row / 2 * 32) + right * ((row % 2 == 0 ? 15 : -17) + (row > 1 ? 5 : 0)); float m = Far(At, p); rest -= dt; if (m < 16 && P.Speed < 4) rest = .6f; if (rest <= 0) Reach(p, m > 90 ? 40 : m > 34 ? 25 : Mathf.Max(P.Speed + 2, 9), 7); break; }
                case S.Graze: Reach(ValleyLand.I.Keep(spot + from * (12 + 24 * size), 8 * size), 15, 5); if (want <= 0) { to = Flat(spot - At); eats += dt; float w = Mathf.Repeat(eats, 4.2f); grab = w < 2.2f ? ValleyLand.On(At + Fwd * (27 * size)) + Vector3.up * .6f : Head - Vector3.up * (8 * size) + Fwd * (1.5f * size); if (w < 2.2f && w + dt >= 2.2f && Far(At, you) < 120) Sfx.At("trunk_grass", Head, .35f, 120, .1f); } break;
                case S.Ring: Reach(spot, 24, 5); if (want <= 0) { to = look; see = At + look * 80 + Vector3.up * 12; } break;
                case S.Lost: to = Quaternion.Euler(0, Mathf.Sin(t * .2f) * 90, 0) * Vector3.forward; turn = 12; see = P.Eye; break;
                case S.Go: Reach(spot, 15, 8); break;
            }
            Apart(you, dt); if ((voice -= dt) < 0) { voice = Random.Range(14f, 30); if (Far(At, you) < 160 && State != S.Lost) Sfx.At(low, Head, .35f, 220, .12f); }
            Move(to, want * P.slow, turn, 16, dt, true, 24); body.lift = sp > 25 ? .3f : .2f; body.lookAt = see;
        }
        /// <summary>They do not walk through each other, or through you.</summary>
        protected void Apart(Vector3 you, float dt) { void Off(Vector3 p, float r) { Vector3 q = Flat(At - p); float m = q.magnitude; if (m < r && m > .01f) transform.position += q / m * (Mathf.Min(r - m, 6) * dt * 2.4f); } Off(you, 12 + 9 * size); Off(you + Matriarch.I.Fwd * 14, 9 + 7 * size); { Vector3 q = Flat(At + Fwd * (22 * size) - you - Matriarch.I.Fwd * 24); float m = q.magnitude, r = 13 + 13 * size; if (size > .5f && m < r && m > .01f) transform.position += q / m * (Mathf.Min(r - m, 8) * dt * 2.4f); } /* heads and tusks */ foreach (var k in TuskRules.I.herd) if (k != this && k.isActiveAndEnabled) Off(k.At, 10 * (size + k.size)); }
        protected virtual void LateUpdate() { if (Shown && trunk != null && Time.deltaTime > 0) trunk.Pose(Time.deltaTime, lift + (sp > 25 ? -.3f : 0), grab, sp); }
    }
}
