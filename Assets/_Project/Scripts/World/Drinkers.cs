using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    /// <summary>Sends the herds to the drinking places round you, one after another.</summary>
    public sealed class Drinkers : MonoBehaviour
    {
        public static Drinkers I { get; private set; } public Band[] herds; readonly Dictionary<int, float> spoilt = new Dictionary<int, float>(); public bool hold; float next; void Awake() => I = this;
        public void Spoil(int k, float s) => spoilt[k] = Time.time + s; public bool Spoilt(int k) => spoilt.TryGetValue(k, out var t) && t > Time.time; public void Clear() { spoilt.Clear(); foreach (var h in herds) h.Send(Random.Range(2f, 12)); next = 0; }
        public IEnumerable<Quarry> All { get { foreach (var h in herds) if (h.State != Band.S.Away) foreach (var q in h.all) if (!q.Taken) yield return q; } }
        /// <summary>The nearest place where somebody is drinking or on the way.</summary>
        public Band Near(Vector3 p, bool calm = true) => herds.Where(h => calm ? h.Calm : h.State != Band.S.Away).OrderBy(h => (h.Centre - p).sqrMagnitude).FirstOrDefault();
        void Update()
        {
            if (hold || Time.time < next || !Lurker.I) return; next = Time.time + 1; Vector3 me = Lurker.I.Eye; var L = MouthLand.I; int here = herds.Count(h => h.Calm); if (here >= 2) return; var free = herds.Where(h => h.State == Band.S.Away && h.wait <= 0 && h.Time_ && h.Whole).ToList(); if (free.Count == 0) return; var hd = free[Random.Range(0, free.Count)];
            int best = -1; float bs = 1e9f; for (int k = 0; k < L.drinks.Length; k++) { if (Spoilt(k) || herds.Any(h => h.Spot == k)) continue; float d = (L.drinks[k].at - me).magnitude; if (d > 330) continue; float s = Mathf.Abs(d - 75) + (d < 26 ? 80 : 0) + Random.Range(0, 50f); if (s < bs) { bs = s; best = k; } } if (best < 0) return; hd.Come(best); next = Time.time + Random.Range(5f, 12);
        }
    }
}
