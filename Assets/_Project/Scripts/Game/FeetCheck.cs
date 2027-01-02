using System.Collections; using System.IO; using System.Text; using UnityEngine; using UnityEngine.SceneManagement;
namespace Prehistoric
{
    /// <summary>Only for tests (-feet, in any chapter where you climb): walk at trunks from the ground, and out along limbs with a stick that is not pushed quite straight. Counts how often you go up, go through wood, slide round a limb, or fall.</summary>
    public sealed class FeetCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Make() { if (GameArgs.Has("-feet") && GameArgs.Value("-psCheck") != null) SceneManager.sceneLoaded += (s, m) => { if (Climber.I || FindAnyObjectByType<Climber>()) new GameObject("FeetCheck").AddComponent<FeetCheck>(); }; }
        readonly StringBuilder rep = new StringBuilder(); string dir; Climber P; int mask = ~(1 << 2), bad, shot; System.Random rnd = new System.Random(3);
        void Line(string s) { rep.AppendLine(s); File.WriteAllText(Path.Combine(dir, "so-far.txt"), rep.ToString()); } void Ok(string n, bool b, string x) { if (!b) bad++; Line((b ? "ok    " : "FAIL  ") + n + "  " + x); }
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); static bool Litter(RaycastHit h) => h.collider.transform.parent && h.collider.transform.parent.name == "Ground";
        IEnumerator Start()
        {
            dir = GameArgs.Value("-psCheck"); Directory.CreateDirectory(dir); P = Climber.I ? Climber.I : FindAnyObjectByType<Climber>(); foreach (var b in FindObjectsByType<MonoBehaviour>()) { string n = b.GetType().Name; if (b != this && (n.EndsWith("Check") || n.EndsWith("Rules") || n == "Survival")) { b.StopAllCoroutines(); b.enabled = false; } }
            Pad.Scripted = true; Time.timeScale = 1; yield return new WaitForSeconds(2); float S = P.Size1; Vector3 home = P.transform.position; Line($"note  {SceneManager.GetActiveScene().name}: {P.GetType().Name}, size {S:0.0}, from {home:0}");
            foreach (bool before in new[] { true, false }) { Climber.Inexact = Ape.Before = before; rnd = new System.Random(3); yield return Trunks(before, S, home); yield return Limbs(before, S, home); }
            Climber.Inexact = Ape.Before = false; Line(bad == 0 ? "ALL OK" : bad + " FAILED"); File.WriteAllText(Path.Combine(dir, "report.txt"), rep.ToString()); Application.Quit();
        }
        void To(Vector3 p, Vector3 f) { if (P is Glider g) g.Place(p, f); else if (P is Scurrier s) s.Place(p, f); else P.Place(p, f); } void Look(Vector3 at) { if (P is Glider g) g.Aim(at); else P.Aim(at); }
        void Halt() { Pad.SMove = Vector2.zero; }
        IEnumerator Trunks(bool before, float S, Vector3 home)
        {
            int n = 0, up = 0, through = 0, still = 0; for (int k = 0; k < 20000 && n < 50; k++)
            {
                Vector3 q = home + new Vector3(R(-170, 170), 0, R(-170, 170)) * Mathf.Max(1, S); if (!Physics.Raycast(new Vector3(q.x, home.y + 900, q.z), Vector3.down, out var g, 2000, mask, QueryTriggerInteraction.Ignore)) continue; var all = Physics.RaycastAll(new Vector3(q.x, home.y + 900, q.z), Vector3.down, 2000, mask, QueryTriggerInteraction.Ignore); bool got = false; foreach (var a in all) if (Litter(a) && a.normal.y > .9f) { g = a; got = true; } if (!got) continue;
                float yaw = R(0, 360); Vector3 d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (!Physics.Raycast(g.point + Vector3.up * 2 * S, d, out var h, 22 * S, mask, QueryTriggerInteraction.Ignore) || Litter(h) || h.distance < 5 * S || Mathf.Abs(h.normal.y) > .35f || Vector3.Dot(h.normal, d) > -.6f) continue; if (!Physics.Raycast(g.point + Vector3.up * 12 * S, d, out var h2, h.distance + 6 * S, mask, QueryTriggerInteraction.Ignore)) continue;
                To(g.point + Vector3.up * .5f, d); yield return new WaitForSeconds(.15f); if ((P.Feet - g.point).magnitude > 2 * S) continue; n++; P.Stamina = 1; Look(h.point); Climber.Tracing = true; string tr = ""; int fr = 0; Vector3 was = P.Feet + P.Up * .7f * S; bool thr = false; float best = 0; for (float t = 0; t < 4.5f; t += Time.deltaTime)
                {
                    Pad.SMove = Vector2.up; yield return null; if (fr++ % 6 == 0 && t < 3) tr += $"\n        {t:0.0} at {P.Feet:0.0} up {P.Up:0.0} fwd {P.Fwd:0.0} on {P.Ground} {Climber.Trace}"; Vector3 now = P.Feet + P.Up * .7f * S; if (Physics.Linecast(was, now, out var w, mask, QueryTriggerInteraction.Ignore) && !Litter(w) && (now - was).magnitude < 4 * S && Physics.CheckSphere(now, .02f, mask) == false && Physics.Linecast(now, was, out var w2, mask, QueryTriggerInteraction.Ignore) && !Litter(w2)) thr = true; was = now; best = Mathf.Max(best, P.Feet.y - g.point.y); if (best > 9 * S) break;
                }
                Halt(); if (best > 7 * S) up++; else if (!before && still++ < 5) Line($"note  did not go up: from {g.point:0.0} to the bark at {h.point:0.0}, now {P.Feet:0.0} up {P.Up:0.0} on {P.Ground}, highest {best:0.0}{(still < 4 ? tr : "")}"); if (thr) { through++; if (!before) Line($"note  through wood: from {g.point:0.0} at {h.point:0.0}"); }
            }
            Line($"note  {(before ? "before" : "now")}: {n} walks at a trunk, up {up}, through wood {through}"); if (!before && n > 5) { Ok("walking at a trunk goes up it", up >= n * .85f, $"{up} of {n}"); Ok("never through wood", through == 0, $"{through}"); }
        }
        IEnumerator Limbs(bool before, float S, Vector3 home)
        {
            int n = 0, low = 0, fell = 0; float sum = 0, went = 0; for (int k = 0; k < 6000 && n < 40; k++)
            {
                Vector3 q = home + new Vector3(R(-170, 170), 0, R(-170, 170)) * Mathf.Max(1, S); var all = Physics.RaycastAll(new Vector3(q.x, home.y + 900, q.z), Vector3.down, 2000, mask, QueryTriggerInteraction.Ignore); foreach (var a in all)
                {
                    if (Litter(a) || a.normal.y < .85f || n >= 40) continue; To(a.point + Vector3.up * .3f, Vector3.forward); Pad.SMove = Vector2.up * .2f; yield return null; yield return null; yield return null; if (!P.OnLimb || P.Axis.sqrMagnitude < .5f || Mathf.Abs(P.Axis.y) > .5f) { Halt(); continue; } Vector3 z = P.Axis; To(a.point + Vector3.up * .3f, z); n++; P.Stamina = 1; float worst = 0, lr = n % 2 == 0 ? .3f : -.3f; string tr = ""; int fr = 0; Climber.Tracing = true; Vector3 from = P.Feet; int on = 0;
                    for (float t = 0; t < 2; t += Time.deltaTime) { Pad.SMove = new Vector2(lr, .95f); yield return null; if (fr++ % 6 == 0) tr += $"\n        {t:0.0} at {P.Feet:0.0} up {P.Up:0.0} top {P.Top:0.0} limb {P.OnLimb} axis {P.Axis:0.0} {Climber.Ask} {Climber.Trace}"; if (Climber.Trace.StartsWith("end") || Climber.Trace == "round the edge") break; /* the end of the limb: what comes after that is meant to go round */ if (!P.Grounded) { if (P.Vel.y < -12) { fell++; break; } continue; } if (P.OnLimb) { on++; worst = Mathf.Max(worst, Vector3.Angle(P.Up, P.Top)); } else if (on > 0 && P.Ground != "litter" && P.Up.y < .1f && Mathf.Abs(Vector3.Dot(P.Up, z)) < .5f) worst = Mathf.Max(worst, 90); } Halt(); sum += worst; went += (P.Feet - from).magnitude; if (worst > 60 && low++ < 5 && !before) Line($"note  slid: {worst:0}" + tr);
                }
            }
            Line($"note  {(before ? "before" : "now")}: {n} limbs, tilted {sum / Mathf.Max(1, n):0} degrees at the worst moment on average, more than 60 on {low}, fell from {fell}, {went / Mathf.Max(1, n):0.0} units each"); if (!before && n > 5) Ok("stays on top of a limb though the stick is a little off", low <= n * .15f, $"{low} of {n}, fell {fell}");
        }
    }
}
