using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Prehistoric
{
    // -psCheck <dir> -chapter canopy: plays the treetops through the real controls, takes pictures, writes report.txt and quits. Does nothing otherwise.
    public sealed class CanopyCheck : MonoBehaviour
    {
        string dir; readonly StringBuilder rep = new StringBuilder(); int shot, bad, errors; readonly List<float> ft = new List<float>(); Leaper P; CanopyRules S; Canopy W; PerchData D; CanopyAir A; bool reached; int misses, jumps, replans;
        void Awake() { dir = GameArgs.Value("-psCheck"); if (dir == null) { enabled = false; return; } Directory.CreateDirectory(dir); Pad.Scripted = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { if (m.StartsWith("Failed to get first mouse")) return; errors++; if (errors < 9) rep.AppendLine("ERROR " + m + " " + (st.Length > 300 ? st.Substring(0, 300) : st)); } }; StartCoroutine(Go()); }
        void Update() { if (dir != null) ft.Add(Time.unscaledDeltaTime); }
        void Ok(string n, bool b, string x = "") { if (!b) bad++; Line((b ? "ok    " : "FAIL  ") + n + "  " + x); } void Line(string s) { rep.AppendLine(s); File.WriteAllText(Path.Combine(dir, "so-far.txt"), rep.ToString()); }
        void Fps(string n) { if (ft.Count < 20) return; ft.Sort(); Line($"fps   {n}: {ft.Count / ft.Sum():0} average, {1 / ft[(int)(ft.Count * .99f)]:0} in the slowest 1%"); ft.Clear(); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), t.EncodeToJPG(90)); Destroy(t); yield return null; ft.Clear(); }
        static void Stop() { Pad.SMove = Vector2.zero; Pad.SRun = Pad.SHold = Pad.SFreeze = false; Pad.SLook = Vector2.zero; }
        float Steer(Vector3 at) { Vector3 d = P.cam.transform.InverseTransformPoint(at); float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, b = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; Pad.SLook = new Vector2(Mathf.Clamp(a * 7, -200, 200), Mathf.Clamp(b * 6, -150, 150)); return Mathf.Sqrt(a * a + b * b); }
        void Calm() { S.owl.Hold(1e6f); foreach (var s in S.stalkers) s.Hold(1e6f); }
        bool Busy => S.Dead || S.Ending || S.Choosing || S.Sleeping;

        /// <summary>One step of the way: walk on along the bark, or look at the next tree and leap.</summary>
        IEnumerator Way(int goal, float time, float maxGap = 34, System.Func<bool> until = null, bool run = false)
        {
            reached = false; float t0 = Time.time; int fails = 0; while (Time.time - t0 < time && fails < 14 && !Busy)
            {
                if (P.Swims) { int q = Trunk(P.Feet, 8); float t1 = Time.time; while (P.Swims && Time.time - t1 < 25 && !Busy) { Steer(D.p[q] + Vector3.up * 2); Pad.SMove = Vector2.up; yield return null; } Stop(); }
                bool low = P.Ground == "litter"; int from = low ? Trunk(P.Feet, 9) : D.Nearest(P.Feet, 9); if (from < 0) from = Trunk(P.Feet, 30); if (from < 0) { fails++; yield return null; continue; } var path = D.Path(from, goal, maxGap); if (path.Count == 0 && maxGap < 37) path = D.Path(from, goal, 37); if (path.Count == 0) { Line($"note  no way from {D.p[from]:0} to {D.p[goal]:0}"); break; } replans++; int i = 0; bool off = false;
                while (i < path.Count && !off && Time.time - t0 < time && !Busy)
                {
                    if (until != null && until()) { Stop(); yield break; } float gap = i == 0 ? 0 : D.Gap(path[i - 1], path[i]); Vector3 to = D.p[path[i]], up = D.n[path[i]]; float t1 = Time.time; if (gap > 0)
                    {   // the leap
                        bool went = false; while (Time.time - t1 < 2.6f && !Busy) { float a = Steer(to + up * .3f); Pad.SMove = Vector2.zero; Pad.SRun = false; if (P.HasTarget && (P.Target - to).magnitude < 3.2f && a < 9 && P.Stamina > .12f) { Pad.SJump = true; went = true; jumps++; break; } yield return null; }
                        if (!went) { if (misses < 6) Line($"note  no ring: from {P.Feet:0.0} up {P.Up:0.0} to {to:0.0} ({(to - P.Feet).magnitude:0.0}), {(P.HasTarget ? $"ring at {P.Target:0.0}" : "none")}, look {Steer(to + up * .3f):0}, stamina {P.Stamina:0.00}"); if ((P.Feet - D.p[path[i - 1]]).magnitude > 1.6f && Time.time - t1 < 3) { off = true; } misses++; fails++; for (int x = D.start[path[i - 1]]; x < D.start[path[i - 1] + 1]; x++) if (D.to[x] == path[i]) D.gap[x] = 99; if (went = P.HasTarget && (P.Target - P.Feet).magnitude > 12 && (P.Target - to).magnitude < 14) { Pad.SJump = true; jumps++; } off = true; } yield return null; yield return null; for (float t = 0; t < 3 && !P.Grounded && !P.Swims; t += Time.deltaTime) yield return null; if (!off && (P.Feet - to).magnitude > 4) off = true; i++; continue;
                    }
                    Vector3 was = P.Feet; float still = 0, far = Mathf.Max(11, (P.Feet - to).magnitude + 5); while ((P.Feet - to).magnitude > 1.25f && !Busy) { float a = Steer(to + up * .75f + P.Up * .2f); Pad.SMove = a < 60 ? Vector2.up : Vector2.up * .3f; Pad.SRun = run && P.Stamina > .3f; if (!P.Grounded) { yield return null; if (P.Swims) { off = true; break; } continue; } if ((still += Time.deltaTime) > .8f) { if ((P.Feet - was).magnitude < .5f) { off = true; fails++; break; } was = P.Feet; still = 0; } if (Time.time - t1 > 5) { off = true; fails++; break; } if ((P.Feet - to).magnitude > far) { off = true; break; } yield return null; } i++;
                }
                Stop(); if (!off && i >= path.Count) { reached = true; yield break; } yield return null;
            }
            Stop();
        }
        int Trunk(Vector3 at, float maxY) { int b = -1; float bd = 1e9f; for (int i = 0; i < D.p.Length; i++) if (D.kind[i] == 1 && D.p[i].y < maxY) { float d = (D.p[i] - at).sqrMagnitude; if (d < bd) { bd = d; b = i; } } return b; }
        int DenNode(int i) => i < W.dens.Length - 1 ? D.Nearest(W.dens[i], 3, 1) : D.Nearest(W.dens[i], 3);

        IEnumerator Go()
        {
            yield return null; P = Leaper.I; S = CanopyRules.I; W = Canopy.I; D = W.perches; A = GetComponent<CanopyAir>(); Daylight.I.running = false; Calm(); Line($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} low={Quality.Low}, {D.p.Length} perches"); yield return new WaitForSeconds(3); var slow = GameArgs.Value("-fps"); if (slow != null) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = int.Parse(slow); }
            foreach (var p in (GameArgs.Value("-part") ?? "leap,fall,swim,eat,young,owl,stalker,fire,heat,sleep,end").Split(',')) { Stop(); switch (p) { case "views": yield return Views(); break; case "photos": Paint.Off = true; yield return Views(); Paint.Off = false; break; case "leap": yield return Leaps(); break; case "young": yield return Young(); break; case "perf": yield return Perf(); break; case "fall": yield return Falls(); break; case "swim": yield return Swims(); break; case "eat": yield return Eats(); break; case "owl": yield return Owls(); break; case "stalker": yield return Stalks(); break; case "fire": yield return Fires(); break; case "heat": yield return Heats(); break; case "sleep": yield return Sleeps(); break; case "end": yield return Ends(); break; case "whole": yield return Whole(); break; } }
            Ok("no errors", errors == 0, errors + ""); rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); File.WriteAllText(Path.Combine(dir, "report.txt"), rep.ToString()); Application.Quit();
        }
        void Begin(int night, float hour = CanopyRules.Dusk) { S.Test(night, hour); Calm(); Daylight.I.running = false; }
        void On(int node, Vector3 look) { P.Place(D.p[node] + D.n[node] * .05f, look - D.p[node]); P.Aim(look); }
        int Limb(Vector3 near, float minUp = .8f) { int b = -1; float bd = 1e9f; for (int i = 0; i < D.p.Length; i++) if (D.kind[i] == 0 && D.n[i].y > minUp) { float d = (D.p[i] - near).sqrMagnitude; if (d < bd) { bd = d; b = i; } } return b; }
        IEnumerator Views()
        {
            yield return Pic("den"); Begin(1); yield return new WaitForSeconds(1); var f = W.dens[0] + new Vector3(1, 0, 24); int n = Limb(f); On(n, D.p[n] + new Vector3(0, -1, 30)); yield return new WaitForSeconds(1.2f); yield return Pic("limb"); yield return new WaitForSeconds(2); Fps("first limb"); P.Aim(W.dens[0] + Vector3.up * 4); yield return new WaitForSeconds(.6f); yield return Pic("home_tree"); P.Aim(P.Eye + P.Fwd * 2 - Vector3.up * 1.5f); yield return new WaitForSeconds(.6f); yield return Pic("hands"); P.Aim(P.Eye + new Vector3(12, -30, 20)); yield return new WaitForSeconds(.6f); yield return Pic("down");
            foreach (var h in new[] { 21f, .5f, 5.4f, 6.6f, 12f }) { Daylight.I.hour = h; P.Aim(P.Eye + new Vector3(3, 0, 30)); yield return new WaitForSeconds(1); yield return Pic($"hour{h:0}"); } Daylight.I.hour = 22; foreach (var (z, name) in new[] { (150f, "dry"), (400f, "swamp"), (470f, "swamp2"), (720f, "dry2"), (965f, "river"), (1130f, "green") }) { n = Limb(new Vector3(0, 66, z)); On(n, D.p[n] + new Vector3(4, -6, 40)); yield return new WaitForSeconds(1.4f); yield return Pic(name); yield return new WaitForSeconds(1.5f); Fps(name); }
            Daylight.I.hour = 6.6f; foreach (var (z, name) in new[] { (430f, "swamp_day"), (965f, "river_day"), (1175f, "green_day") }) { n = Limb(new Vector3(8, 74, z)); On(n, D.p[n] + new Vector3(-4, -8, 40)); yield return new WaitForSeconds(1.4f); yield return Pic(name); }
            Daylight.I.hour = 20; Begin(1); { int v = System.Array.FindIndex(D.kind, k => k == 3); if (v >= 0) { On(v + 4, D.p[v + 7] + Vector3.up); yield return new WaitForSeconds(1); yield return Pic("vine"); } var m = S.food.Where(b => b.kind == 2 && D.Nearest(b.home, 8, 3) >= 0).OrderBy(b => (b.home - W.dens[0]).magnitude).First(); n = D.Nearest(m.home, 8, 3); On(n, m.home); yield return new WaitForSeconds(1); P.Aim(m.pos); yield return Pic("moth"); }
            n = Limb(W.dens[1] + new Vector3(0, 0, 25)); On(n, D.p[n] + Vector3.forward * 20); var s = S.stalkers[0]; int q = Limb(D.p[n] + new Vector3(8, 2, 14)); s.Come(5, 60); s.Set(q); s.enabled = true; P.Aim(D.p[q] + Vector3.up); yield return new WaitForSeconds(.6f); yield return Pic("hunter"); Calm();
        }
        /// <summary>What costs how much: the same view with one thing after another switched off.</summary>
        IEnumerator Perf()
        {
            Begin(1, 22); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; foreach (var z in new[] { 24f, 720f, 965f })
            {
                int n = Limb(new Vector3(1, 62, z)); On(n, D.p[n] + new Vector3(3, 0, 40)); yield return new WaitForSeconds(1.5f); var all = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled).ToArray(); IEnumerator T(string w) { yield return new WaitForSeconds(.5f); ft.Clear(); yield return new WaitForSeconds(1.5f); Line($"cost  z {z:0} {w}: {ft.Average() * 1000:0.0} ms"); } yield return T("all");
                IEnumerator Off(string w, System.Func<MeshRenderer, bool> f) { var l = all.Where(f).ToArray(); foreach (var r in l) r.forceRenderingOff = true; yield return T("without " + w + " (" + l.Length + ")"); foreach (var r in l) r.forceRenderingOff = false; }
                bool Is(MeshRenderer r, string x) { var m = r.GetComponent<MeshFilter>()?.sharedMesh; return m && m.name.Contains(x); } yield return Off("leaves", r => Is(r, "leaves")); yield return Off("far leaves", r => Is(r, " far")); yield return Off("undergrowth", r => Is(r, "Undergrowth")); yield return Off("moss", r => Is(r, "moss")); yield return Off("bark", r => r.sharedMaterial && r.sharedMaterial.shader.name == "PS/Surface"); yield return Off("everything", r => true); var sun = Daylight.I.sun; sun.shadows = LightShadows.None; yield return T("without shadows"); sun.shadows = LightShadows.Soft; S.enabled = false; yield return T("without rules"); S.enabled = true; P.enabled = false; yield return T("without player"); P.enabled = true; A.enabled = false; yield return T("without air"); A.enabled = true; float b = QualitySettings.lodBias; QualitySettings.lodBias = b * .6f; yield return T("lod 0.6"); QualitySettings.lodBias = b;
            } QualitySettings.vSyncCount = 1;
        }
        IEnumerator Leaps()
        {
            Begin(1); S.D.food = 1; yield return new WaitForSeconds(.4f); Ok("starts in the sleeping hole", S.Safe && P.Grounded, $"{P.Feet:0.0}"); int j0 = jumps, m0 = misses; float t0 = Time.time; int goal = Limb(new Vector3(0, 70, 150)); yield return Way(goal, 60); Ok("150 units through the trees", reached, $"{jumps - j0} leaps, {misses - m0} not found, {Time.time - t0:0} s, at {P.Feet:0}, longest {S.D.best / 10:0.0} m"); yield return Pic("after_leaps"); Fps("travelling");
            // leaps anywhere: aim at a perch across a gap, press, and land there
            int good = 0, all = 0, noRing = 0; float worst = 0; var rnd = new System.Random(3); for (int k = 0; k < 60; k++) { int a, e; do { a = rnd.Next(D.p.Length); e = -1; for (int x = D.start[a]; x < D.start[a + 1]; x++) if (D.gap[x] > 8 && D.gap[x] < 32) e = x; } while (e < 0 || D.n[a].y < .5f || D.p[a].z > 1250); int b = D.to[e]; On(a, D.p[b] + D.n[b] * .3f); P.Stamina = 1; yield return null; yield return null; yield return null; yield return null; for (float t = 0; t < .3f; t += Time.deltaTime) { Steer(D.p[b] + D.n[b] * .3f); yield return null; } Stop(); all++; if (!P.HasTarget) { noRing++; continue; } var to = P.Target; Pad.SJump = true; yield return null; yield return null; for (float t = 0; t < 2 && !P.Grounded && !P.Swims; t += Time.deltaTime) yield return null; float off = (P.Feet - to).magnitude; if (off < 3) good++; else worst = Mathf.Max(worst, off); }
            Ok("leaps land where the ring was", good >= (all - noRing) * .93f, $"{good} of {all - noRing}, worst {worst:0.0} off"); Ok("a ring for nearly every gap", noRing <= all * .15f, $"none at {noRing} of {all}"); Fps("leaping");
        }
        IEnumerator Falls()
        {
            Begin(1); int n = Limb(new Vector3(20, 80, 120)); int caught = 0; for (int k = 0; k < 8; k++) { n = Limb(new Vector3(-60 + k * 17, 85, 60 + k * 12)); On(n, D.p[n] + Vector3.forward * 5); Vector3 side = Vector3.Cross(Vector3.up, P.Fwd); P.Place(D.p[n] + side * 5 - Vector3.up * 2, P.Fwd); yield return null; for (float t = 0; t < 2.2f && P.transform.position.y > 6; t += Time.deltaTime) { if (P.Grounded) break; Pad.SJump = true; yield return null; } Pad.SJump = false; if (P.Feet.y > 12) caught++; }
            Ok("falling, a branch can be grabbed", caught >= 5, $"{caught} of 8"); float hp = S.D.health; P.Place(new Vector3(6, 40, 130), Vector3.forward); for (float t = 0; t < 4 && !P.Grounded; t += Time.deltaTime) yield return null; yield return new WaitForSeconds(.5f); Ok("a fall to the ground does not kill", !S.Dead, $"on {P.Ground} at {P.Feet:0}, life {hp:0.0} > {S.D.health:0.0}"); yield return Pic("ground"); int goal = Limb(P.Feet + Vector3.up * 60); yield return Way(goal, 60); Ok("climb back up", reached || P.Feet.y > 40, $"{P.Feet:0}");
        }
        IEnumerator Swims()
        {
            Begin(4); Vector3 mid = new Vector3(0, 4, (W.river0 + W.river1) / 2); P.Place(mid, Vector3.forward); for (float t = 0; t < 3 && !P.Swims; t += Time.deltaTime) yield return null; Ok("falls into the river and swims", P.Swims, $"{P.Feet:0.0}"); yield return new WaitForSeconds(.4f); yield return Pic("swimming"); float t0 = Time.time; int g = Limb(new Vector3(0, 60, W.river1 + 25)); yield return Way(g, 120); Ok("out of the water and up", reached || P.Feet.y > 25, $"{Time.time - t0:0} s, {P.Feet:0}");
        }
        IEnumerator Young()
        {
            Begin(2); S.D.young = false; int n = D.Nearest(W.lost[0], 4), a = -1; float bd = 1e9f; D.Each(W.lost[0], 90, i => { float d = Mathf.Abs((D.p[i] - W.lost[0]).magnitude - 60); if (D.kind[i] == 0 && d < bd) { bd = d; a = i; } }); On(a, W.lost[0]); yield return new WaitForSeconds(.5f); yield return Pic("lost_far"); yield return Way(n, 70, 34, () => S.AtLost); for (float t = 0; t < 2; t += Time.deltaTime) { Steer(W.lost[0] + W.lost[1]); yield return null; } yield return Pic("lost"); Ok("find the lost young one", S.AtLost && S.Prompt != null && S.Prompt.Contains("young"), $"{(P.Feet - W.lost[0]).magnitude:0.0} away, {S.Prompt}"); Pad.SEat = true; yield return null; yield return null; Ok("it climbs on your back", S.D.young && !S.Lost); Stop();
        }
        IEnumerator Eats()
        {
            Begin(1); for (int k = 0; k < 3; k++) { S.D.food = .4f; int had = S.D.eaten; var b = S.food.Where(q => q.kind == k && q.gone <= 0 && q.home.z > 20 && D.Nearest(q.home, 6, 3) >= 0).OrderBy(q => (q.home - new Vector3(0, 60, 60)).magnitude).First(); int n = D.Nearest(b.home, 12, 3); On(n, b.pos); yield return null; for (float t = 0; t < 6 && S.D.eaten == had; t += Time.deltaTime) { Steer(b.pos); if (S.Prompt != null) { if (t < .5f) { yield return Pic("eat" + k); } Pad.SEat = true; } yield return null; } Stop(); Ok("eat " + CanopyRules.Name(k), S.D.eaten > had && S.D.food > .45f, $"food {S.D.food:0.00}"); if (k == 2) yield return Pic("caught"); yield return new WaitForSeconds(1); }
            On(Limb(new Vector3(0, 70, 90)), new Vector3(0, 70, 140)); Pad.SSniff = true; yield return new WaitForSeconds(1.2f); yield return Pic("listening"); Ok("listening", S.Listening > 3);
        }
        IEnumerator Owls()
        {
            Begin(2); int open = -1; for (int i = 0; i < D.p.Length && open < 0; i += 7) if (D.kind[i] == 0 && D.p[i].z > 360 && D.p[i].y > 60 && W.Cover(D.p[i] + Vector3.up) <= 0) open = i; int came = 0; foreach (var how in new[] { "stand", "still", "leaves", "leap" })
            {
                S.D.health = 1; int at = open; if (how == "leaves") { var c = W.cover.Where(q => q.z > 330 && q.y > 45).OrderBy(q => (new Vector3(q.x, q.y, q.z) - D.p[open]).magnitude).First(); at = D.Nearest(new Vector3(c.x, c.y - 2, c.z), 12); } On(at, D.p[at] + Vector3.forward * 20); yield return new WaitForSeconds(.4f); Stop(); bool go = false; for (int k = 0; k < 6000 && !go && how != "leaves"; k++) { if (Owl.Open(P) && S.owl.Come()) go = true; else { if (k % 8 == 0) { open = Random.Range(0, D.p.Length); if (D.kind[open] != 0 || D.p[open].y < 60 || D.p[open].z < 340 || D.p[open].z > 1200 || D.n[open].y < .8f || W.Cover(D.p[open] + Vector3.up) > 0) continue; On(open, D.p[open] + Vector3.forward * 20); } if (k % 40 == 0) yield return null; } }
                if (how == "leaves") { S.owl.Hold(0); S.owl.Call(); for (float t = 0; t < 14 && S.owl.State != Owl.S.Away; t += Time.deltaTime) { S.owl.Tick(0, 50, 60); yield return null; } Ok("thick leaves hide you", S.owl.Result == "hidden", $"{S.owl.Result} cover {W.Cover(P.Eye):0.00}"); Calm(); continue; }
                if (!go) { Ok("the owl finds a way in", false, how); continue; } came++; bool pic = false, jumped = false; for (float t = 0; t < 12 && S.owl.State != Owl.S.Away; t += Time.deltaTime) { Steer(S.owl.transform.position); if (how == "still") { Pad.SLook = Vector2.zero; Pad.SFreeze = true; } if (S.owl.Left < 22 && !pic) { pic = true; yield return Pic("owl_" + how); } if (how == "leap" && S.owl.Left < 15 && !jumped) { jumped = true; Pad.SMove = new Vector2(1, .2f); Pad.SJump = true; } yield return null; } Stop(); Calm();
                if (how == "stand") Ok("standing there, it takes a bite", S.owl.Result == "hit" && S.D.health < .8f, $"{S.owl.Result} life {S.D.health:0.00}"); else Ok(how == "still" ? "holding still, it loses you" : "a leap at the last moment gets away", S.owl.Result != "hit" && S.D.health > .95f, $"{S.owl.Result} life {S.D.health:0.00}"); S.D.health = 1; yield return new WaitForSeconds(2);
            }
        }
        IEnumerator Stalks()
        {
            Begin(2); var s = S.stalkers[0]; foreach (var how in new[] { "stand", "gap" })
            {
                S.D.health = 1; int n = Limb(W.dens[1] + new Vector3(how == "gap" ? 3 : 0, 0, 28)); On(n, D.p[n] + Vector3.forward * 20); bool go = false; for (int k = 0; k < 40 && !go; k++) { go = s.Come(18, 60); if (go) { var w = D.Path(D.Nearest(s.transform.position, 6), n, Stalker.Jump, 1.6f, 5000); if (w.Count == 0) { s.Hold(1e6f); go = false; } } if (k % 5 == 4) yield return null; } Ok("the hunter comes, with a way to you", go); if (!go) continue; float t0 = Time.time, first = -1; string was = ""; bool pic = false, ran = false; while (Time.time - t0 < 45 && s.State != Stalker.S.Away && S.D.health > .95f)
                {
                    if (!ran) Steer(s.Head); if (s.State.ToString() != was) { was = s.State.ToString(); Line($"      {Time.time - t0:0.0} s {was}, {(s.Head - P.Eye).magnitude:0} away"); } if (s.Hot && first < 0) first = Time.time; if (s.Winding && !pic) { pic = true; yield return Pic("hunter_" + how); }
                    if (how == "gap" && s.Hot && !ran && (s.Head - P.Eye).magnitude < 24) { ran = true; int b = -1; float bs = 1e9f; D.Each(P.Feet, 160, i => { if (D.kind[i] != 0 || D.n[i].y < .5f) return; float q = Mathf.Abs((D.p[i] - P.Feet).magnitude - 90) - (D.p[i] - s.Head).magnitude * .3f; if (q < bs) { bs = q; b = i; } }); yield return Way(b, 40, 31, () => s.State == Stalker.S.Leave || S.D.health < .95f, true); } if (s.State == Stalker.S.Leave) break; yield return null;
                }
                Stop(); if (how == "stand") Ok("standing there, it bites", s.Result == "hit", $"{s.Result} life {S.D.health:0.00}, {(first > 0 ? Time.time - first : -1):0.0} s after it saw you"); else Ok("leaping away over gaps shakes it off", s.Result is "gap" or "lost" && S.D.health > .95f, $"{s.Result} life {S.D.health:0.00} after {Time.time - t0:0} s"); Calm(); yield return new WaitForSeconds(1);
            }
        }
        IEnumerator Fires()
        {
            Begin(3); yield return new WaitForSeconds(2); Ok("it burns", S.Fire && S.FireGap > 60, $"{S.FireGap:0} behind"); int n = Limb(W.dens[2] + new Vector3(4, 4, 60)); On(n, D.p[n] - Vector3.forward * 30 + Vector3.up * 2); S.Shift(P.Eye.z - 38); yield return new WaitForSeconds(6); yield return Pic("fire"); yield return new WaitForSeconds(3); Fps("fire"); P.Aim(P.Eye + new Vector3(10, 2, 30)); yield return new WaitForSeconds(1); yield return Pic("fire_ahead"); S.Shift(P.Eye.z - 4); float h = S.D.health; yield return new WaitForSeconds(1.5f); Ok("in the fire it hurts", S.D.health < h - .1f, $"{h:0.00} > {S.D.health:0.00}"); S.D.health = 1; Begin(3); S.D.food = 1; float t0 = Time.time, min = 1e9f; bool watch = true; IEnumerator Watch() { while (watch) { min = Mathf.Min(min, S.FireGap); yield return null; } } StartCoroutine(Watch()); yield return Way(DenNode(3), 260, 31, null, true); watch = false; Ok("outrun it to the sleeping hole", reached && S.Safe, $"{Time.time - t0:0} s, nearest {min:0}, now {S.FireGap:0} behind, life {S.D.health:0.00}"); yield return Pic("fire_den");
        }
        IEnumerator Heats() { Begin(1); Daylight.I.hour = 12; int n = Limb(new Vector3(0, 70, 60)); On(n, D.p[n] + Vector3.forward * 20); float h = S.D.health = .9f; for (float t = 0; t < 20 && S.D.health > h - .02f; t += Time.deltaTime) { S.D.food = .2f; yield return null; } Ok("the day is too hot", S.D.health < h - .01f && !S.Dead, $"{S.D.health:0.00}"); yield return Pic("heat"); }
        IEnumerator Sleeps()
        {
            Begin(1, 22); S.D.food = .3f; P.Place(W.dens[1] + Vector3.up * .3f, Vector3.forward); yield return new WaitForSeconds(.5f); Ok("too hungry to sleep", S.Prompt != null && S.Prompt.Contains("hungry"), S.Prompt); S.D.food = .8f; yield return new WaitForSeconds(.5f); Ok("offered to sleep", S.Prompt != null && S.Prompt.Contains("Sleep"), S.Prompt); yield return Pic("sleep"); Pad.SEat = true; for (float t = 0; t < 8 && !S.Choosing; t += Time.deltaTime) yield return null; Ok("three skills to choose from", S.Choosing && S.Offer.Length == 3); yield return Pic("skills"); Pad.SPick = 1; yield return null; yield return null; var name = S.Offer[S.OfferAt].Item1; Pad.SJump = true; yield return null; yield return null; Ok("skill taken, second night", S.D.night == 2 && S.D.skills != 0, $"{name}, night {S.D.night}, hour {Daylight.I.hour:0.0}, at {P.Feet:0}"); yield return new WaitForSeconds(2); yield return Pic("second_night"); Calm(); S.Hurt(5, "Test.", Vector3.forward); yield return new WaitForSeconds(2); yield return Pic("dead"); yield return new WaitForSeconds(4.5f); Ok("the next one carries on", !S.Dead && S.D.night == 2 && S.Safe && S.D.health > .9f, $"night {S.D.night}, skills {S.D.skills}, life {S.D.health:0.0}"); Calm();
        }
        IEnumerator Ends()
        {
            Begin(4, 5); int g = DenNode(4); int near = -1; float bd = 1e9f; D.Each(D.p[g], 40, i => { float d = Mathf.Abs((D.p[i] - D.p[g]).magnitude - 22); if (d < bd && D.kind[i] == 0) { bd = d; near = i; } }); On(near, D.p[g]); yield return new WaitForSeconds(1); yield return Pic("nearly"); yield return Way(g, 40, 34, () => S.Ending); for (float t = 0; t < 3 && !S.Ending; t += Time.deltaTime) yield return null; Ok("meets its own kind", S.Ending, $"{(P.Feet - D.p[g]).magnitude:0.0} away"); yield return new WaitForSeconds(6.5f); Line($"note  you {P.Feet:0.0} up {P.Up:0.0} look {P.cam.transform.forward:0.00} grounded {P.Grounded}; end {W.dens[4]:0.0}; kin " + string.Join(" ", S.kin.Select(k => $"{k.transform.position:0.0} {k.gameObject.activeSelf} seen {k.skin.isVisible}"))); yield return Pic("together"); yield return new WaitForSeconds(5); Fps("with your kind"); yield return Pic("dawn"); int k = 0; for (float t = 0; t < 70 && !S.Summary; t += Time.deltaTime) { if (S.Card != null && S.Black > .9f && ++k % 400 == 60) yield return Pic("closing"); yield return null; } Ok("closing page", S.Summary && Chapters.CanopyDone); yield return new WaitForSeconds(.5f); yield return Pic("summary");
        }
        /// <summary>The whole chapter as a careful player would: eat when hungry, hide or hold still from the owl, leap away from the hunter.</summary>
        IEnumerator Whole()
        {
            Begin(1); S.D.food = .6f; Daylight.I.running = true; float t0 = Time.time, nt = Time.time; float lim = float.Parse(GameArgs.Value("-minutes") ?? "30", System.Globalization.CultureInfo.InvariantCulture) * 60; int night = 1, lives = S.D.lives; S.Test(1); S.D.food = .6f; float picT = 0; var bored = new HashSet<CanopyRules.Bit>(); while (Time.time - t0 < lim && !S.Ending)
            {
                if (S.D.night != night) { Line($"      night {night}: {(Time.time - nt) / 60:0.0} min"); night = S.D.night; nt = Time.time; bored.Clear(); } if (S.Choosing) { yield return new WaitForSeconds(1); Pad.SJump = true; yield return null; yield return null; continue; } if (S.Dead) { Line($"      died in night {S.D.night}: {S.Card?.Split('\n')[0]} at {P.Feet:0} hour {Daylight.I.hour:0.0}"); while (S.Dead) yield return null; nt = Time.time; continue; } if (S.Sleeping || S.Card != null) { yield return null; continue; }
                if (Time.time > picT) { picT = Time.time + 50; yield return Pic($"night{night}"); } if (S.Safe && S.CanSleep && S.Goal < W.dens.Length - 1 && W.InDen(P.Eye, S.Goal)) { Line($"      hole {S.Goal} at {Daylight.I.hour:0.0} h, food {S.D.food:0.00}, life {S.D.health:0.00}, eaten {S.D.eaten}"); Pad.SEat = true; yield return new WaitForSeconds(1); continue; }
                if (S.Lost && !S.Threat) { yield return Way(D.Nearest(W.lost[0], 4), 25, 31, () => S.AtLost || S.owl.Threat && Owl.Open(P) || S.stalkers.Any(s => s.Hot)); if (S.AtLost) { Pad.SEat = true; yield return null; yield return null; Line($"      young one found: {S.D.young}"); } if (S.D.food > .3f && !S.Threat) continue; }
                bool owl() => S.owl.Threat && Owl.Open(P); bool hunt() => S.stalkers.Any(s => s.Hot); if (owl() && P.Grounded) { while (S.owl.Threat && !S.Dead && !hunt()) { Pad.SFreeze = true; yield return null; } Stop(); continue; }
                if (S.D.food < (S.D.night == 4 ? .5f : .76f) && !S.Fire && !hunt()) { var b = S.food.Where(q => q.gone <= 0 && !bored.Contains(q) && q.home.z > P.Feet.z - 25).OrderBy(q => (q.home - P.Feet).magnitude - (q.home.z - P.Feet.z) * .4f).FirstOrDefault(); if (b != null) { int n = D.Nearest(b.home, 9, 3), had = S.D.eaten; if (n >= 0) yield return Way(n, 40, 31, () => S.Prompt != null && S.Prompt.Contains(CanopyRules.Name(b.kind)) || owl() || hunt()); for (float t = 0; t < 4 && S.D.eaten == had && !owl() && !hunt() && !Busy; t += Time.deltaTime) { Steer(b.pos); if (S.Prompt != null && !S.Prompt.Contains("Sleep")) Pad.SEat = true; yield return null; } Stop(); if (!owl() && !hunt()) bored.Add(b); continue; } }
                yield return Way(DenNode(S.Goal), 25, 31, () => owl() && P.Grounded || S.Safe && W.InDen(P.Eye, S.Goal) || S.D.food < .35f && !S.Fire && !hunt() && S.food.Any(q => q.gone <= 0 && !bored.Contains(q) && (q.home - P.Feet).magnitude < 30), S.Fire || hunt()); yield return null;
            }
            Line($"      night {night}: {(Time.time - nt) / 60:0.0} min"); Ok("the whole chapter", S.Ending, $"{(Time.time - t0) / 60:0.0} min, night {S.D.night}, {S.D.lives - lives} deaths, {S.D.eaten} eaten, {S.D.hits} hits, {S.D.leaps} leaps, best {S.D.best / 10:0.0} m, {misses} leaps not found, {replans} plans");
        }
    }
}
