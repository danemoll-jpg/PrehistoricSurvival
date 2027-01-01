using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // A small feathered dinosaur in the trees. Anchiornis hunts you: it runs along the limbs and flutters after you, but it falls faster than you glide and then has to climb up again.
    // Yi qi only guards its tree: it spreads its wings, hisses, and pushes you off.
    public sealed class Percher : MonoBehaviour
    {
        public enum S { Away, Sit, Run, Air, Warn, Back } public S State { get; private set; } = S.Away; public Animal body; public Flutter wings; public bool guard; public int[] home; /* the trees it guards */ public string voice = "raptor_call", warn = "hiss", bite = "raptor_snap"; public float pace = 19, fly = 32, reach = 8.5f; public float Since { get; private set; } public int Strikes { get; private set; } public int Missed { get; private set; } public Vector3 Middle => transform.position + transform.up * 1.6f; public bool Hot => State is S.Run or S.Air or S.Warn; public bool Active => State != S.Away; public string Tell => $"{State} {Since:0.0} s, rest {rest:0.0}, {Far:0.0} away, perch {node} of tree {TreeAt}, way {step}/{way.Count}, sees you {Clear(Middle, P.Eye)}"; public int TreeAt => node >= 0 ? D.tree[node] : -1;
        PerchData D => GlideLand.I.perches; GlideLand L => GlideLand.I; Glider P => Glider.I; int node = -1, step; List<int> way = new List<int>(); float think, rest, gone; Vector3 a, b, nb, v0, up = Vector3.up, fwd = Vector3.forward; float t, T; public bool Rests => rest > 0;
        public void Go() { State = S.Away; body.gameObject.SetActive(false); }
        public void Come(int perch) { gameObject.SetActive(true); body.gameObject.SetActive(true); node = perch; transform.position = D.p[perch]; up = D.n[perch]; State = S.Sit; Since = 0; rest = 2; gone = 0; way.Clear(); think = 0; Strikes = Missed = 0; Face(P.Eye - transform.position, 1); }
        void Set(S s) { State = s; Since = 0; }
        /// <summary>Looks towards you, but never with its head inside the trunk: then it looks past it.</summary>
        void Face(Vector3 d, float k) { Vector3 f = Vector3.ProjectOnPlane(d, up).normalized, m = Middle; if (f.sqrMagnitude > .5f) for (int i = 0; i < 9; i++) { Vector3 q = Quaternion.AngleAxis((i + 1) / 2 * (i % 2 == 0 ? 32 : -32), up) * f; if (!Physics.Raycast(m - q * .6f, q, 4.2f, ~(1 << 2), QueryTriggerInteraction.Ignore)) { f = q; break; } } Turn(f, k); }
        void Turn(Vector3 d, float k) { Vector3 f = Vector3.ProjectOnPlane(d, up); if (f.sqrMagnitude > .01f) fwd = Vector3.Slerp(fwd, f.normalized, k); fwd = Vector3.ProjectOnPlane(fwd, up).normalized; if (fwd.sqrMagnitude < .5f) fwd = Vector3.ProjectOnPlane(Vector3.forward, up).normalized; transform.rotation = Quaternion.LookRotation(fwd, up); }
        bool Mine(int tree) { if (!guard) return true; foreach (int h in home) if (h == tree) return true; return false; }
        void Update()
        {
            if (State == S.Away || !P || MegaPause) return; float dt = Time.deltaTime; if (dt <= 0) return; Since += dt; rest -= dt; think -= dt; float far = (P.Eye - Middle).magnitude; body.airborne = State == S.Air; body.speed = 0; wings.fold = State is S.Air or S.Warn ? 0 : 1; wings.beat = State == S.Air ? 1 : State == S.Warn ? .5f : 0; int pt = L.Tree(P.transform.position, out float off); bool there = P.Grounded && off < 34, want = (there || !guard) && Mine(pt) && rest <= 0;
            switch (State)
            {
                case S.Sit: case S.Back: Face(P.Eye - transform.position, dt * 4); if (State == S.Back) { if (!Follow(dt)) Set(S.Sit); } if (want && (guard ? far < 92 : true)) { if (Since > .8f) { if (!guard && Since < 99 && far < 130) Sfx.At(voice, Middle, .9f, 220); Set(S.Run); think = 0; } } break;
                case S.Run:
                    if (!want) { if (guard) { way.Clear(); Set(S.Back); break; } }
                    if (rest <= 0 && P.Grounded && far < reach && Clear(Middle, P.Eye)) { Set(S.Warn); Sfx.At(warn, Middle, 1, 120); break; }
                    if (think <= 0)
                    {   // on your tree it comes along the bark; else it flutters across, and arrives lower down
                        think = .7f; if (pt == D.tree[node]) { int g = D.Nearest(P.transform.position, 26); if (g >= 0 && D.tree[g] == pt) { way = D.Path(node, g, .1f, 1.2f, 3000); step = 0; } if (way.Count == 0) Hop(pt, P.transform.position, true); } else if (there || guard || (L.Mid(pt, 60) - L.Mid(D.tree[node], 60)).magnitude < 75) Cross(pt); else Cross(Toward(pt));
                        if (State == S.Air) break;
                    }
                    if (!Follow(dt)) Face(P.Eye - transform.position, dt * 5); break;
                case S.Warn: Turn(P.Eye - transform.position, dt * 9); if (Since > (guard ? .75f : .65f)) { if (P.Grounded && far < reach * 1.15f) { Strikes++; rest = guard ? 7 : 4.5f; if (guard) GlideRules.I.Pushed(this); else GlideRules.I.Bitten(Middle, this); Sfx.At(bite, Middle, 1, 120); } else { Missed++; rest = guard ? 3 : 1.6f; GlideRules.I.Escaped(this); } Set(S.Run); think = .3f; } break;
                case S.Air: t += dt / T; if (t >= 1) { transform.position = b; up = nb; Set(S.Run); think = .25f; Turn(v0, 1); Sfx.At("grab", b, .5f, 70); break; } { Vector3 p = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * (b - a).magnitude * .07f), v = p - transform.position; transform.position = p; up = Vector3.Slerp(Vector3.up, nb, Mathf.Clamp01(t * 4 - 3)); v0 = b - a; Turn(v, dt * 8); } break;
            }
        }
        static bool MegaPause => Time.timeScale == 0; bool Clear(Vector3 p, Vector3 q) => !Physics.Linecast(p, q, ~(1 << 2), QueryTriggerInteraction.Ignore) || (p - q).magnitude < 5;
        bool Follow(float dt)
        {
            if (step >= way.Count) return false; float left = pace * (up.y < .5f ? .62f : 1) * dt; body.speed = left / dt; while (left > 0 && step < way.Count) { Vector3 g = D.p[way[step]], d = g - transform.position; float l = d.magnitude; if (l <= left) { transform.position = g; left -= l; node = way[step++]; } else { transform.position += d / l * left; left = 0; up = Vector3.Slerp(up, D.n[way[step]], dt * 8).normalized; Turn(d, dt * 12); } } return true;
        }
        int Toward(int goal) { Vector3 from = L.trunks[D.tree[node]], g = L.trunks[goal]; int b = goal; float bd = 1e9f; for (int i = 0; i < L.trunks.Length; i++) { float l = (L.trunks[i] - from).magnitude; if (i == D.tree[node] || l > 78 || !Mine(i)) continue; float d = (L.trunks[i] - g).magnitude; if (d < bd) { bd = d; b = i; } } return b; }
        void Cross(int tree) { Vector3 f = L.Mid(tree, transform.position.y); float d = (f - transform.position).magnitude, y = guard ? P.transform.position.y + 6 : Mathf.Min(transform.position.y - d * .22f, P.transform.position.y + 10); Hop(tree, new Vector3(P.transform.position.x, Mathf.Max(y, L.trunks[tree].y + 12), P.transform.position.z), false); }
        void Hop(int tree, Vector3 near, bool same) { int g = L.Foot(tree, near); if (g == node) return; a = transform.position; b = D.p[g]; nb = D.n[g]; T = Mathf.Max(.6f, (b - a).magnitude / fly); t = 0; node = g; way.Clear(); Set(S.Air); Sfx.At("owl_flap", a, .6f, 90); }
        /// <summary>How far behind it has fallen: for the rules.</summary>
        public float Far => (P.Eye - Middle).magnitude;
    }
}
