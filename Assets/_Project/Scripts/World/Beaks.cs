using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The herd of Daptocephalus at the horsetails. They see what moves and what stands higher than the plants; whoever creeps through the horsetails comes close.
    public sealed class Beaks : MonoBehaviour
    {
        public Beak[] all; public Vector3[] places; public float Fear { get; private set; } public Vector3? From { get; private set; } public int at, Bolts; public bool Running => t > 0; public Beak Hurt => all.FirstOrDefault(b => b.Bites > 0 && !b.Dead); float t, tick, call;
        public Vector3 Centre { get { Vector3 s = Vector3.zero; int n = 0; foreach (var b in all) if (!b.Dead && b.Shown && b.Bites == 0) { s += b.At; n++; } return n > 0 ? s / n : places[at]; } }
        public void PutAt(int k) { at = k; Fear = t = 0; From = null; for (int i = 0; i < all.Length; i++) all[i].Put(ValleyLand.I.Keep(places[k] + Quaternion.Euler(0, i * 97 + 20, 0) * Vector3.forward * (i == 0 ? 3 : 15 + i * 5), 5), Random.Range(0, 360)); }
        /// <summary>Everybody runs from this place.</summary>
        public void Scare(Vector3 from)
        {
            From = from; Fear = 1; if (t <= 0) { Bolts++; Sfx.At("dapto_voice", Centre, 1, 500, .08f); Sfx.At("quake", Centre, .3f, 260, .1f); } t = 8; int b = at; float bs = -1e9f; for (int i = 0; i < places.Length; i++) { float s = Heavy.Far(places[i], from) - Heavy.Far(places[i], Centre) * .8f + (i == at ? -60 : 0); if (s > bs) { bs = s; b = i; } } at = b; foreach (var h in all) if (!h.Dead && h.Bites == 0) h.Go(ValleyLand.I.Keep(places[at] + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(8f, 34), 5), 42);
        }
        void Update()
        {
            float dt = Time.deltaTime; var P = Prowler.I; var L = ValleyLand.I; if (dt <= 0 || !P || !L) return; t -= dt; if ((call -= dt) < 0) { call = Random.Range(7f, 15); var h = all[Random.Range(0, all.Length)]; if (!h.Dead && h.Shown) Sfx.At("dapto_voice", h.Eye, .35f, 260, .12f); }
            if (t <= 0)
            {
                float see = 0; foreach (var h in all)
                {
                    if (h.Dead || !h.Shown) continue; Vector3 d = P.At - h.At; d.y = 0; float m = d.magnitude; if (m > 190) continue; float open = 1 - L.Hidden(P.At, P.Tall, h.Eye), face = Vector3.Angle(d, h.Fwd) < 110 ? 1 : .35f, s = open * face * Mathf.Clamp01(1.15f - m / 165) * (.05f + P.Speed / 30) * Mathf.Lerp(.55f, 1, h.Up); if (P.Running && m < 95) s += .9f * (1 - .6f * L.Hidden(P.At, 9, h.Eye)); if (m < 17) s += face * .5f; if (s > see) { see = s; From = P.Head; }
                }
                Fear = Mathf.Clamp01(Fear + dt * (see > .05f ? Mathf.Min(see, 1.6f) * .75f : -.11f)); if (Fear >= 1 && !P.Leaping) Scare(P.At);
            }
            else if (t < 5) Fear = Mathf.MoveTowards(Fear, .3f, dt * .2f);
            if ((tick -= dt) > 0) return; tick = 1.1f; if (t <= 0 && Fear < .3f) foreach (var h in all) if (!h.Dead && h.Bites == 0 && h.Idle && Random.value < .14f) h.Go(L.Keep(places[at] + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(4f, 30), 5), 5);
        }
    }
}
