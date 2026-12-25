using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Vulpavus, the climbing meat-eater. It walks the same branches as you and is nearly as quick, but it is heavy: a gap wider than its short jump ends the chase. It crouches before it springs.
    public sealed class Stalker : MonoBehaviour
    {
        public enum S { Away, Prowl, Chase, Crouch, Spring, Leave } public S State { get; private set; } public Animal body; public SkinnedMeshRenderer skin; public Shader fur; public const float Jump = 13.5f; public float len = 7, coat = .06f; public Vector3 Head => head ? head.position : transform.position + transform.forward * 3; public bool Hot => State is S.Chase or S.Crouch or S.Spring; public bool Winding => State == S.Crouch; public int Hits { get; private set; } public string Result { get; private set; } = ""; public float Alert { get; private set; }
        List<int> path = new List<int>(); int at; float f, t, wait = 40, repath, noWay, unseen, voice, arc; Vector3 pos, up = Vector3.up, fwd = Vector3.forward, sprung; Transform head; PerchData D => Canopy.I.perches; readonly int mask = ~(1 << 2); bool bit, told;
        void Start() { head = body.Bone("head"); Fur.Dress(skin, fur, 12, coat, 420); gameObject.AddComponent<SkyProbe>().up = 2; body.FootDown = p => { if (Leaper.I && Vector3.Distance(p, Leaper.I.Eye) < 60) Sfx.At("thief_step", p, Hot ? .5f : .35f, 60); }; Show(false); }
        void Show(bool b) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = b; body.enabled = b; }
        void To(S s) { State = s; t = 0; } public void Hold(float secs) { wait = secs; Go(); } void Go() { State = S.Away; Alert = 0; Show(false); path.Clear(); }
        readonly List<(float s, int i)> places = new List<(float, int)>(); readonly List<Vector3> tried = new List<Vector3>();
        /// <summary>Appears on a branch out of sight, somewhere ahead, and only where it has a way to you: the trees stand too far apart for it in many places.</summary>
        public bool Come(float min = 60, float max = 105)
        {
            var p = Leaper.I; int you = p.Grounded && p.Ground != "litter" ? D.Nearest(p.Feet, 14) : -1; if (you < 0) return false; places.Clear(); tried.Clear(); D.Each(p.Eye, max, i => { if (D.kind[i] != 0 || D.p[i].y < 36) return; Vector3 d = D.p[i] - p.Eye; float m = d.magnitude; if (m < min) return; float s = Random.value * 30 - d.z * .25f + (Vector3.Angle(p.cam.transform.forward, d) < 45 ? 25 : 0); places.Add((s, i)); }); places.Sort((a, b) => a.s.CompareTo(b.s)); int best = -1;
            foreach (var (_, i) in places) { bool near = false; foreach (var q in tried) if ((q - D.p[i]).sqrMagnitude < 15 * 15) { near = true; break; } if (near) continue; if (D.Path(i, you, Jump, 1.6f, 5000).Count > 0) { best = i; break; } tried.Add(D.p[i]); if (tried.Count >= 4) break; }
            if (best < 0) return false; Set(best); Show(true); told = false; To(S.Prowl); return true;
        }
        public void Show(int node) { Set(node); Show(true); told = true; To(S.Prowl); }
        public void Set(int node) { path.Clear(); path.Add(node); at = 0; f = 0; pos = D.p[node]; up = D.n[node]; fwd = Vector3.ProjectOnPlane(Vector3.forward, up).normalized; transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, up)); }
        int Here => path.Count == 0 ? D.Nearest(pos) : path[Mathf.Min(f > .5f ? at + 1 : at, path.Count - 1)];
        bool Route(int goal) { int from = path.Count == 0 ? D.Nearest(pos) : path[Mathf.Min(at + (f > .01f ? 1 : 0), path.Count - 1)]; var w = D.Path(from, goal, Jump, 1.6f, 5000); if (w.Count == 0) return false; if (f > .01f && at + 1 < path.Count) { int a = path[at]; path = w; path.Insert(0, a); } else { path = w; f = 0; } at = 0; return true; }
        public void Tick(float dt, float lo, float hi)
        {
            var p = Leaper.I; var R = CanopyRules.I; t += dt; voice -= dt; float d = Vector3.Distance(p.Eye, Head); if (State == S.Away) { if (!R.Safe && !R.Dead && (wait -= dt) < 0) wait = Come() ? Random.Range(lo, hi) : 5; return; }
            bool sees = !R.Dead && !R.Safe && d < Mathf.Lerp(20, 52, p.Notice) * R.Quiet && !Physics.Linecast(Head + transform.up, p.Eye, mask, QueryTriggerInteraction.Ignore) && (d < 9 || Canopy.I.Cover(p.Eye) < .3f || !p.Frozen); float speed = 0; switch (State)
            {
                case S.Prowl:
                    speed = 7.5f; if (at >= path.Count - 1) { int g = -1; float bs = 1e9f; D.Each(pos, 48, i => { if (D.kind[i] != 0) return; float s = (D.p[i] - p.Eye).magnitude + Random.value * 40; if (s < bs) { bs = s; g = i; } }); if (g < 0 || !Route(g)) speed = 0; }
                    Alert = Mathf.MoveTowards(Alert, sees ? 1 : 0, dt * (sees ? Mathf.Lerp(.35f, 1.4f, Mathf.InverseLerp(50, 12, d)) : .25f)); if (sees && !told) { told = true; Sfx.At("stalker_growl", Head, .7f, 90); } if (Alert >= 1) { To(S.Chase); noWay = unseen = 0; repath = 0; Sfx.At("stalker_growl", Head, 1, 130); R.Hunted(); } else if (d > 150 || t > 70) { Go(); wait = Random.Range(lo * .5f, hi * .5f); return; } break;
                case S.Chase:
                    speed = 18.5f; Alert = 1; unseen = sees ? 0 : unseen + dt; if ((repath -= dt) < 0) { repath = .55f; int g = p.Grounded && p.Ground != "litter" ? D.Nearest(p.Feet, 14) : -1; if (g < 0 || !Route(g)) { noWay += .55f; } else noWay = 0; }
                    if (at >= path.Count - 1) speed = 0; if (voice < 0) { voice = Random.Range(2.5f, 5); Sfx.At("stalker_growl", Head, .8f, 100, .12f); } if (noWay > 2.4f) { Give("gap"); R.Escaped(0); } else if (R.Safe && d < 26) { Give("den"); R.Escaped(2); } else if (unseen > 7 || d > 110) { Give("lost"); R.Escaped(1); } else if (d < 7.5f && p.Grounded && sees && !R.Safe) { To(S.Crouch); Sfx.At("stalker_hiss", Head, 1, 60); R.Crouched(); } break;
                case S.Crouch: body.crouch = Mathf.MoveTowards(body.crouch, 1.6f, dt * 4); Face(p.Eye, dt * 7); if (t > .85f) { To(S.Spring); bit = false; sprung = pos; Sfx.At("thief_snap", Head, 1, 60); } break;
                case S.Spring: { float k = Mathf.Clamp01(t / .38f); Vector3 to = p.Eye - fwd * 3 - up * .8f; if (k < .45f) arc = Vector3.Distance(sprung, to); transform.position = sprung + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(to - sprung, up), 5) * k + up * (Mathf.Sin(k * Mathf.PI) * 1.2f); if (k >= .8f && !bit) { bit = true; if (Vector3.Distance(p.Eye, Head) < 3.6f && !R.Safe) { Hits++; Result = "hit"; R.Hurt(.36f, "A Vulpavus caught you on the branch.", fwd); Give("hit"); return; } } if (t > .8f) { pos = sprung; To(S.Chase); repath = 0; noWay = 0; } body.lunge = Mathf.Sin(k * Mathf.PI); body.crouch = 0; Put(false); return; }
                case S.Leave: speed = 12; if (at >= path.Count - 1 && t > 1.5f || t > 9) { Go(); wait = Random.Range(lo, hi); return; } break;
            }
            if (State != S.Crouch) body.crouch = Mathf.MoveTowards(body.crouch, 0, dt * 3); body.lunge = Mathf.MoveTowards(body.lunge, 0, dt * 4); Walk(speed, dt); body.lookAt = d < 40 && Alert > .3f ? p.Eye : (Vector3?)null; Put(true);
        }
        void Give(string why) { Result = why; To(S.Leave); Alert = 0; int g = -1; float bd = 0; D.Each(pos, 46, i => { if (D.kind[i] != 0) return; float d = (D.p[i] - Leaper.I.Eye).magnitude; if (d > bd) { bd = d; g = i; } }); if (g >= 0) Route(g); }
        void Face(Vector3 to, float k) { var d = Vector3.ProjectOnPlane(to - pos, up); if (d.sqrMagnitude > .01f) fwd = Vector3.Slerp(fwd, d.normalized, k).normalized; }
        void Walk(float speed, float dt)
        {
            body.airborne = false; float go = speed * dt; int guard = 0; while (go > 0 && at < path.Count - 1 && guard++ < 6) { Vector3 a = D.p[path[at]], b = D.p[path[at + 1]]; float gap = D.Gap(path[at], path[at + 1]), l = Mathf.Max((b - a).magnitude, .1f), sp = gap > 0 ? 1.5f : 1; float left = (1 - f) * l; if (go * sp < left) { f += go * sp / l; go = 0; } else { go -= left / sp; at++; f = 0; } }
            if (path.Count == 0) return; int i = Mathf.Min(at, path.Count - 1), j = Mathf.Min(at + 1, path.Count - 1); Vector3 A = D.p[path[i]], B = D.p[path[j]], n = Vector3.Slerp(D.n[path[i]], D.n[path[j]], f).normalized, q = Vector3.Lerp(A, B, f); float g = i == j ? 0 : D.Gap(path[i], path[j]); if (g > 0) { q += Vector3.up * (Mathf.Sin(f * Mathf.PI) * g * .22f); body.airborne = true; } else if (Physics.Raycast(q + n * 1.8f, -n, out var h, 3.2f, mask, QueryTriggerInteraction.Ignore)) q = h.point;
            Vector3 mv = q - pos; up = Vector3.Slerp(up, n, 1 - Mathf.Exp(-dt * 7)).normalized; if (mv.magnitude > .02f) fwd = Vector3.Slerp(fwd, Vector3.ProjectOnPlane(mv, up).normalized, 1 - Mathf.Exp(-dt * 8)); fwd = Vector3.ProjectOnPlane(fwd, up).normalized; if (fwd.sqrMagnitude < .1f) fwd = Vector3.ProjectOnPlane(transform.forward, up).normalized; pos = q; body.speed = speed > 0 && i != j ? speed : 0; body.stride += body.speed * dt / body.strideLength;
        }
        void Put(bool p) { if (p) transform.position = pos; if (fwd.sqrMagnitude > .1f) transform.rotation = Quaternion.LookRotation(fwd, up); }
    }
}
