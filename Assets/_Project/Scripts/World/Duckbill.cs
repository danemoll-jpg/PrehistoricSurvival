using UnityEngine;

namespace Prehistoric
{
    // One Edmontosaurus: as long as you, quicker over a distance, with nothing to fight with but its tail.
    public sealed class Duckbill : Heavy
    {
        public Duckbills herd; public bool weak; public int life = 3; public bool Dead { get; private set; } public int Bites { get; private set; } public Vector3 goal; public float want; public float Up { get; private set; } /// <summary>0..1: it lifts the tail and is about to strike.</summary>
        public float Tail { get; private set; } = -1; float look, reel; public Vector3 Eye => At + Fwd * 15 + Vector3.up * Mathf.Lerp(5, 14, Up); public Vector3 Middle => At + Vector3.up * 7; public Vector3 Rump => At - Fwd * 9;
        public override void Put(Vector3 p, float face) { base.Put(p, face); goal = p; want = 0; Dead = false; Bites = 0; life = weak ? 2 : 3; Tail = -1; reel = 0; } public void Go(Vector3 to, float v) { goal = to; want = v; }
        /// <summary>For a later part of the story: it already lies there.</summary>
        public void Lie(Vector3 p, float face) { Put(p, face); Dead = true; Tumble(5, 4.2f); }
        public void Bitten() { if (Dead) return; life--; Bites++; reel = 1.1f; Sfx.At("edmonto_voice", Eye, 1, 700, .08f); if (life <= 0) { Dead = true; Tail = -1; side = Vector3.Dot(Tyrant.I.Feet - At, transform.right) > 0 ? 1 : -1; Sfx.At("titan_groan", Eye, .9f, 500); } else Tail = 0; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .06f); if (dt <= 0 || !ValleyLand.I || !Tyrant.I) return; if (Dead) { Tumble(dt, 4.2f); return; }
            Vector3 d = Flat(goal - At); bool go = want > 0 && d.magnitude > 7; if (!go) want = 0; reel -= dt; float v = go ? want * (1 - .17f * Bites) * (reel > 0 ? .45f : 1) : 0; Vector3 to = go ? d : Fwd; if (go) foreach (var o in herd.all) if (o != this && !o.Dead) { Vector3 q = Flat(At - o.At); float m = q.magnitude; if (m < 26) to = to.normalized + q / Mathf.Max(m, .1f) * ((26 - m) / 16); }
            Move(to, v, want > 25 ? 110 : 55, 26, dt); var T = Tyrant.I; { Vector3 q = Flat(T.Feet - At); float m = q.magnitude; if (m < 11) T.Push(q / Mathf.Max(m, .1f) * (70 * dt)); }
            if (Tail >= 0) { Tail += dt / .95f; if (Tail >= 1) { Tail = -1; Vector3 q = Flat(T.Feet + T.Fwd * 10 - Rump); if (q.magnitude < 19 && Vector3.Dot(q.normalized, -Fwd) > .1f) herd.Swiped?.Invoke(this); Sfx.At("grass_rush", Rump, .9f, 260); } }
            body.turn += Tail >= 0 ? Mathf.Sin(Tail * 6.28f) * -.45f : 0; look -= dt; if (look < -Random.Range(5f, 12)) look = Random.Range(1.6f, 3.4f); Up = Mathf.MoveTowards(Up, sp > 13 || herd.Fear > .3f || look > 0 || Bites > 0 ? 1 : 0, dt * 1.6f); body.lookAt = Vector3.Lerp(At + Fwd * 26 + Vector3.up * 2, herd.Fear > .3f && herd.From.HasValue ? herd.From.Value : At + Fwd * 60 + Vector3.up * 13, Up);
        }
    }
}
