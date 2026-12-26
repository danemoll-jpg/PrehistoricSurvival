using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // Plays the ape's forest by itself: -chapter ape -part views,walk,hang,swing,mount,bridge,fall
    public sealed class ApeCheck : MonoBehaviour
    {
        Ape P; Woods W; string dir; int shot, bad; float t0; readonly System.Collections.Generic.List<string> err = new System.Collections.Generic.List<string>();
        void Start() { if (!GameArgs.Has("-psCheck")) { Destroy(this); return; } dir = Chapters.Folder; Pad.Scripted = true; Application.logMessageReceived += (m, s, t) => { if (t is LogType.Exception or LogType.Error) err.Add(m + " " + s); }; t0 = Time.time; StartCoroutine(All()); }
        void Line(string s) => File.AppendAllText(Path.Combine(dir, "so-far.txt"), s + "\n"); void Ok(string n, bool g, string x = "") { if (!g) bad++; Line($"{(g ? "ok  " : "FAIL")}  {n}  {x}"); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), x.EncodeToJPG(88)); Destroy(x); }
        void Stop() { Pad.SMove = Pad.SLook = Vector2.zero; Pad.SLeft = Pad.SRight = Pad.SRun = Pad.SJump = false; }
        IEnumerator All()
        {
            yield return null; P = Ape.I; W = Woods.I; if (Daylight.I) Daylight.I.running = false; Line($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName}"); yield return new WaitForSeconds(3);
            foreach (var x in new (string n, System.Func<IEnumerator> f)[] { ("views", Views), ("walk", Walk), ("hang", Hang), ("bridge", Bridge), ("trees", Trees) }) if (GameArgs.Value("-part") == null || GameArgs.Value("-part").Split(',').Contains(x.n)) { Stop(); Line($"{Time.time - t0,8:0} s  part {x.n}"); yield return x.f(); }
            Ok("no errors", err.Count == 0, err.Count + ""); foreach (var e in err.Take(6)) Line("ERROR " + e); Line(bad == 0 ? "ALL OK" : bad + " FAILED"); File.Copy(Path.Combine(dir, "so-far.txt"), Path.Combine(dir, "report.txt"), true); Application.Quit();
        }
        float Steer(Vector3 to) { P.Aim(to); return 0; }
        IEnumerator Views()
        {
            P.Place(W.place[W.home] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(1); for (int i = 0; i < 4; i++) { P.Aim(P.Eye + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 20 + Vector3.down * 4); yield return new WaitForSeconds(.5f); yield return Pic("home" + i); }
            foreach (int t in new[] { 5, 14 }) { Vector3 p = W.trunk[t] + new Vector3(28, 0, 8); if (Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var h, 90, ~(1 << 2))) { P.Place(h.point + Vector3.up, Vector3.forward); P.Aim(P.Eye + new Vector3(10, 4, 30)); yield return new WaitForSeconds(1); yield return Pic("ground"); } }
            var l = W.limbers.OrderBy(x => (x.transform.position - W.place[W.home]).sqrMagnitude).First(); P.Place(l.transform.position + Vector3.up * 3, l.transform.forward); P.Aim(l.Tip); yield return new WaitForSeconds(1); yield return Pic("thin");
        }
        IEnumerator Walk()
        {   // out along the limb and round the trunk, at every speed
            P.Place(W.place[W.home] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(1); Vector3 a = P.Feet; Pad.SMove = Vector2.up; for (float t = 0; t < 5; t += Time.deltaTime) { Vector3 tr = W.trunk[0]; tr.y = P.Feet.y; P.Aim(tr + Vector3.up * 3); yield return null; if ((P.Feet - tr).magnitude < 17) break; } Stop(); Ok("walks along the limb to the trunk", P.Grounded, $"{(P.Feet - a).magnitude:0.0} units, up {P.Up:0.0}"); yield return Pic("walk");
        }
        IEnumerator Hang()
        {   // under a limb: take it with one hand, let the feet go, swing, change hands, pull up, drop
            Vector3 q = W.place[W.home]; var l = W.limbers.OrderBy(x => (x.transform.position - q).sqrMagnitude).Take(14).OrderByDescending(x => x.Total).First(); float L = l.Total; P.Place(l.transform.position + l.transform.forward * L * .5f + Vector3.up * 5, l.transform.forward); yield return new WaitForSeconds(.5f); l.Along(P.Feet + l.transform.forward * 6, out var s); P.Aim(s); yield return null; Pad.SRight = true; yield return new WaitForSeconds(.4f); Ok("takes the branch with the right hand", P.hand[1].on, $"spot {P.HasSpot}, feet {P.Feet:0}, branch {s:0}"); yield return Pic("hold");
            Pad.SJump = true; yield return new WaitForSeconds(.9f); Ok("hangs from it", P.Hanging, $"rope {P.hand[1].rope:0.0}, {P.Heart.y - P.hand[1].P.y:0.0} below"); yield return Pic("hang"); float far = 0; Vector3 mid = P.Heart; for (float t = 0; t < 3; t += Time.deltaTime) { Pad.SMove = new Vector2(0, Mathf.Sin(t * 2.6f)); far = Mathf.Max(far, (P.Heart - mid).magnitude); yield return null; } Ok("swings", far > 3, $"{far:0.0} units"); Pad.SMove = Vector2.zero;
            l.Along(P.hand[1].P + l.transform.forward * 4, out s); P.Aim(s); yield return null; Pad.SLeft = true; yield return new WaitForSeconds(.5f); Ok("the other hand further on", P.hand[0].on, $"{(P.hand[0].on ? (P.hand[0].P - P.hand[1].P).magnitude : 0):0.0} apart"); Pad.SRight = false; yield return new WaitForSeconds(.8f); yield return Pic("swing"); P.Aim(P.Eye + l.transform.forward * 4 + Vector3.up * 6); Pad.SMove = Vector2.up; float u = 0; while (u < 4 && !P.Grounded) { u += Time.deltaTime; yield return null; } Stop(); yield return new WaitForSeconds(.3f); Ok("pulls itself up on to it", P.Grounded, $"after {u:0.0} s, feet {P.Feet:0}, up {P.Up:0.0}"); yield return Pic("up");
        }
        IEnumerator Trees()
        {   // from the first tree to the far end of the forest, on the bark and over the thin branches
            int goal = Enumerable.Range(0, W.trunk.Length).OrderByDescending(i => W.trunk[i].z - Mathf.Abs(W.trunk[i].x) * .3f).First(), tree = W.Tree(W.home), done = 0; var way = W.Trees(tree, goal); Line($"note  {way.Count} trees to go to the far end, {W.link.Length} ways over"); P.Place(W.place[W.home] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(.5f);
            foreach (int k in way.Take(8))
            {
                var e = W.link[k]; int a = (int)e.x, b = (int)e.y, ta = (int)e.z; if (ta != tree) (a, b) = (b, a); int from = Enumerable.Range(W.first[tree], W.first[tree + 1] - W.first[tree]).OrderBy(i => (W.place[i] - P.Feet).sqrMagnitude).First(); var path = W.Path(from, a); float t0 = Time.time, m = 0; int stuck = 0; string how = "walk"; foreach (int p in path) { float t1 = Time.time; while ((P.Feet - W.place[p]).magnitude > 4.5f && Time.time - t1 < 6) { P.Aim(W.place[p] + W.up[p] * 2.5f); Pad.SMove = Vector2.up; yield return null; } if ((P.Feet - W.place[p]).magnitude > 4.5f && stuck++ == 0) { Line($"note  stuck at {P.Feet:0.0} up {P.Up:0.0} speed {P.Speed:0.0} ground {P.Grounded} stamina {P.Stamina:0.0}, wants {W.place[p]:0.0} up {W.up[p]:0.0}"); yield return Pic("stuck"); } if (stuck > 5) break; } Stop(); m = (P.Feet - W.place[a]).magnitude; float t2 = Time.time - t0;
                // over: along the branch if it starts here, else on to its thin end first, and then along it
                var l = W.Thin(k); Vector3 to = W.place[b]; float t3 = Time.time; bool there = false, own = l && (l.transform.position - W.place[a]).magnitude < (l.transform.position - to).magnitude; string trace = ""; while (Time.time - t3 < 25 && !there)
                {
                    there = P.Grounded && !P.Under && !P.Mounting && (P.Feet - to).magnitude < 16 && (P.Feet - to).magnitude < (P.Feet - W.place[a]).magnitude; if (there) break; Pad.SMove = Vector2.up; Pad.SJump = false;
                    if (P.Mounting) { yield return null; continue; }
                    if (P.Under) { bool back = (P.Under.transform.position - to).magnitude < (P.Under.Tip - to).magnitude; P.Aim(back ? P.Under.transform.position + Vector3.up * 3 : P.Under.Tip + Vector3.up * 2); }
                    else if (!l) { P.Aim(to + Vector3.up * 3); if (Time.time - t3 > 1 && P.Grounded) { how = "jump"; Pad.SJump = true; yield return null; Pad.SJump = false; } }
                    else { l.Along(P.Eye, out var q); P.Aim(own ? Mid(l) : q); if ((q - P.Heart).magnitude < 11 || !own) Pad.SMove = Vector2.up * .4f; if (P.CanStep) { how = "step"; Pad.SJump = true; yield return null; Pad.SJump = false; } }
                    if ((int)((Time.time - t3) / 5) > trace.Count(c => c == ';')) trace += $" {(P.Under ? "on " + P.Under.name : P.Grounded ? P.Ground : "air")} {P.Feet:0};"; yield return null;
                } Stop(); if (!there) Line($"note  branch {(l ? $"{l.name} from {l.transform.position:0} tip {l.Tip:0}" : "none")}, own {own}, from {W.place[a]:0} to {to:0}: {trace}");
                Line($"note  clambered {P.Clambers}; link {k}: {path.Count} places in {t2:0.0} s, {stuck} missed, {m:0.0} off; over {(W.place[a] - to).magnitude:0} by {how} {(there ? "OK" : "NO")} in {Time.time - t3:0.0} s; on {(P.Under ? P.Under.name : P.Ground)} at {P.Feet:0}, {(P.Feet - to).magnitude:0} from it"); if (there) done++; else { yield return Pic("no" + k); P.Place(to + Vector3.up, Vector3.forward); } tree = (int)(ta == tree ? e.w : e.z); yield return new WaitForSeconds(.4f);
            }
            Ok("from tree to tree", done >= Mathf.Min(8, way.Count) - 1, $"{done} of {Mathf.Min(8, way.Count)}"); Vector3 Mid(Limber l) { l.Along(P.Feet + l.transform.forward * 6, out var q); return q + Vector3.up * 2; }
        }
        IEnumerator Bridge()
        {   // out to the thin end of several branches: how far does it carry you, and what is in reach from there?
            int n = 0, good = 0, over = 0; foreach (var l in W.limbers.OrderBy(x => (x.transform.position - W.place[W.home]).sqrMagnitude).Take(8))
            {
                P.Place(l.transform.position + Vector3.up * 3, l.transform.forward); yield return new WaitForSeconds(.4f); float t = 0, end = 0; Vector3 tip0 = l.Tip; while (t < 14 && (P.Grounded || P.Mounting)) { t += Time.deltaTime; end = l.Along(P.Feet, out _); if (P.Mounting || !P.Under && end > .8f) { while (P.Mounting) yield return null; end = 1; over++; break; } P.Aim(l.Tip + Vector3.up * 2); Pad.SMove = Vector2.up * .8f; yield return null; } Stop(); yield return new WaitForSeconds(1.2f); int near = W.Nearest(P.Heart); float d = (W.place[near] - P.Heart).magnitude; bool ok = P.Grounded && end > .9f; n++; if (ok) good++; Line($"note  branch {l.name}, {l.Total:0} long: got to {end:0.00} in {t:0.0} s, tip sank {tip0.y - l.Tip.y:0.0}, strain {l.Strain:0.0}, next hold {d:0.0} away, on foot {P.Grounded}{(l.Broken ? ", BROKE" : "")}"); if (n <= 3) yield return Pic("tip" + n);
            }
            Ok("walks out to the thin end", good >= n * 3 / 4, $"{good} of {n}, stepped over to the next tree {over} times");
        }
    }
}
