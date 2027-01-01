using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // What an owl eats: small mammals that rustle on the ground, and little primates out on the limbs. They hear beating wings from far off, and a gliding owl hardly at all.
    [DefaultExecutionOrder(60)] public sealed class OwlPrey : OwlTarget
    {
        public enum S { Feed, Walk, Alert, Bolt, Hidden, Held } public S State { get; private set; } = S.Hidden; public Animal body; public bool tree; public Vector3 home; public float range = 55, speed = 6.5f, fast = 31; public float Heard; public float Sure { get; private set; } /* seconds you still know where it is */ public float Rang { get; private set; } = -9; public Vector3 RangAt { get; private set; } public int Bolts { get; private set; }
        float t, wait, ring; Vector3 pos, to, up = Vector3.up, fwd = Vector3.forward; List<int> path = new List<int>(); int at, node; float f; Renderer[] rs; readonly int mask = ~(1 << 2); PerchData D => OwlLand.I.perches;
        public override Vector3 At => pos; public override bool Open => State is S.Feed or S.Walk or S.Alert or S.Bolt && OwlRules.I.Hunts; public override float Wide => 5;
        void Awake() { rs = GetComponentsInChildren<Renderer>(true); } void Show(bool b) { foreach (var r in rs) r.enabled = b; body.enabled = b; }
        /// <summary>Comes out again, somewhere at its home and not in front of your feet.</summary>
        public void Out() { for (int k = 0; k < 24; k++) { if (tree) { int i = D.Nearest(home + new Vector3(Random.Range(-range, range), Random.Range(-14, 14), Random.Range(-range, range)), 26); if (i < 0) continue; node = i; path.Clear(); pos = D.p[i]; up = D.n[i]; } else { Vector2 r = Random.insideUnitCircle * range; pos = OwlLand.On(home + new Vector3(r.x, 0, r.y)); if (pos.y < OwlLand.I.level + .3f || Physics.CheckSphere(pos + Vector3.up * 3.5f, 2.2f, mask, QueryTriggerInteraction.Ignore)) continue; up = Vector3.up; } if (Vector3.Distance(pos, Flier.I.Eye) > 50) break; } Heard = Sure = 0; Show(true); To(S.Feed); }
        public void Away() { State = S.Hidden; wait = 1e9f; Show(false); Heard = Sure = 0; } public void Know(float secs) { Heard = 1; Sure = secs; } void To(S s) { State = s; t = 0; wait = s == S.Feed ? Random.Range(3.5f, 7) : s == S.Hidden ? Random.Range(9f, 16) : .8f; }
        public override bool Struck() { State = S.Held; Sfx.At(tree ? "prim_call" : "squeal", pos, .6f, 90); Sure = Heard = 0; return true; } public void Eaten() { Show(false); State = S.Hidden; wait = Random.Range(5f, 9); transform.SetParent(null, true); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; t += dt; Sure -= dt; if (Sure <= 0 && Heard >= 1) Heard = 0; if (Sure <= 0) Heard = Mathf.MoveTowards(Heard, 0, dt * .05f); var P = Flier.I; var R = OwlRules.I; if (State == S.Held) return; if (State == S.Hidden) { if (t > wait && R.Hunts) Out(); return; }
            float d = Vector3.Distance(P.Eye, pos), hear = P.Noise * 135 * R.Hush; if (State is S.Feed or S.Walk && d < hear) { To(S.Alert); body.speed = 0; } float v = 0; switch (State)
            {
                case S.Feed: body.crouch = Mathf.MoveTowards(body.crouch, .5f, dt * 2); if ((ring -= dt) < 0) Rustle(d, .9f); if (t > wait) { Go(false); } break;
                case S.Walk: v = speed; body.crouch = 0; if ((ring -= dt) < 0) Rustle(d, .6f); if (t > 9) To(S.Feed); break;
                case S.Alert: body.crouch = Mathf.MoveTowards(body.crouch, -.5f, dt * 6); if (t > .55f) { Go(true); Bolts++; R.Bolted(this); } break;
                case S.Bolt: v = fast; body.crouch = 0; if ((ring -= dt) < 0) { Rustle(d, 1.2f); ring = .5f; } if (t > 5) Gone(); break;
            }
            if (v > 0 && Move(v * dt)) { if (State == S.Bolt) Gone(); else To(S.Feed); } body.speed = v; body.stride += v * dt / body.strideLength; if (fwd.sqrMagnitude > .1f) transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, up).normalized, up));
        }
        void Gone() { Show(false); To(S.Hidden); Sure = Heard = 0; }
        void Rustle(float d, float loud) { ring = Random.Range(.9f, 1.7f); var P = Flier.I; float reach = (P.State == Flier.S.Perched ? P.Listening ? 330 : 190 : 80) * OwlRules.I.Ears; if (d > reach) return; Rang = Time.time; RangAt = pos; Sfx.At(tree ? "leaf_tick" : "rustle", pos, Mathf.Clamp01(loud * (P.Listening ? .9f : .45f)), reach * 1.1f, .15f); OwlRules.I.Rustled(this, d); }
        void LateUpdate() { if (State == S.Held && Time.deltaTime > 0) Hold(Flier.I); }
        /// <summary>It hangs in your right foot, where you can see it.</summary>
        void Hold(Flier P) { var b = P.body; pos = b.Bone("foot.R").position; var q = b.transform.rotation; transform.SetPositionAndRotation(pos + q * new Vector3(-.5f, .1f, 1.1f), q * Quaternion.Euler(-12, 65, 0)); body.speed = 0; body.airborne = true; }
        // ---------------------------------------------------------------- where it goes
        void Go(bool bolt)
        {
            To(bolt ? S.Bolt : S.Walk); body.airborne = false; if (tree)
            {
                int goal = -1; float b = 1e9f; if (bolt) foreach (var c in OwlLand.I.cover) { float m = ((Vector3)c - pos).sqrMagnitude; if (m < b) { b = m; to = c; } } Vector3 want = bolt ? to : home + Random.insideUnitSphere * range; b = 1e9f; D.Each(want, 24, i => { float m = (D.p[i] - want).sqrMagnitude; if (m < b) { b = m; goal = i; } }); path = goal < 0 ? new List<int>() : D.Path(node, goal, 0, 1, 1500); at = 0; f = 0; if (path.Count < 2 && bolt) { path = Away1(); } return;
            }
            Vector3 from = Flier.I.Eye; from.y = 0; if (bolt) { float b = 1e9f; foreach (var h in OwlLand.I.holes) { Vector3 q = h - pos; q.y = 0; float m = q.magnitude; if (m < 8 || m > 95) continue; m += Vector3.Dot(q.normalized, (from - new Vector3(pos.x, 0, pos.z)).normalized) * 20; if (m < b) { b = m; to = h; } } if (b > 1e8f) to = pos + fwd * 30; return; }
            for (int k = 0; k < 12; k++) { Vector2 r = Random.insideUnitCircle * range; to = OwlLand.On(home + new Vector3(r.x, 0, r.y)); if (to.y > OwlLand.I.level + .3f && !Physics.Linecast(pos + Vector3.up * 3.5f, to + Vector3.up * 3.5f, mask, QueryTriggerInteraction.Ignore)) break; }
        }
        List<int> Away1() { var l = new List<int> { node }; var seen = new HashSet<int> { node }; for (int k = 0; k < 9; k++) { int c = l[^1], g = -1; float b = -1; for (int e = D.start[c]; e < D.start[c + 1]; e++) { int j = D.to[e]; if (seen.Contains(j)) continue; float m = (D.p[j] - Flier.I.Eye).sqrMagnitude; if (m > b) { b = m; g = j; } } if (g < 0) break; l.Add(g); seen.Add(g); } return l; }
        bool Move(float go)
        {
            if (tree)
            {
                if (path.Count < 2 || at >= path.Count - 1) return true; Vector3 a = D.p[path[at]], b = D.p[path[at + 1]]; float l = Mathf.Max(.1f, (b - a).magnitude); f += go / l; if (f >= 1) { at++; f = 0; node = path[at]; if (at >= path.Count - 1) return true; a = b; b = D.p[path[at + 1]]; } up = Vector3.Slerp(D.n[path[at]], D.n[path[at + 1]], f).normalized; Vector3 q = Vector3.Lerp(a, b, f); if (Physics.Raycast(q + up * 1.8f, -up, out var h, 3.4f, mask, QueryTriggerInteraction.Ignore)) q = h.point; if ((b - a).sqrMagnitude > .01f) fwd = Vector3.Slerp(fwd, (b - a).normalized, .3f); pos = q; return false;
            }
            Vector3 d = to - pos; d.y = 0; float m = d.magnitude; if (m < 1.5f) return true; fwd = Vector3.RotateTowards(fwd, d / m, go * .35f, 0); fwd.y = 0; pos += fwd.normalized * Mathf.Min(go, m); if (Physics.Raycast(pos + Vector3.up * 4, Vector3.down, out var g, 12, mask, QueryTriggerInteraction.Ignore)) { pos.y = g.point.y; up = Vector3.Slerp(up, g.normal, .2f); } return false;
        }
    }
}
