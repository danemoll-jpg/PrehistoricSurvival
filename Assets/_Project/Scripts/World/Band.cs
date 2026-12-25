using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>A group that comes to one drinking place after another, looks round, drinks and goes; fright drives it off.</summary>
    public sealed class Band : MonoBehaviour
    {
        public enum S { Away, Come, Look, Drink, Leave, Bolt } public Quarry[] all; public int kind; public float from, to; public S State { get; private set; } public float Fear { get; private set; } public int Spot { get; private set; } = -1; public float wait = 5; float t, stay; public int Visits, Scares; public bool Calm => State is S.Look or S.Drink or S.Come; public float stayMin = 24;
        public Vector3 Centre { get { Vector3 c = Vector3.zero; int n = 0; foreach (var q in all) if (!q.Taken) { c += q.transform.position; n++; } return n > 0 ? c / n : all[0].transform.position; } } public bool Time_ { get { float h = Daylight.I.hour; return from < to ? h >= from && h <= to : h >= from || h <= to; } }
        void Go(S s) { if (Pad.Scripted && EstuaryCheck.Talk) Debug.Log($"[Band] {name} {State} -> {s} at place {Spot}, fear {Fear:0.00}"); State = s; t = 0; }
        void Start() { foreach (var q in all) { q.herd = this; q.Show(false); q.transform.position = new Vector3(0, -500, 0); } }
        static Vector3 Side(MouthLand.Drink d) => Vector3.Cross(Vector3.up, d.inland); Vector3 At(int i, float inl) { var d = MouthLand.I.drinks[Spot]; Vector3 p = d.at + d.inland * (inl + (i % 2) * 1.8f) + Side(d) * ((i - (all.Length - 1) * .5f) * 6.2f); p.y = River.I.Bed(p.x, p.z); return p; }
        /// <summary>Where this one stands to drink: the very edge of the water, wherever that is just there.</summary>
        Vector3 Edge(int i) { var d = MouthLand.I.drinks[Spot]; Vector3 p = At(i, 0); for (float a = -9; a < 12; a += .5f) { Vector3 q = p + d.inland * a; if (River.I.Bed(q.x, q.z) > River.I.level + .1f) { q.y = River.I.Bed(q.x, q.z); return q; } } return p; }
        public void Come(int spot, float near = 88) { Spot = spot; Fear = 0; Visits++; var d = MouthLand.I.drinks[spot]; for (int i = 0; i < all.Length; i++) { if (all[i].Taken) continue; all[i].Put(At(i, near + i * 3), -d.inland); all[i].Show(true); all[i].Go(At(i, 17), 8.5f); } Go(S.Come); }
        public void Leave() { if (State is S.Away or S.Bolt or S.Leave) return; for (int i = 0; i < all.Length; i++) if (!all[i].Taken) all[i].Go(At(i, 100), 8); Go(S.Leave); }
        public void Scare(Vector3 from, bool quick = false) { if (State is S.Away or S.Bolt) return; Scares++; Fear = 1; var d = MouthLand.I.drinks[Spot]; for (int i = 0; i < all.Length; i++) if (!all[i].Taken) { Vector3 g = At(i, 104) + Side(d) * ((i - 1.5f) * 7); all[i].Bolt(g, quick ? .05f : (all[i].Up ? .16f : .46f) + i * .05f); } if ((Centre - Lurker.I.Eye).magnitude < 130) Sfx.At(kind == 0 ? "indo_call" : kind == 1 ? "horse_snort" : "stalker_hiss", Centre, .9f, 150); Drinkers.I.Spoil(Spot, 45); Go(S.Bolt); }
        public void Send(float s) { foreach (var q in all) if (!q.Taken) { q.Show(false); q.transform.position = new Vector3(0, -500, 0); } wait = s; Spot = -1; Fear = 0; Go(S.Away); }
        public bool Whole => all.All(q => !q.Taken);
        void Update()
        {
            var L = Lurker.I; var Q = EstuaryRules.I; float dt = Mathf.Min(Time.deltaTime, .1f); if (!L || !Q || dt <= 0) return; t += dt; if (State == S.Away) { wait -= dt; foreach (var q in all) if (q.Free) { q.Free = q.Taken = q.Dead = false; q.Show(false); q.transform.position = new Vector3(0, -500, 0); } return; } Vector3 c = Centre; int left = all.Count(q => !q.Taken);
            if (left == 0) { Send(30); return; }
            if (Calm)
            {   // what they see: movement and how much of you is above the water; heads down they see little
                float d = Mathf.Max(0, (new Vector3(c.x, 0, c.z) - new Vector3(L.Eye.x, 0, L.Eye.z)).magnitude - 8), see = L.Seen * (1 - .75f * (L.Seen < .5f ? MouthLand.I.Cover(L.transform.position) : 0)) * Mathf.Clamp01(1.25f - d / 92) * (all.Any(q => !q.Taken && q.Up) ? 1 : .4f) * (Daylight.I.Night ? .7f : 1) * (kind == 1 ? 1.2f : 1); if (Q.Hushed) see = 0; Fear = Mathf.Clamp01(Fear + dt * (see > .055f ? see * 1.05f : -.16f)); if (L.Strike > .3f && d < 62 && !Q.Hushed) Scare(L.Eye); else if (Fear >= 1) { Scare(L.Eye); Q.Fled(this); }
            }
            switch (State)
            {
                case S.Come: if (all.All(q => q.Taken || (q.goal - q.transform.position).magnitude < 3) || t > 26) Go(S.Look); break;
                case S.Look: if (t > 2.4f && Fear < .4f) { for (int i = 0; i < all.Length; i++) if (!all[i].Taken) all[i].Go(Edge(i), 6); Go(S.Drink); stay = stayMin + Random.Range(0, 14f); } else if (t > 14) Leave(); break;
                case S.Drink: foreach (var q in all) if (!q.Taken && q.pace > 0 && (q.goal - q.transform.position).magnitude < 1.6f) { q.pace = 0; q.Drink(-MouthLand.I.drinks[Spot].inland); } if (t > stay) Leave(); break;
                case S.Leave: if (t > 14) Send(Random.Range(14f, 30)); break; case S.Bolt: if (t > 5) Send(Random.Range(22f, 36)); break;
            }
        }
    }
}
