using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Prehistoric
{
    // -psCheck <dir> -chapter gorgon: plays the Inostrancevia chapter through the real controls, takes pictures, writes report.txt and quits. Does nothing otherwise.
    public sealed class GorgonCheck : MonoBehaviour
    {
        string dir; readonly StringBuilder rep = new StringBuilder(); int shot, bad, errors; readonly List<float> ft = new List<float>(); Prowler P; GorgonRules S; ValleyLand L; GorgonLand N;
        void Awake() { dir = GameArgs.Value("-psCheck"); if (dir == null) { enabled = false; return; } Directory.CreateDirectory(dir); Pad.Scripted = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { if (m.StartsWith("Failed to get first mouse")) return; errors++; if (errors < 9) rep.AppendLine("ERROR " + m + " " + (st.Length > 300 ? st.Substring(0, 300) : st)); } }; StartCoroutine(Go()); }
        void Update() { if (dir != null) ft.Add(Time.unscaledDeltaTime); } void Write(string f) => File.WriteAllText(Path.Combine(dir, f), rep.ToString()); void Say(string s) { rep.AppendLine($"      {Time.time:0} s  {s}"); Write("so-far.txt"); } void Ok(string n, bool b, string x = "") { if (!b) bad++; rep.AppendLine((b ? "ok    " : "FAIL  ") + n + "  " + x); Write("so-far.txt"); }
        void Fps(string n) { if (ft.Count < 20) return; ft.Sort(); rep.AppendLine($"fps   {n}: {ft.Count / ft.Sum():0} average, {1 / ft[(int)(ft.Count * .99f)]:0} in the slowest 1%"); ft.Clear(); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), t.EncodeToJPG(90)); Destroy(t); yield return null; ft.Clear(); }
        static void Stop() { Pad.SMove = Pad.SLook = Vector2.zero; Pad.SRun = Pad.SFreeze = false; } static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); static float Far(Vector3 a, Vector3 b) => Flat(a - b).magnitude; IEnumerator Till(System.Func<bool> f, float s) { for (float t = 0; t < s && !f(); t += Time.deltaTime) yield return null; } static WaitForSeconds W(float s) => new WaitForSeconds(s);
        float Steer(Vector3 to, float? pitch = null) { Vector3 d = to - P.Eye; float a = Vector3.SignedAngle(P.Fwd, Flat(to - P.Feet), Vector3.up), want = pitch ?? -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; Pad.SLook = new Vector2(Mathf.Clamp(a * 7, -170, 170), Mathf.Clamp((P.Pitch - want) * 6, -110, 110)); return Mathf.Abs(a); }
        IEnumerator Look(Vector3 at, float s = 1) { for (float t = 0; t < s; t += Time.deltaTime) { Steer(at); yield return null; } Pad.SLook = Vector2.zero; }
        IEnumerator To(Vector3 to, float near, float time, bool run = false, System.Func<bool> until = null, bool low = false)
        { float t = 0, stuck = 0, side = 1, dodge = 0; Vector3 was = P.Feet; while (t < time) { Vector3 p = P.Feet, d = Flat(to - p); if (d.magnitude < near || S.Dead || S.Ending || until != null && until()) break; Vector3 g = d.magnitude < 10 ? d.normalized : L.Round(p, d.normalized, 4); float a = Steer(P.Feet + g * 40, 4); Pad.SMove = a > 70 ? Vector2.zero : dodge > 0 ? new Vector2(side, -.4f) : Vector2.up; Pad.SRun = run && P.Stamina > .3f; Pad.SFreeze = low; dodge -= Time.deltaTime; stuck += Time.deltaTime; if (stuck > 2.5f) { if (Far(p, was) < 4 && a < 60) { dodge = 1.2f; side = -side; } was = p; stuck = 0; } t += Time.deltaTime; yield return null; } Stop(); }
        IEnumerator Go()
        {
            yield return null; P = Prowler.I; S = GorgonRules.I; L = ValleyLand.I; N = GorgonLand.I; rep.AppendLine($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} low={Quality.Low}"); yield return W(3);
            foreach (var x in new (string n, System.Func<IEnumerator> f)[] { ("views", Views), ("photo", Photo), ("hunt", HuntT), ("keep", KeepT), ("heat", HeatT), ("water", WaterT), ("storm", StormT), ("end", TheEnd), ("clumsy", Clumsy), ("whole", Whole) }) if (GameArgs.Value("-part") == null ? x.n != "whole" && x.n != "views" && x.n != "photo" : GameArgs.Value("-part").Split(',').Contains(x.n)) { Stop(); yield return Till(() => !S.Dead, 15); Say("part " + x.n); yield return x.f(); }
            foreach (var kv in Sfx.Played) rep.Append(kv.Key + " " + kv.Value + ", "); rep.AppendLine(); Ok("no errors", errors == 0, errors + ""); rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); Write("report.txt"); Application.Quit();
        }
        void Set(int step) { S.Card = null; S.Enter(step, true); S.Black = 0; }
        IEnumerator At(Vector3 from, Vector3 look, string n, float s = .6f) { P.Place(L.Keep(from, 4), look - from); yield return W(s); P.Aim(look); yield return W(.25f); yield return Pic(n); }
        IEnumerator Views()
        {
            yield return Pic("start"); Set(0); yield return W(2); yield return Pic("den"); yield return Look(P.Feet + P.Fwd * 14, 1); yield return Pic("down"); Vector3 h = S.herd.Centre; yield return At(h + new Vector3(-95, 0, -50), h + Vector3.up * 6, "herd"); yield return At(h + new Vector3(34, 0, -30), h + Vector3.up * 5, "herd_near"); var b = S.herd.all[0]; yield return At(b.At + b.Fwd * 26 + Vector3.Cross(Vector3.up, b.Fwd) * 14, b.At + Vector3.up * 5, "one", .3f); yield return At(N.graze[2] + new Vector3(0, 0, 60), N.graze[2] + new Vector3(60, 0, 200), "river_bed");
            Set(1); yield return W(3); P.Aim(S.Kill + Vector3.up * 2); yield return W(.3f); yield return Pic("kill"); var r = S.robbers[0]; P.Aim(r.Head); yield return W(.2f); yield return Pic("thieves"); P.Place(L.Keep(r.At + r.Fwd * 26, 4), -r.Fwd); P.Aim(r.At + Vector3.up * 4); yield return W(.15f); yield return Pic("thief");
            Set(2); yield return W(2); yield return Pic("noon"); yield return At(N.bad + new Vector3(-38, 0, -10), N.bad + new Vector3(40, -2, 10), "green_pool"); int k = 0; for (int i = 0; i < N.crowns.Length; i++) if (Far(N.crowns[i], new Vector3(60, 0, -60)) < Far(new Vector3(N.crowns[k].x, 0, N.crowns[k].z), new Vector3(60, 0, -60))) k = i; var sh = N.ShadeAt(k); yield return At(sh + new Vector3(-90, 0, 20), sh + Vector3.up * 20, "shade"); yield return At(sh, sh + new Vector3(60, 8, 40), "in_the_shade"); yield return At(new Vector3(60, 0, -60), new Vector3(200, 10, -40), "cracked");
            Set(3); yield return W(2); P.Aim(S.giant.Head); yield return W(.3f); yield return Pic("last_water"); var g = S.giant; yield return At(g.At + g.Fwd * 38 + Vector3.Cross(Vector3.up, g.Fwd) * 26, g.At + Vector3.up * 7, "giant"); yield return At(g.At + Vector3.Cross(Vector3.up, g.Fwd) * 46, g.At + Vector3.up * 7, "giant_side");
            Set(4); yield return W(3); yield return Pic("storm"); var t = S.Trees[0]; P.Place(L.Keep(t.At + new Vector3(50, 0, 0), 4), Vector3.left); yield return W(1.2f); P.Aim(t.At + Vector3.up * 14); yield return Pic("creaks"); yield return W(2.6f); yield return Pic("fallen"); yield return At(N.lee + N.leeLook * 50 + new Vector3(0, 0, 14), N.lee + Vector3.up * 6, "the_other"); Fps("views");
        }
        IEnumerator Photo()
        {
            Set(1); yield return null; Paint.Off = true; S.enabled = false; P.enabled = false; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(false); foreach (var q in S.robbers) q.Away(); foreach (var b in S.herd.all) b.Show(false); var c = P.cam; c.fieldOfView = 36; var m = S.asleep; m.gameObject.SetActive(true); m.crouch = 0; Vector3 o = N.graze[2]; float best = -1; for (float gx = -380; gx < 380; gx += 9) for (float gz = -380; gz < 400; gz += 9) { var q = new Vector3(gx, 0, gz); if (!L.Free(q, 20) || L.Grass(q) > 0 || ValleyLand.Y(gx, gz) > -1) continue; float ok = 0; for (int a = 0; a < 12; a++) for (int d = 12; d < 50; d += 9) { var w = q + Quaternion.Euler(0, a * 30, 0) * Vector3.forward * d; if (L.Grass(w) < .1f && L.Free(w, 3)) ok++; } if (ok > best) { best = ok; o = ValleyLand.On(q); } } Vector3 f = new Vector3(.3f, 0, 1).normalized, r = Vector3.Cross(Vector3.up, f); m.transform.SetPositionAndRotation(o, Quaternion.LookRotation(f));
            foreach (float hr in new[] { 8.2f, 16.8f }) { Daylight.I.hour = hr; yield return W(2); foreach (var (x, y, z, jw) in new[] { (22f, 6f, 30f, .1f), (-24, 6, 26, .8f), (30, 7, 12, 0), (10, 5, 36, .9f), (-34, 8, 6, .1f), (14, 4, 26, .5f) }) { m.jawOpen = jw; P.transform.position = o + r * x + f * (z + 30); c.transform.position = ValleyLand.On(o + r * x + f * z) + Vector3.up * y; c.transform.LookAt(o + Vector3.up * 7 + f * 7); m.lookAt = c.transform.position + Vector3.Cross(Vector3.up, c.transform.forward) * 8; yield return W(.6f); yield return Pic("photo"); } } Paint.Off = false; S.enabled = P.enabled = true; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(true);
        }
        static Vector3 Side(Vector3 v) => Vector3.Cross(Vector3.up, v);
        void Away(Vector3 from, bool run = true) { Vector3 o = Flat(P.Feet - from).normalized; float a = Steer(P.Feet + L.Round(P.Feet, o, 4) * 40, 2); Pad.SMove = a < 80 ? Vector2.up : Vector2.down; Pad.SRun = run && a < 80; }
        IEnumerator Hunt0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0; bool pa = false, pb = false; while (Time.time - t0 < time && S.D.step == 0 && !S.Dead)
            {
                yield return null; if (Time.time > tl) { tl = Time.time + 8; Say($"  {Time.time - t0:0}: part {S.Part}, herd at {Far(S.herd.Centre, P.Feet):0} fear {S.herd.Fear:0.00} running {S.herd.Running}, blood {(S.Hurtone ? S.Hurtone.Blood : 0):0.00}, strength {S.Food:0.00}, life {S.D.health:0.00}"); }
                if (S.Part == 0) { var b = S.herd.all.Where(q => !q.Dead).OrderBy(q => Far(q.At, P.Feet)).First(); float d = Far(b.At, P.Feet); Pad.SFreeze = d < 130 && !S.herd.Running; if (S.herd.Fear > .6f && !S.herd.Running && d > 32) { Pad.SMove = Vector2.zero; continue; } float a = Steer(P.Feet + L.Round(P.Feet, Flat(b.At - P.Feet).normalized, 4) * 40, 2); Pad.SMove = a < 60 ? Vector2.up : Vector2.zero; Pad.SRun = d > 220 && P.Stamina > .4f; if (pics && !pa && d < 60) { pa = true; yield return Pic("creep"); } if (d < 33 && Mathf.Abs(Steer(b.At)) < 12) Pad.SJump = true; }
                else if (S.Part == 1 && S.Hurtone) { var b = S.Hurtone; if (pics && !pb) { pb = true; yield return W(.35f); yield return Pic("bitten"); } float d = Far(b.At, P.Feet); if (b.Angry > 0 && d < 45) Away(b.At); else if (d > 75) { Pad.SRun = d > 110; Steer(P.Feet + L.Round(P.Feet, Flat(b.At - P.Feet).normalized, 4) * 40, 2); Pad.SMove = Vector2.up; } else { Pad.SRun = false; Pad.SMove = Vector2.zero; Steer(b.At + Vector3.up * 4); } }
                else if (S.Part == 2) { if (pics && pb) { pb = false; pics = false; yield return Look(S.Kill + Vector3.up * 3, .8f); yield return Pic("down"); } yield return To(S.Kill, 22, 4); }
            } Stop(); Say($"hunt: step {S.D.step}, {S.D.bites} bites, {S.D.misses} missed, {S.herd.Bolts} times the herd ran, {S.D.hits} hits, life {S.D.health:0.00}, {Time.time - t0:0} s");
        }
        IEnumerator HuntT() { Set(0); yield return Hunt0(260, true); Ok("the prey is down", S.D.step == 1, $"{S.D.bites} bites"); Fps("hunt"); }
        IEnumerator Keep0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0; bool pa = false, pb = false; while (Time.time - t0 < time && S.D.step == 1 && !S.Dead)
            {
                yield return null; if (Time.time > tl) { tl = Time.time + 6; Say($"  {Time.time - t0:0}: {string.Join(" ", S.robbers.Select(x => x.State + " " + Far(x.At, S.Kill).ToString("0")))}, full {S.Eaten:0.00}, meat {S.Meat:0.00}, life {S.D.health:0.00}"); }
                var r = S.robbers.Where(x => x.Near).OrderBy(x => Far(x.At, P.Feet)).FirstOrDefault(); if (r) { if (pics && !pb && r.State == Robber.S.Tear) { pb = true; yield return Pic("it_tears"); } float d = Far(r.At, P.Feet), a = Steer(r.At + Vector3.up * 3); if (S.Eating) Pad.SJump = true; Pad.SMove = a < 50 && d > 14 ? Vector2.up : Vector2.zero; if (!P.Leaping && !S.Eating && a < 16 && d < 36) Pad.SJump = true; continue; }
                Pad.SMove = Vector2.zero; if (S.Eating) { if (pics && !pa && S.Eaten > .15f) { pa = true; yield return Pic("eat"); } continue; } if (S.Eaten >= 1) continue; if (Far(S.Kill, P.Feet + P.Fwd * 11) > 12) { Vector3 d = Flat(S.Kill - P.Feet); Steer(S.Kill + Vector3.up * 3); Pad.SMove = d.magnitude > 16 ? Vector2.up : d.magnitude < 8 ? Vector2.down : Vector2.zero; } else { Pad.SEat = true; yield return W(.2f); }
            } Stop(); Say($"keep: full {S.Eaten:0.00}, meat {S.Meat:0.00}, life {S.D.health:0.00}, {S.D.hits} hits, {Time.time - t0:0} s");
        }
        IEnumerator KeepT() { if (S.D.step != 1) Set(1); yield return Keep0(200, true); Ok("you eat until you are full", S.D.step == 2, $"meat {S.Meat:0.00}, life {S.D.health:0.00}"); Fps("keep"); }
        IEnumerator Heat0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0, hot = 0; bool pa = false, pb = false; while (Time.time - t0 < time && S.D.step == 2 && !S.Dead)
            {
                hot = Mathf.Max(hot, S.Heat); if (Time.time > tl) { tl = Time.time + 8; Say($"  {Time.time - t0:0}: part {S.Part}, heat {S.Heat:0.00} (most {hot:0.00}), shade {S.Shade:0.0}, next {(S.NextShade < 0 ? -1 : Far(N.ShadeAt(S.NextShade), P.Feet)):0}, me {P.Feet.x:0} {P.Feet.z:0}, life {S.D.health:0.00}"); } if (S.Shade > .5f && S.Heat > .3f) { Stop(); if (pics && !pa) { pa = true; yield return Pic("in_the_shade"); } yield return null; continue; }
                if (pics && !pb && S.Part == 1) { pb = true; yield return Look(N.bad + new Vector3(14, -3, 4), .7f); yield return Pic("green_water"); } Vector3 g = S.NextShade >= 0 && S.Heat > .35f ? N.ShadeAt(S.NextShade) : S.Part == 0 ? N.bad : N.last; yield return To(g, 6, .5f, false, () => S.D.step != 2);
            } Stop(); Say($"heat: most {hot:0.00}, life {S.D.health:0.00}, {Time.time - t0:0} s");
        }
        IEnumerator HeatT() { if (S.D.step != 2) Set(2); yield return Heat0(200, true); Ok("across the hot river bed", S.D.step == 3, $"life {S.D.health:0.00}"); Fps("heat"); }
        IEnumerator Water0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0; bool pa = false, pb = false, pc = false; while (Time.time - t0 < time && S.D.step == 3 && !S.Dead)
            {
                yield return null; var g = S.giant; if (Time.time > tl) { tl = Time.time + 6; Say($"  {Time.time - t0:0}: giant {g.State} anger {g.Anger:0.00} at {Far(g.At, P.Feet):0}, water {S.Water:0.00}, life {S.D.health:0.00}"); } if (S.Water >= 1) { Stop(); continue; }
                if (g.State == Shield.S.Charge) { if (S.Drinking) Pad.SEat = true; Vector3 w = Side(Flat(P.Feet - g.At).normalized); if (!L.Free(P.Feet + w * 20, 4)) w = -w; float a = Steer(P.Feet + w * 40, 2); Pad.SMove = a < 80 ? Vector2.up : Vector2.zero; Pad.SRun = true; if (pics && !pc) { pc = true; yield return Pic("charge"); } continue; } Pad.SRun = false;
                bool down = g.State is Shield.S.Drink or Shield.S.Lower; if (!down) { if (S.Drinking) { Pad.SEat = true; if (pics && !pb) { pb = true; yield return W(.9f); yield return Look(g.Head, .5f); yield return Pic("it_looks"); } } Pad.SMove = Vector2.zero; Pad.SFreeze = true; continue; } Pad.SFreeze = false; if (S.Drinking) { Pad.SMove = Vector2.zero; if (pics && !pa && S.Water > .12f) { pa = true; yield return Pic("drink"); } continue; }
                Vector3 m = P.Feet + P.Fwd * 11; if (River.I.Depth(m) > .15f && River.I.PoolAt(m) == 2) { Pad.SMove = Vector2.zero; Pad.SEat = true; yield return W(.2f); } else { float a = Steer(N.last + Vector3.up * 2); Pad.SMove = a < 60 ? Vector2.up : Vector2.zero; }
            } Stop(); Say($"water: {S.Water:0.00}, {S.giant.Looks} looks, {S.giant.Charges} charges, {S.D.hits} hits, life {S.D.health:0.00}, {Time.time - t0:0} s");
        }
        IEnumerator WaterT() { if (S.D.step != 3) Set(3); yield return Water0(170, true); Ok("you drink your fill", S.D.step == 4, $"life {S.D.health:0.00}"); Fps("water"); }
        IEnumerator Storm0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0, called = -99; bool pa = false, pb = false; while (Time.time - t0 < time && S.D.step == 4 && !S.Dead && !S.Ending)
            {
                yield return null; if (S.Card != null) { Stop(); continue; } if (Time.time > tl) { tl = Time.time + 8; Say($"  {Time.time - t0:0}: part {S.Part}, lee at {Far(N.lee, P.Feet):0}, breath {S.Breath:0.00}, trees {string.Join(" ", S.Trees.Select(x => x.State))}, life {S.D.health:0.00}"); } var t = S.Trees.FirstOrDefault(x => x.State is Topple.S.Creaks or Topple.S.Falls); if (t && (t.Under(P.Feet, 12) || t.Under(P.Feet + P.Fwd * 9, 12))) { Vector3 w = Side(t.Way); if (Vector3.Dot(Flat(P.Feet - t.At), w) < 0) w = -w; float a = Steer(P.Feet + w * 40, 2); Pad.SMove = new Vector2(Mathf.Clamp(Vector3.Dot(w, Side(P.Fwd)) * 2, -1, 1), Vector3.Dot(w, P.Fwd)); Pad.SRun = true; if (pics && !pa) { pa = true; yield return Pic("tree_falls"); } continue; }
                if (S.Part == 0 && S.Heard < 0 && Time.time - called > 4) { called = Time.time; Pad.SEat = true; yield return W(.2f); continue; } if (S.Part == 1 && Far(N.lee, P.Feet) < 24) { Stop(); if (pics && !pb) { pb = true; yield return Look(S.mate.transform.position + Vector3.up * 6, .7f); yield return Pic("the_other"); } Pad.SUse = true; yield return W(.2f); continue; } yield return To(N.lee + N.leeLook * (S.Part == 0 ? 20 : 12), 8, .5f, true, () => S.Trees.Any(x => x.State is Topple.S.Creaks or Topple.S.Falls && x.Under(P.Feet, 12)));
            } Stop(); Say($"storm: breath {S.Breath:0.00}, {S.D.calls} calls, {S.Trees.Count(x => x.State == Topple.S.Lies)} trees down, {S.D.hits} hits, life {S.D.health:0.00}, {Time.time - t0:0} s");
        }
        IEnumerator StormT() { if (S.D.step != 4) Set(4); yield return Storm0(130, true); Ok("you find the other one", S.Ending, $"life {S.D.health:0.00}"); Fps("storm"); }
        IEnumerator TheEnd() { if (!S.Ending) { Set(4); yield return Storm0(130); } for (int i = 0; i < 8; i++) { yield return W(i == 0 ? 5 : 3.2f); yield return Pic("end"); } yield return Till(() => S.Summary, 40); yield return W(1); yield return Pic("summary"); Ok("ends", S.Summary && Chapters.GorgonDone); }
        /// <summary>Somebody who only eats and never looks up, and somebody who stands in the sun.</summary>
        IEnumerator Clumsy() { S.Ending = S.Summary = false; S.Black = 0; P.Locked = false; P.enabled = true; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(true); Set(1); int l = S.D.lives; float t0 = Time.time; while (!S.Dead && S.D.step == 1 && Time.time - t0 < 150) { if (!S.Eating && Time.time - t0 > 2) Pad.SEat = true; yield return W(.3f); } Say($"clumsy: {(S.Dead ? "lost" : "step " + S.D.step)} after {Time.time - t0:0} s, full {S.Eaten:0.00}, meat {S.Meat:0.00}, life {S.D.health:0.00}"); if (!S.Dead) { Set(2); { Vector3 o = P.Feet; float bs = -1; for (float gx = -300; gx < 200; gx += 12) for (float gz = -150; gz < 100; gz += 12) { var q = new Vector3(gx, 0, gz); if (!L.Free(q, 6) || Far(q, N.last) < 170 || N.Shade(q) > 0) continue; float d = N.crowns.Select((c, i) => Far(N.ShadeAt(i), q) - c.w).Min(); if (d > bs) { bs = d; o = q; } } P.Place(o, Vector3.forward); } t0 = Time.time; yield return Till(() => S.Dead, 90); Say($"in the sun: {(S.Dead ? "lost" : "still there")} after {Time.time - t0:0} s, heat {S.Heat:0.00}"); } int st = S.D.step; Ok("one can lose", S.Dead); yield return W(1); yield return Pic("lost"); yield return Till(() => !S.Dead, 12); yield return W(1); Ok("and only this part starts again", !S.Dead && S.D.step == st && S.D.lives > l && S.D.health > .95f); }
        IEnumerator Whole()
        {
            Time.timeScale = GameArgs.Has("-quick") ? 2 : 1; Set(0); float t0 = Time.time, tp = t0; int was = 0; while (!S.Ending && Time.time - t0 < 2400) { while (S.Dead) yield return null; if (S.D.step != was) { Say($"part {was} took {Time.time - tp:0} s"); was = S.D.step; tp = Time.time; } switch (S.D.step) { case 0: yield return Hunt0(260); break; case 1: yield return Keep0(200); break; case 2: yield return Heat0(200); break; case 3: yield return Water0(170); break; default: yield return Storm0(130); break; } yield return null; }
            Stop(); Ok("the chapter can be played from beginning to end", S.Ending, $"{(Time.time - t0) / 60:0.0} min, {S.D.bites} bites, {S.D.misses} missed, {S.herd.Bolts} times the herd ran, {S.D.hits} hits, {S.D.calls} calls, {S.D.lives} lives"); Fps("whole"); Time.timeScale = 1;
        }
    }
}
