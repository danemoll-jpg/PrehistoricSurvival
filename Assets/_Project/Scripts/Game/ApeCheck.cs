using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // Plays the ape's forest by itself: -chapter ape -part views,walk,hang,bridge,trees | begin,eagle,child,ground,nest,ash,run,end | story (all of it in one go)
    public sealed class ApeCheck : MonoBehaviour
    {
        Ape P; Woods W; ApeRules Q; int frames, lives = 1; string dir; int shot, bad; float t0; readonly System.Collections.Generic.List<string> err = new System.Collections.Generic.List<string>();
        void Start() { if (!GameArgs.Has("-psCheck")) { Destroy(this); return; } dir = Chapters.Folder; Pad.Scripted = true; Application.logMessageReceived += (m, s, t) => { if (t is LogType.Exception or LogType.Error) err.Add(m + " " + s); }; t0 = Time.time; StartCoroutine(All()); }
        void Line(string s) => File.AppendAllText(Path.Combine(dir, "so-far.txt"), s + "\n"); void Ok(string n, bool g, string x = "") { if (!g) bad++; Line($"{(g ? "ok  " : "FAIL")}  {n}  {x}"); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), x.EncodeToJPG(88)); Destroy(x); }
        void Stop() { Pad.SMove = Pad.SLook = Vector2.zero; Pad.SLeft = Pad.SRight = Pad.SRun = Pad.SJump = false; }
        IEnumerator All()
        {
            yield return null; P = Ape.I; W = Woods.I; Q = ApeRules.I; Line($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName}"); yield return new WaitForSeconds(3); Q.Card = null; string part = GameArgs.Value("-part") ?? "story"; frames = Time.frameCount; float ft = Time.realtimeSinceStartup;
            foreach (var x in new (string n, int step, System.Func<IEnumerator> f)[] { ("views", -1, Views), ("walk", -1, Walk), ("hang", -1, Hang), ("bridge", -1, Bridge), ("trees", -1, Trees), ("beasts", -1, Beasts), ("portraits", -1, Portraits), ("snap", -1, SnapIt), ("forks", -1, Forks), ("climbs", -1, Climbs), ("foot", -1, FootOfTrees), ("steady", -1, Steady), ("begin", 0, Begin), ("over", 1, Over), ("eagle", 2, EagleDay), ("child", 3, ChildDay), ("ground", 4, GroundDay), ("nest", 5, Nest), ("ash", 6, AshDay), ("run", 7, Run), ("end", 8, End) }) if (part.Split(',').Contains(x.n) || part == "story" && x.step >= 0) { Stop(); Q.Card = null; Line($"{Time.time - t0,8:0} s  part {x.n}"); if (x.step >= 0 && x.step <= 7 && Q.D.step != x.step) { if (part == "story") Ok($"the story goes on to step {x.step}", false, "it is at " + Q.D.step); if (x.step >= 6) Q.D.day = 2; Q.Enter(x.step, true); } yield return x.f(); if (Q.D.lives > lives) { Line($"note  died {Q.D.lives - lives} times"); lives = Q.D.lives; } }
            float per = (Time.frameCount - frames) / Mathf.Max(1, Time.realtimeSinceStartup - ft); Line($"note  {per:0} frames a second on average; {Q.D.lives - 1} deaths, {Q.D.falls} falls, {Q.D.hits} wounds, {P.Clambers} clambers, {Sfx.Played.Count} kinds of sound");
            Ok("no errors", err.Count == 0, err.Count + ""); foreach (var e in err.Take(6)) Line("ERROR " + e); Line(bad == 0 ? "ALL OK" : bad + " FAILED"); File.Copy(Path.Combine(dir, "so-far.txt"), Path.Combine(dir, "report.txt"), true); Application.Quit();
        }
        float Steer(Vector3 to) { P.Aim(to); return 0; }
        IEnumerator Views()
        {
            P.Place(W.place[W.home] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(1); for (int i = 0; i < 4; i++) { P.Aim(P.Eye + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 20 + Vector3.down * 4); yield return new WaitForSeconds(.5f); yield return Pic("home" + i); }
            foreach (int t in new[] { 5, 14 }) { Vector3 p = W.trunk[t] + new Vector3(28, 0, 8); if (Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var h, 90, ~(1 << 2))) { P.Place(h.point + Vector3.up, Vector3.forward); P.Aim(P.Eye + new Vector3(10, 4, 30)); yield return new WaitForSeconds(1); yield return Pic("ground"); } }
            var l = W.limbers.OrderBy(x => (x.transform.position - W.place[W.home]).sqrMagnitude).First(); P.Place(l.transform.position + Vector3.up * 3, l.transform.forward); P.Aim(l.Tip); yield return new WaitForSeconds(1); yield return Pic("thin");
        }
        IEnumerator Portraits()
        {   // for the first page, without any text
            Paint.Off = true; for (int i = 0; i < 3; i++) { var k = Q.kin.all[i]; Vector3 f = k.transform.forward, h = k.At + k.Up * 5.4f * k.size; int seat = W.Seats(Q.Route[0], k.At + f * 14, 2, 60, 260)[0]; k.enabled = false; P.enabled = false; for (int j = 0; j < 3; j++) { var c = P.cam.transform; Vector3 o = h + Quaternion.AngleAxis(-35 + j * 35, k.Up) * f * 8.5f + k.Up * .6f; k.body.lookAt = o; c.position = o; c.rotation = Quaternion.LookRotation(h + f * 2 - o, Vector3.up); yield return new WaitForSeconds(.7f); yield return Pic("portrait" + i + j); } k.enabled = true; } P.enabled = true; Paint.Off = false;
        }
        /// <summary>Walks like a player who only pushes the stick: from places on the limbs towards the next ones, without ever turning away. Counts how long it stands still.</summary>
        IEnumerator Forks()
        {
            Q.enabled = false; Q.hunter.Away(1e9f); Time.timeScale = 1; var rnd = new System.Random(7); var pairs = W.walk.Where(e => W.place[e.x].y > 60 && W.kind[e.x] < 2 && W.kind[e.y] < 2 && (W.kind[e.x] == 1) != (W.kind[e.y] == 1)).OrderBy(_ => rnd.Next()).Take(int.Parse(GameArgs.Value("-n") ?? "120")).ToArray(); var still = new System.Collections.Generic.List<float>(); int never = 0, off = 0;
            foreach (var e in pairs)
                foreach (bool back in new[] { false, true })
                {
                    int a = back ? e.y : e.x, b = back ? e.x : e.y; Vector3 A = W.place[a], B = W.place[b]; P.Place(A + W.up[a], B - A); P.Stamina = 1; yield return new WaitForSeconds(.15f); if (!P.Grounded || (P.Feet - A).magnitude > 9) { off++; continue; }
                    P.Aim(P.Eye + (B - A).normalized * 20); Vector3 was = P.Feet; float hold = 0, worst = 0, gone = 0, near = (B - P.Feet).magnitude; bool there = false; int cl = P.Clambers; for (float t = 0; t < 6 && !there; t += Time.deltaTime)
                    { Vector3 to = Vector3.ProjectOnPlane(B - P.Feet, P.Up); if (to.sqrMagnitude > 1) P.Aim(P.Eye + to.normalized * 20); Pad.SMove = Vector2.up; yield return null; near = Mathf.Min(near, (B - P.Feet).magnitude); there = near < 5; gone += (P.Feet - was).magnitude; hold += Time.deltaTime; if ((P.Feet - was).magnitude > 1.2f) { was = P.Feet; hold = 0; } worst = Mathf.Max(worst, hold); }
                    Stop(); still.Add(worst); if (!there) never++; if (worst > .8f || !there) Line($"note  fork {a}>{b} kind {W.kind[a]}>{W.kind[b]} {(B - A).magnitude:0} units: still for {worst:0.0} s, there {there}, {near:0.0} away, clambers {P.Clambers - cl}, up {P.Up:0.0}, wanted up {W.up[b]:0.0}, at {P.Feet:0}, on {P.Ground}, thin {(P.Under ? P.Under.name : "no")}");
                }
            still.Sort(); float At(float q) => still.Count == 0 ? 0 : still[Mathf.Min(still.Count - 1, (int)(q * still.Count))]; Line($"note  {still.Count} ways through a fork, {off} left out; standing still: half under {At(.5f):0.0} s, 9 of 10 under {At(.9f):0.0} s, worst {At(1):0.0} s; longer than 0.8 s: {still.Count(x => x > .8f)}, never there: {never}"); Ok("no fork holds you up", still.Count > 0 && still.Count(x => x > .8f) <= still.Count * .05f && never <= still.Count * .05f); Q.enabled = true;
        }
        /// <summary>Long ways through whole trees, up and down and out along limbs: does it ever stand still although you push?</summary>
        IEnumerator Climbs()
        {
            Q.enabled = false; Q.hunter.Away(1e9f); var rnd = new System.Random(11); int ways = 0, stuck = 0; float way = 0, time = 0; for (int k = 0; k < int.Parse(GameArgs.Value("-n") ?? "30"); k++)
            {
                int tree = rnd.Next(W.first.Length - 1), n = W.first[tree + 1] - W.first[tree]; if (n < 12) continue; int a = W.first[tree] + rnd.Next(n), b = W.first[tree] + rnd.Next(n); if (W.kind[a] == 2 || W.kind[b] == 2 || W.place[a].y < 20 || W.place[b].y < 20) continue; var path = W.Path(a, b); if (path == null || path.Count < 4) continue; P.Place(W.place[a] + W.up[a], W.place[path[1]] - W.place[a]); yield return new WaitForSeconds(.2f); ways++; bool held = false;
                foreach (int p in path) { Vector3 was = P.Feet; float hold = 0, t = 0, far = (W.place[p] - P.Feet).magnitude; while ((P.Feet - W.place[p]).magnitude > 5 && t < 3 + far / 8) { P.Stamina = 1; Vector3 to = Vector3.ProjectOnPlane(W.place[p] - P.Feet, P.Up); P.Aim(P.Eye + (to.sqrMagnitude > 1 ? to : W.place[p] - P.Feet).normalized * 20); Pad.SMove = Vector2.up; yield return null; t += Time.deltaTime; time += Time.deltaTime; hold += Time.deltaTime; if ((P.Feet - was).magnitude > 1.5f) { way += (P.Feet - was).magnitude; was = P.Feet; hold = 0; } if (hold > 1.5f) break; }
                    if ((P.Feet - W.place[p]).magnitude > 6) { held = true; if (stuck < 12) Line($"note  {(hold > 1.5f ? "stands still" : "goes past")} in tree {tree} at {P.Feet:0.0} up {P.Up:0.0} speed {P.Speed:0.0} grounded {P.Grounded} on {(P.Under ? P.Under.name : P.Ground)}, wants {W.place[p]:0.0} up {W.up[p]:0.0}"); if (stuck < 5) yield return Pic("stuck"); break; } }
                if (held) stuck++; Stop();
            }
            Line($"note  {ways} ways, {way:0} units in {time:0} s, {way / Mathf.Max(1, time):0.0} a second"); Ok("long ways through the trees without getting stuck", stuck <= ways * .12f, $"{stuck} of {ways}"); Q.enabled = true;
        }
        /// <summary>As Dan did it: on the ground, look at a tree once, and push forward. You must go up on your side of it, never through it. From eight sides of many trees, straight at it and a little beside its middle.</summary>
        IEnumerator FootOfTrees()
        {
            Q.enabled = false; Q.hunter.Away(1e9f); Q.eagle.Hold(1e6f); foreach (bool before in GameArgs.Has("-compare") ? new[] { true, false } : new[] { false })
            {
                Ape.Before = before; int n = 0, up = 0, through = 0, off = 0, pics = 0; float time = 0; var trees = Enumerable.Range(0, W.trunk.Length).Where(i => Enumerable.Range(W.first[i], W.first[i + 1] - W.first[i]).Count(q => W.kind[q] == 1) > 20).OrderBy(i => i == Q.T3 ? -1 : i).Take(int.Parse(GameArgs.Value("-n") ?? "14")).ToArray();
                foreach (int t in trees) for (int k = 0; k < 8; k++)
                    {
                        float a = k * 45 + t * 17; Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward, c = Flat(Enumerable.Range(W.first[t], W.first[t + 1] - W.first[t]).Where(i => W.kind[i] == 1).OrderBy(i => W.place[i].y).Take(6).Aggregate(Vector3.zero, (x, i) => x + W.place[i] / 6)), s = Woods.Floor(c + d * 42); P.Place(s + Vector3.up, -d); P.Stamina = 1; yield return new WaitForSeconds(.2f); if (P.Ground != "litter") { off++; continue; }
                        n++; Vector3 side = Vector3.Cross(Vector3.up, d) * ((k % 3 - 1) * 5); P.Aim(new Vector3(c.x, P.Eye.y, c.z) + side); float h = 0, q = 0, far = 0; for (; q < 9 && h < 30; q += Time.deltaTime) { Pad.SMove = Vector2.up; yield return null; h = Woods.Floor(P.Feet).y; h = P.Feet.y - h; Vector3 o = Flat(P.Feet - c); if (h < 16) far = Mathf.Max(far, Vector3.Angle(o, Flat(s - c))); }
                        Stop(); time += q; if (far > 150) through++; if (h >= 30) up++; if (h < 30 || far > 150) { Line($"note  {(before ? "before" : "now")}: tree {t} from {a % 360:0} degrees: height {h:0}, round it {far:0} degrees, at {P.Feet:0} trunk {c:0}, up {P.Up:0.0}, on {P.Ground}, climbs {P.Climbs}, clambers {P.Clambers}"); if (!before && pics++ < 4) yield return Pic("foot"); }
                    }
                Line($"note  {(before ? "before" : "now")}: {n} walks at a trunk ({off} places left out), up {up}, to the far side {through}, {time / Mathf.Max(1, n):0.0} s each"); if (!before) { Ok("pushing at a trunk from the ground climbs it", up >= n * .97f, $"{up} of {n}"); Ok("and never through it to the far side", through == 0, $"{through}"); }
            } Q.enabled = true; Ape.Before = false;
        }
        /// <summary>Out along limbs with a stick that is not pushed quite straight: how far down the side do the feet drift, and does it fall off?</summary>
        IEnumerator Steady()
        {
            Q.enabled = false; Q.hunter.Away(1e9f); Q.eagle.Hold(1e6f); foreach (bool before in GameArgs.Has("-compare") ? new[] { true, false } : new[] { false })
            {
                Ape.Before = before; var rnd = new System.Random(5); int n = 0, low = 0, fell = 0; float sum = 0, went = 0; for (int k = 0; k < 400 && n < 40; k++)
                {
                    int i = rnd.Next(W.place.Length - 12); if (W.kind[i] != 0 || W.up[i].y < .8f || W.place[i].y < 60 || Enumerable.Range(i, 7).Any(q => W.kind[q] != 0 || (W.place[q + 1] - W.place[q]).magnitude > 12)) continue; Vector3 z = (W.place[i + 6] - W.place[i]).normalized; if (Mathf.Abs(z.y) > .5f) continue; P.Place(W.place[i] + Vector3.up, z); yield return new WaitForSeconds(.15f); if ((P.Feet - W.place[i]).magnitude > 6) continue; n++; P.Stamina = 1; Vector3 from = P.Feet; float worst = 0; string how = "", tr = ""; Climber.Tracing = true; int fr = 0; int cl = P.Clambers; float lr = n % 2 == 0 ? .3f : -.3f; for (float t = 0; t < 2.2f; t += Time.deltaTime) { Pad.SMove = new Vector2(lr, .95f); yield return null; if (P.Grounded && !P.Under && Vector3.Dot(P.Feet - W.place[i + 6], z) < 0) { float an = Vector3.Angle(P.Up, Vector3.up); if (fr++ % 4 == 0) tr += $"\n        {t:0.00} at {P.Feet:0.0} up {P.Up:0.00} limb {P.OnLimb} | {Climber.Ask} | {Climber.Trace}"; if (an > worst) { worst = an; how = $"at {P.Feet:0.0} up {P.Up:0.0} after {t:0.0} s, guided {P.OnLimb}, place {W.Nearest(P.Feet) - i} up {W.up[W.Nearest(P.Feet)]:0.0} {(P.Feet - W.place[W.Nearest(P.Feet)]).magnitude:0.0} away, clambers {P.Clambers - cl}"; } } if (!P.Grounded && !P.Mounting && P.Vel.y < -20) { fell++; break; } } Stop(); sum += worst; went += (P.Feet - from).magnitude; if (worst > 60) { low++; if (!before) Line($"note  limb {i}: {worst:0} {how}"); if (!before && low < 5) Line(tr); }
                }
                Line($"note  {(before ? "before" : "now")}: {n} limbs, tilted {sum / Mathf.Max(1, n):0} degrees at the worst moment on average, more than 60 on {low}, fell from {fell}, {went / Mathf.Max(1, n):0} units each"); if (!before) Ok("stays on top of a limb though the stick is a little off", n > 15 && low <= n * .1f && fell <= 1, $"{low} of {n}, fell {fell}");
            } Q.enabled = true; Ape.Before = false;
        }
        IEnumerator SnapIt()
        {   // a dry branch: it creaks, it breaks, and a hand held out saves you
            int n = 0, broke = 0, saved = 0; foreach (var l in W.limbers.Where(x => x.weak && x.transform.position.y > 90 && x.Total > 14).OrderBy(x => (x.transform.position - P.Feet).sqrMagnitude).Take(6).ToArray())
            {
                P.Place(l.At(.9f) + Vector3.up * 2, l.transform.forward); float t = 0; for (; t < 9 && !l.Broken; t += Time.deltaTime) yield return null; n++; if (l.Broken) broke++; if (n == 1) yield return Pic("snap"); yield return new WaitForSeconds(.45f); Pad.SRight = true; float v = P.Vel.y; for (t = 0; t < 5 && !P.Holding && !P.Grounded; t += Time.deltaTime) yield return null; bool held = P.Holding; yield return new WaitForSeconds(.7f); bool still = P.Holding && P.Hanging || P.Grounded && Q.Height > 30; if (held && still) saved++; Line($"note  {l.name}, {l.Total:0} long: broken {l.Broken}, fell {v:0} fast, caught {held} after {t:0.0} s, now hanging {P.Hanging}, height {Q.Height:0}, health {Q.D.health:0.00}"); if (n <= 2) yield return Pic("saved"); Stop(); Q.D.health = 1; Q.hunter.Away(1e9f); yield return null;
            }
            Ok("dry branches break after a warning", broke == n, $"{broke} of {n}"); Ok("a hand held out in the fall catches something", saved >= n - 1, $"{saved} of {n}");
        }
        IEnumerator Beasts()
        {   // portraits
            var H = Q.hunter; Q.enabled = false; Vector3 c = Woods.Floor(new Vector3(W.trunk[Q.Edge].x - 10, 0, W.trunk[Q.Edge].z + 110)); P.Place(c + Vector3.up, Vector3.forward); H.Come(P.Feet, 60, c + new Vector3(-14, 0, 58)); for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(1.1f); P.Aim(H.Head); yield return null; yield return Pic("hyain" + i); } H.Away(1e9f); P.Place(W.place[W.home] + Vector3.up, Vector3.forward); for (int i = 0; i < 3; i++) { var k = i == 2 ? Q.child : Q.kin.all[i]; P.Aim(k.At + Vector3.up * 3); yield return new WaitForSeconds(.4f); yield return Pic("kin" + i); } Q.enabled = true;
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
            foreach (bool before in GameArgs.Has("-compare") ? new[] { true, false, true, false } : new[] { false }) { Ape.Before = Climber.Inexact = before; if (Q.Dead) break; P.Place(W.place[W.home] + Vector3.up, Vector3.forward); Line($"note  {(before ? "before" : "now")}");
            int done = 0, tree = Q.Route[0]; P.Place(W.place[W.home] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(.5f); for (int i = 0; i + 1 < Q.Route.Count; i++) { yield return Hop(W.Trees(Q.Route[i], Q.Route[i + 1])[0], Q.Route[i]); if (hopped) done++; } var way = Q.Route.Skip(1).ToList();
            Ok("from tree to tree", done >= way.Count - 1, $"{done} of {way.Count}"); } Ape.Before = Climber.Inexact = false;
        }
        Vector3 Mid(Limber l) { l.Along(P.Feet + l.transform.forward * 6, out var q); return q + Vector3.up * 2; }
        bool hopped; int missed; IEnumerator Follow(int tree, int goal)
        {   // over the bark of one tree to a place
            missed = 0; int from = Enumerable.Range(W.first[tree], W.first[tree + 1] - W.first[tree]).OrderBy(i => (W.place[i] - P.Feet).sqrMagnitude).First(); foreach (int p in W.Path(from, goal)) { float t1 = Time.time; while ((P.Feet - W.place[p]).magnitude > 4.5f && Time.time - t1 < 6 && !Q.Dead) { P.Aim(W.place[p] + W.up[p] * 2.5f); Pad.SMove = Vector2.up; yield return null; } if ((P.Feet - W.place[p]).magnitude > 4.5f && missed++ == 0) { Line($"note  stuck at {P.Feet:0.0} up {P.Up:0.0} speed {P.Speed:0.0} on {(P.Under ? P.Under.name : P.Ground)} {P.Grounded}, wants {W.place[p]:0.0} up {W.up[p]:0.0}"); yield return Pic("stuck"); } if (missed > 4 || Q.Dead) break; } Stop();
        }
        IEnumerator Hop(int k, int tree, bool stay = false)
        {   // to the start of the way over, and across
            var e = W.link[k]; int a = (int)e.x, b = (int)e.y; if ((int)e.z != tree) (a, b) = (b, a); float t0 = Time.time; yield return Follow(tree, a); float t2 = Time.time - t0; var l = W.Thin(k); Vector3 to = W.place[b]; float t3 = Time.time; bool there = false, own = l && (l.transform.position - W.place[a]).magnitude < (l.transform.position - to).magnitude; string trace = ""; while (Time.time - t3 < 25 && !there && !Q.Dead)
            {
                there = P.Grounded && !P.Under && !P.Mounting && (P.Feet - to).magnitude < 16 && (P.Feet - to).magnitude < (P.Feet - W.place[a]).magnitude; if (there) break; Pad.SMove = Vector2.up; Pad.SJump = false; if (P.Mounting) { yield return null; continue; }
                if (P.Under) { bool back = (P.Under.transform.position - to).magnitude < (P.Under.Tip - to).magnitude; P.Aim(back ? P.Under.transform.position + Vector3.up * 3 : P.Under.Tip + Vector3.up * 2); }
                else if (!l) { P.Aim(to + Vector3.up); if (P.CanCross) { Pad.SJump = true; yield return null; Pad.SJump = false; } }
                else { l.Along(P.Eye, out var q); P.Aim(own ? Mid(l) : q); if ((q - P.Heart).magnitude < 11 || !own) Pad.SMove = Vector2.up * .4f; if (P.CanStep) { Pad.SJump = true; yield return null; Pad.SJump = false; } }
                if ((int)((Time.time - t3) / 5) > trace.Count(c => c == ';')) trace += $" {(P.Under ? "on " + P.Under.name : P.Grounded ? P.Ground : "air")} {P.Feet:0};"; yield return null;
            } Stop(); hopped = there; Line($"note  way {k}: {t2:0.0} s on the bark, {missed} missed; over {(W.place[a] - to).magnitude:0} units {(there ? "OK" : "NO")} in {Time.time - t3:0.0} s{(there ? "" : $"; branch {(l ? $"{l.name} from {l.transform.position:0} tip {l.Tip:0}" : "none")}, own {own}, from {W.place[a]:0} to {to:0}: {trace}")}"); if (!there && !Q.Dead) { yield return Pic("no" + k); P.Place(to + Vector3.up, Vector3.forward); } yield return new WaitForSeconds(.3f);
        }
        readonly System.Collections.Generic.List<string> last = new(); bool fell1; void LateUpdate() { if (dir == null || !GameArgs.Has("-falls") || !P) return; Climber.Tracing = true; bool f = !P.Grounded && !P.Hanging && !P.Mounting && P.Vel.y < -22; if (f && !fell1) Line("note  FELL\n" + string.Join("\n", last)); fell1 = f || fell1 && !P.Grounded; if (!fell1) { last.Add($"        at {P.Feet:0.0} up {P.Up:0.0} {(P.Grounded ? "on " + P.Ground : "air")} {(P.Under ? P.Under.name : "")} mount {P.Mounting} jump {Pad.SJump} stick {Pad.SMove:0.0} {Climber.Ask} {Climber.Trace}"); if (last.Count > 45) last.RemoveAt(0); } }
        int Here => W.Tree(W.Nearest(P.Feet)); IEnumerator To(int tree) { for (int n = 0; n < 9 && Here != tree && !Q.Dead; n++) { var ks = W.Trees(Here, tree); if (ks.Count == 0) break; yield return Hop(ks[0], Here); } }
        IEnumerator Eat(int n, int tree, bool low = false)
        {
            for (int i = 0; i < n && !Q.Dead; i++) { var f = Q.fruits.Where(x => !x.gone && x.tree == tree && x.low == low).OrderBy(x => (x.at - P.Feet).sqrMagnitude).FirstOrDefault(); if (f == null) { Line("note  no fruit left"); break; } int was = Q.D.eaten; float t = Time.time; if (!low) yield return Follow(tree, Enumerable.Range(W.first[tree], W.first[tree + 1] - W.first[tree]).OrderBy(q => (W.place[q] - f.at).sqrMagnitude).First()); while ((f.at - P.Heart).magnitude > 9 && Time.time - t < 40 && !Q.Dead) { P.Aim(f.at + Vector3.up * 3); Pad.SMove = Vector2.up; Pad.SRun = low; yield return null; if (low && Q.hunter.Hot && Flat(Q.hunter.At - P.Feet).magnitude < 95) yield break; } Stop(); P.Aim(f.at); yield return null; Pad.SEat = true; yield return new WaitForSeconds(.5f); if (Q.D.eaten == was) Line($"note  could not eat at {f.at:0}, stood at {P.Feet:0}"); }
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); IEnumerator Until(System.Func<bool> f, float s) { for (float t = 0; t < s && !f(); t += Time.deltaTime) yield return null; }
        int Low(int tree) => Enumerable.Range(W.first[tree], W.first[tree + 1] - W.first[tree]).Where(i => W.kind[i] == 1).OrderBy(i => W.place[i].y + (W.place[i] - P.Feet).magnitude * .05f).First();
        IEnumerator Down(int tree) { yield return Follow(tree, Low(tree)); Vector3 o = Flat(P.Feet - W.trunk[tree]).normalized; for (float t = 0; t < 22 && !Q.OnGround; t += Time.deltaTime) { P.Aim(Woods.Floor(W.trunk[tree] + o * 34)); Pad.SMove = Vector2.up; yield return null; } Stop(); Line($"note  down at {P.Feet:0}, height {Q.Height:0.0}, up {P.Up:0.0}, on {P.Ground}"); }
        IEnumerator Up(int tree, float high) { float t0 = Time.time; for (float t = 0; t < 26 && Q.Height < high && !Q.Dead; t += Time.deltaTime) { Vector3 tr = W.trunk[tree]; bool on = P.Up.y < .6f && Q.Height > 1; P.Aim(on ? P.Eye + Vector3.up * 12 - Flat(P.Up) * 5 : new Vector3(tr.x, P.Eye.y + 4, tr.z)); Pad.SMove = Vector2.up; Pad.SRun = true; yield return null; } Stop(); Line($"note  climbed to {Q.Height:0} in {Time.time - t0:0.0} s, up {P.Up:0.0}"); if (Q.Height < high) yield return Pic("notup"); }
        // ---------------------------------------------------------------- the story
        IEnumerator Begin() { yield return new WaitForSeconds(1.5f); yield return Pic("begin"); yield return Eat(3, Q.Route[0]); yield return new WaitForSeconds(.5f); Ok("three fruits, and on", Q.D.step == 1, $"step {Q.D.step}, eaten {Q.D.eaten}"); yield return Pic("eaten"); }
        IEnumerator Over() { float t = Time.time; yield return To(Q.T1); yield return new WaitForSeconds(1); Ok("reaches the second fruit tree", Q.D.step == 2, $"after {Time.time - t:0} s, the group {(Q.kin.Centre - P.Feet).magnitude:0} away, {Q.kin.all.Count(c => c.Moving)} still on the way"); yield return Pic("tree2"); }
        IEnumerator EagleDay()
        {
            var E = Q.eagle; yield return Eat(4, Q.T1); int seat = W.Seats(Q.T1, P.Feet, 4).OrderByDescending(i => W.place[i].y).First(); P.Place(W.place[seat] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(.5f); Line($"note  sheltered up there: {BigEagle.Sheltered(P)}"); if (E.State == BigEagle.S.Away) E.Come(); yield return new WaitForSeconds(2.5f); P.Aim(E.At); yield return null; yield return Pic("eagle"); yield return Until(() => E.State is BigEagle.S.Dive or BigEagle.S.Away, 30); Line($"note  eagle {E.State}, dives {E.Dives}"); if (E.State == BigEagle.S.Dive) { P.Aim(E.At); yield return new WaitForSeconds(1.2f); P.Aim(E.At); yield return Pic("dive"); } int h = E.Hits; yield return Until(() => E.State == BigEagle.S.Away, 12); Line($"note  in the open: {E.Result}, health {Q.D.health:0.00}");
            // and now with shelter
            int close = Enumerable.Range(W.first[Q.T1], W.first[Q.T1 + 1] - W.first[Q.T1]).Where(i => W.kind[i] == 1 && W.place[i].y > 110).OrderBy(i => W.place[i].y).First(); P.Place(W.place[close] + W.up[close], Vector3.up); yield return new WaitForSeconds(.5f); h = E.Hits; bool s = BigEagle.Sheltered(P); E.Come(); yield return Until(() => E.State == BigEagle.S.Away, 40); Ok("at the trunk the eagle cannot get at you", E.Hits == h && s, $"sheltered {s}, {E.Result}"); yield return Until(() => Q.D.step == 3, 90); Ok("on to the child", Q.D.step == 3, $"step {Q.D.step}, dives {E.Dives}, hits {E.Hits}");
        }
        IEnumerator ChildDay()
        {
            int a = Q.GapA; yield return Follow(Q.T1, a); P.Aim(Q.child.At + Vector3.up * 2); yield return new WaitForSeconds(.5f); yield return Pic("child"); var l = Q.Bridge; bool own = (l.transform.position - W.place[a]).magnitude < (l.transform.position - W.place[Q.GapB]).magnitude; float t = 0, best = 0, again = 0; Vector3 to = W.place[Q.GapB]; for (; t < 40 && !Q.ChildGoes; t += Time.deltaTime)
            {
                if (P.Mounting) { yield return null; continue; } if (P.Under != l && t > 6 && Time.time > again) { again = Time.time + 9; Line($"note  not on the bridge but on {(P.Under ? P.Under.name : P.Ground)} at {P.Feet:0}, trying again"); P.Place(W.place[a] + Vector3.up, Vector3.forward); yield return new WaitForSeconds(.3f); } if (P.Under != l) { l.Along(P.Eye, out var q); if (own) l.Along(l.transform.position + l.transform.forward * 5, out q); P.Aim(q); Pad.SMove = Vector2.up * .5f; if (P.CanStep) { Pad.SJump = true; yield return null; Pad.SJump = false; } }
                else { float u = l.Along(P.Feet, out _); best = Mathf.Max(best, own ? u : 1 - u); P.Aim(to + Vector3.up * (own ? 0 : 2)); bool end = own ? u > .97f : u < .06f; Pad.SMove = end ? Vector2.zero : Vector2.up * .8f; if (end || (to - P.Heart).magnitude < 10) Pad.SRight = true; if (P.hand[1].on && P.hand[1].limb == l) { Pad.SRight = false; yield return null; } } yield return null;
            }
            Ok("the bridge holds and the child dares", Q.ChildGoes, $"after {t:0.0} s, got to {best:0.00}, on {(P.Under ? P.Under.name : P.Ground)}, holding {P.Holding}, {(to - P.Heart).magnitude:0.0} from the other side"); Pad.SMove = Vector2.zero; P.Aim(Q.child.At + Vector3.up * 3); yield return new WaitForSeconds(1.2f); yield return Pic("bridge"); yield return new WaitForSeconds(1.3f); P.Aim(Q.child.At); yield return Pic("bridge2"); yield return Until(() => Q.D.step == 4, 25); Ok("the child is across", Q.D.step == 4, $"child {(Q.child.At - to).magnitude:0} from the far side"); Stop(); yield return new WaitForSeconds(.5f); if (!P.Under && !P.Grounded) P.Place(to + Vector3.up, Vector3.forward);
        }
        IEnumerator GroundDay()
        {
            if (P.Under) { for (float t = 0; t < 9 && P.Under; t += Time.deltaTime) { P.Aim(W.place[Q.GapB] + Vector3.up * 2); Pad.SMove = Vector2.up; yield return null; } Stop(); } yield return To(Q.T3); float h0 = Q.Height; yield return Pic("above"); yield return Down(Q.T3); Ok("climbs down to the ground", Q.OnGround, $"from {h0:0}, health {Q.D.health:0.00}"); yield return Pic("ground"); var H = Q.hunter; int n = 0; bool shot = false; for (int round = 0; round < 6 && !(Q.D.step == 5) && !Q.Dead; round++)
            {
                yield return Eat(3, Q.T3, true); if (H.Hot || H.Here && Q.Height < 20 && Flat(H.At - P.Feet).magnitude < 120) { n++; P.Aim(H.Head); yield return null; if (!shot) yield return Pic("hunter"); shot = true; if (n == 1) { Pad.SUse = true; yield return new WaitForSeconds(.3f); Line($"note  called: hunter {H.State}, {H.Result}"); } } yield return Up(Q.T3, 45); if (H.Here) { P.Aim(H.Head); yield return new WaitForSeconds(.4f); yield return Pic("below"); } if (Q.D.step == 5) break; yield return Until(() => !H.Here || Flat(H.At - P.Feet).magnitude > 140, 30); yield return Down(Q.T3);
            }
            Ok("three fallen fruits, and back up", Q.D.step == 5, $"step {Q.D.step}; hunted {H.Hunts}, bites {H.Hits}, stopped by the group {H.Scared}, deaths {Q.D.lives - 1}");
        }
        IEnumerator Nest() { yield return To(Q.T4); int s = W.Seats(Q.T4, P.Feet, 4)[0]; yield return Follow(Q.T4, s); yield return Until(() => Q.Prompt != null && Q.Prompt.Contains("nest"), 60); Ok("a place to sleep", Q.Prompt != null && Q.Prompt.Contains("nest"), $"hour {Daylight.I.hour:0.0}, {Q.Prompt}"); yield return Pic("evening"); Pad.SUse = true; yield return Until(() => Q.D.step == 6, 12); Ok("sleeps, and wakes to the ash", Q.D.step == 6 && Q.D.day == 2, $"day {Q.D.day}"); yield return new WaitForSeconds(4); Q.Card = null; }
        IEnumerator AshDay() { yield return new WaitForSeconds(6); yield return Pic("ash"); Q.Card = null; float t = Time.time; yield return To(Q.Edge); yield return new WaitForSeconds(1.2f); Ok("reaches the edge of the trees", Q.D.step == 7, $"after {Time.time - t:0} s, {Q.D.broke} branches broke, {Q.D.falls} falls"); P.Aim(W.trunk[Q.Far] + Vector3.up * 60); yield return new WaitForSeconds(.4f); yield return Pic("edge"); }
        IEnumerator Run()
        {
            var H = Q.hunter; for (int go = 0; go < 4 && !Q.Ending; go++) { yield return Until(() => !Q.Dead, 9); Q.Card = null; yield return Down(Q.Edge); int hits = H.Hits; Vector3 far = W.trunk[Q.Far]; bool shot = false; int open = 0; float t = 0; for (; t < 40 && Flat(far - P.Feet).magnitude > 20 && !Q.Dead; t += Time.deltaTime) { P.Aim(far + Vector3.up * 14); if (t > 2.2f && open == 0) { open = 1; yield return Pic("open"); } Pad.SMove = Vector2.up; Pad.SRun = P.Stamina > .05f; if (H.State == Hyain.S.Charge) { if (!shot) { shot = true; P.Aim(H.Head); yield return null; yield return Pic("charge"); } Pad.SUse = true; } yield return null; } Line($"note  across in {t:0.0} s, bites {H.Hits - hits}, stamina {P.Stamina:0.00}, hunter {H.State} {(H.Here ? Flat(H.At - P.Feet).magnitude : 0):0} away"); if (!Q.Dead) yield return Up(Q.Far, 50); yield return new WaitForSeconds(1); }
            Ok("the far trees", Q.Ending, $"deaths {Q.D.lives - 1}"); yield return new WaitForSeconds(2); yield return Pic("far");
        }
        IEnumerator End() { yield return Until(() => Q.Choosing, 45); Ok("something to pass on", Q.Choosing); yield return Pic("gift"); Pad.SUse = true; yield return new WaitForSeconds(1); Ok("the last page", Q.Summary); yield return Pic("last"); }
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
