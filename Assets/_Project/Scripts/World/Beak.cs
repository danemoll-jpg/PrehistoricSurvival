using UnityEngine;

namespace Prehistoric
{
    // One Daptocephalus: a heavy plant eater with a beak and two tusks. Whoever bites it has to get out of the way at once, for it turns round. Then it runs, and it bleeds.
    public sealed class Beak : Heavy
    {
        public Beaks herd; public bool Dead { get; private set; } public int Bites { get; private set; } /// <summary>0..1: how much blood it has lost; at 1 it lies down.</summary>
        public float Blood { get; private set; } public float Up { get; private set; } public Vector3 Eye => At + Fwd * 9 + Vector3.up * Mathf.Lerp(3, 8, Up); public bool Idle => want <= 0 && turnT < 0; /// <summary>It faces you with its tusks: 0..1 until it strikes.</summary>
        public float Angry => turnT >= 0 && turnT < Strike ? turnT / Strike : 0; public System.Action Hit; public System.Action<Vector3> Drip; const float Strike = 1.05f; Vector3 goal; float want, turnT = -1, run, look, drip, rest; bool struck;
        protected override void Awake() { base.Awake(); body.FootDown = p => { var P = Prowler.I; if (!Shown || !P) return; float m = (p - P.Feet).magnitude; if (m < 120) Sfx.At("horse_step", p, (sp > 20 ? .8f : .25f), 130, .15f); if (sp > 18 && GorgonAir.I) GorgonAir.I.Dust(p, 3); }; }
        public override void Put(Vector3 p, float face) { base.Put(p, face); goal = p; want = 0; Dead = false; Bites = 0; Blood = 0; turnT = -1; run = rest = 0; } public void Go(Vector3 to, float v) { goal = to; want = v; } public void Lie(Vector3 p, float face) { Put(p, face); Dead = true; side = 1; Tumble(5, 3.2f); }
        /// <summary>A slash with the long teeth, from beside or behind. False: it met you with its tusks.</summary>
        public bool Bitten() { if (Dead) return false; if (Vector3.Dot(Flat(Prowler.I.At - At).normalized, Fwd) > .72f && turnT >= 0) { turnT = Strike; return false; } Bites++; Blood = Mathf.Min(1, Blood + .16f); Sfx.At("dapto_hurt", Eye, 1, 500, .08f); if (Bites >= 3) Blood = 1; if (Blood >= 1) Die(); else { turnT = 0; struck = false; want = 0; } return true; }
        void Die() { Dead = true; turnT = -1; side = Vector3.Dot(Prowler.I.At - At, transform.right) > 0 ? 1 : -1; Sfx.At("dapto_hurt", Eye, .8f, 400, .2f); }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); var P = Prowler.I; if (dt <= 0 || !P || !Shown) return; if (Dead) { if (fall < 1) Tumble(dt, 3.2f); return; } Vector3 d = Flat(P.At - At), to = Flat(goal - At); float m = d.magnitude, v = 0, turn = 90;
            if (Bites > 0)
            {   // wounded: turns on you, runs a little, stands and gets its breath, and grows weaker all the time
                Blood += dt * (Bites == 1 ? .030f : .058f); if ((drip -= dt) < 0) { drip = Mathf.Lerp(.7f, .28f, sp / 25); Drip?.Invoke(At - Fwd * 2 + transform.right * Random.Range(-1.5f, 1.5f)); } if (Blood >= 1) { Die(); return; }
                if (turnT >= 0) { turnT += dt; to = d; turn = turnT < Strike ? 210 : 40; if (!struck && turnT >= Strike) { struck = true; Sfx.At("dapto_voice", Eye, 1, 300, .1f); Vector3 h = At + Fwd * 12; if (Far(h, P.At + P.Fwd * 4) < 13.5f && Vector3.Dot(d.normalized, Fwd) > .3f) { Hit?.Invoke(); P.Push(d.normalized * 42); } } if (turnT > Strike + .4f) { turnT = -1; run = Mathf.Lerp(6, 3, Blood); rest = 0; } }
                else if (run > 0) { run -= dt; Vector3 w = -d.normalized; for (int i = 1; i < 7 && !(ValleyLand.I.Free(At + w * 34, 5) && River.I.Depth(At + w * 18) < .5f && River.I.Depth(At + w * 36) < .5f); i++) w = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * i * 32, 0) * w; to = w; v = Mathf.Lerp(33, 15, Blood); turn = 130; if (run <= 0) rest = Random.Range(2.5f, 4.5f); }
                else { rest -= dt; to = d; turn = 70; if (m < 24) { turnT = 0; struck = false; } else if (rest < 0 && m < 80) run = 2.5f; else if (rest < 0) { to = -d; v = 6; } }
            }
            else { bool go = want > 0 && to.magnitude > 5; if (!go) want = 0; v = go ? want : 0; if (!go) to = Fwd; else foreach (var o in herd.all) if (o != this && !o.Dead) { Vector3 q = Flat(At - o.At); float k = q.magnitude; if (k < 17) to = to.normalized + q / Mathf.Max(k, .1f) * ((17 - k) / 11); } turn = want > 20 ? 150 : 60; }
            Move(to, v, turn, 34, dt, true, 60); { Vector3 q = Flat(P.At - At); float k = q.magnitude; if (k < 9 && k > .01f && !P.Leaping) P.Push(q / k * (70 * dt)); }
            if ((look -= dt) < -Random.Range(4f, 9)) look = Random.Range(1.3f, 2.8f); Up = Mathf.MoveTowards(Up, sp > 9 || herd.Fear > .3f || look > 0 || Bites > 0 ? 1 : 0, dt * 2); body.lookAt = Bites > 0 && turnT >= 0 ? P.Eye - Vector3.up * 3 : Vector3.Lerp(At + Fwd * 15 - Vector3.up * 2, herd.Fear > .3f && herd.From.HasValue ? herd.From.Value : At + Fwd * 40 + Vector3.up * 8, Up); body.lunge = Mathf.MoveTowards(body.lunge, turnT > Strike - .15f && turnT < Strike + .2f ? .45f : 0, dt * 5); body.jawOpen = turnT >= 0 ? .5f : Up < .3f ? .12f + .12f * Mathf.Sin(Time.time * 6) : 0;
        }
    }
}
