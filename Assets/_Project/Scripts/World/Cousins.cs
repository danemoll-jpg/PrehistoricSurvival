using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The ape's group: goes ahead to the next tree, waits when you fall behind, warns, and screams at the hunter together.
    public sealed class Cousins : MonoBehaviour
    {
        public Cousin[] all; public Cousin child; public int Tree { get; private set; } float talk = 6, go = 1; public bool Moving => all.Any(c => c.Moving); public Vector3 Centre { get { Vector3 s = Vector3.zero; foreach (var c in all) s += c.At; return s / all.Length; } } public bool Ahead = true;
        public void PutAt(int tree, Vector3 by) { Tree = tree; var s = Woods.I.Seats(tree, by, 9); if (s.Count == 0) s = Woods.I.Seats(tree, by, 3, 30, 300); for (int i = 0; i < all.Length; i++) all[i].Put(s[(i + 1) % s.Count]); }
        public void GoTo(int tree, Vector3 by) { Tree = tree; var s = Woods.I.Seats(tree, by, 9); if (s.Count == 0) s = Woods.I.Seats(tree, by, 3, 30, 300); for (int i = 0; i < all.Length; i++) all[i].GoTo(s[(i + 1) % s.Count]); Sfx.At("ape_call", Centre, .8f, 380, .1f); }
        public void Scream(Vector3 at) { Sfx.At("ape_mob", Centre, 1, 460, .08f); foreach (var c in all) c.Look = at; go = 5; }
        public float Near(Vector3 p) => all.Min(c => (c.At - p).magnitude);
        void Update()
        {
            var P = Ape.I; if (!P) return; float dt = Time.deltaTime; go -= dt; Vector3 y = P.Heart; float mine = 1e9f; foreach (var c in all) mine = Mathf.Min(mine, (c.At - y).magnitude); foreach (var c in all) { c.Wait = Ahead && (c.At - y).magnitude > 120 && mine > 75; if (go <= 0) c.Look = (c.At - y).magnitude < 45 ? P.Eye : (Vector3?)null; }
            if ((talk -= dt) < 0) { talk = Random.Range(9f, 17); var c = all[Random.Range(0, all.Length)]; if ((c.At - y).magnitude < 320) Sfx.At(c.Moving || (c.At - y).magnitude > 90 ? "ape_call" : "ape_grunt", c.At, .7f, 340, .12f); }
        }
    }
}
