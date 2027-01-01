using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Prehistoric
{
    // -psCheck <dir> -chapter lion: plays the cave lion chapter through the real controls, takes pictures, writes report.txt and quits. Does nothing otherwise.
    public sealed class LionCheck : MonoBehaviour
    {
        string dir; readonly StringBuilder rep = new StringBuilder(); int shot, bad, errors; readonly List<float> ft = new List<float>(); Prowler P; LionRules S; ValleyLand L;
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
            yield return null; P = Prowler.I; S = LionRules.I; L = ValleyLand.I; rep.AppendLine($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} low={Quality.Low}"); yield return W(3);
            foreach (var x in new (string n, System.Func<IEnumerator> f)[] { ("views", Views), ("photo", Photo), ("hunt", HuntT), ("people", PeopleT), ("den", DenT), ("ring", RingT), ("trail", TrailT), ("end", TheEnd), ("clumsy", Clumsy), ("whole", Whole) }) if (GameArgs.Value("-part") == null ? x.n != "whole" && x.n != "views" && x.n != "photo" : GameArgs.Value("-part").Split(',').Contains(x.n)) { Stop(); yield return Till(() => !S.Dead, 15); Say("part " + x.n); yield return x.f(); }
            foreach (var kv in Sfx.Played) rep.Append(kv.Key + " " + kv.Value + ", "); rep.AppendLine(); Ok("no errors", errors == 0, errors + ""); rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); Write("report.txt"); Application.Quit();
        }
        void Set(int step) { S.Card = null; S.Enter(step, true); S.Black = 0; }
        IEnumerator Views()
        {
            yield return Pic("start"); Set(0); yield return W(2); yield return Look(S.cubs[0].At + Vector3.up * 3, 1.2f); yield return Pic("cubs"); yield return Look(S.mate.Head, 1.2f); yield return Pic("sister"); yield return Look(P.Feet + P.Fwd * 14, 1); yield return Pic("down"); P.Place(L.Keep(S.herd.Centre - new Vector3(90, 0, -50), 4), new Vector3(90, 0, -50)); S.mate.Put(L.Keep(P.Feet + new Vector3(-10, 0, -24), 4), 0); yield return W(1); P.Aim(S.herd.Centre + Vector3.up * 8); yield return W(.3f); yield return Pic("horses"); P.Place(L.Keep(S.herd.Centre - new Vector3(38, 0, -20), 4), new Vector3(38, 0, -20)); yield return W(.3f); yield return Pic("horses_near");
            Set(1); yield return W(6); P.Aim(S.men.men[0].f.Eye); yield return W(.3f); yield return Pic("people"); yield return Look(S.Kill + Vector3.up * 2, 1.2f); yield return Pic("kill"); Set(2); P.Place(S.den + S.denLook * 46, -S.denLook); yield return W(1.5f); yield return Pic("snowslide"); foreach (var h in S.heaps) for (int i = 0; i < 2; i++) h.Dig(P.Feet); yield return W(1.2f); yield return Pic("half_dug");
            Set(3); yield return W(1.5f); P.Aim(S.stand + Vector3.up * 14); yield return W(.3f); yield return Pic("ring"); P.Place(L.Keep(S.young.At + S.Side * 52, 4), -S.Side); yield return W(.5f); yield return Pic("ring_near"); yield return W(2); yield return Look(S.guard.Head, 1); yield return Pic("old_mother"); Set(4); yield return W(3); yield return Pic("storm"); P.Place(S.Prints[20].at, S.Prints[26].at - S.Prints[20].at); yield return W(1); yield return Look(P.Feet + P.Fwd * 22, .8f); Pad.SSniff = true; yield return W(.5f); yield return Pic("trail"); P.Place(L.Keep(S.lost - Flat(S.lost - S.stand).normalized * 40, 4), S.lost - S.stand); yield return W(1); P.Aim(S.young.Middle); yield return W(.2f); yield return Pic("young"); P.Place(L.Keep(S.newDen + S.newLook * 50, 4), -S.newLook); Daylight.I.blizzard = 0; yield return W(2); yield return Pic("new_den"); Fps("views");
        }
        IEnumerator Photo()
        {
            Set(0); yield return null; Paint.Off = true; S.enabled = false; P.enabled = false; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(false); var c = P.cam; c.fieldOfView = 38; Vector3 o = ValleyLand.On(S.den + S.denLook * 30), f = S.denLook, r = Vector3.Cross(Vector3.up, f); S.mate.Put(o, Quaternion.LookRotation(f).eulerAngles.y); S.mate.Stay(o, f); for (int i = 0; i < 2; i++) { S.cubs[i].home = o + f * (i == 0 ? 11 : 4) + r * (i == 0 ? 7 : -9); S.cubs[i].roam = 2; S.cubs[i].Put(S.cubs[i].home); } foreach (float hr in new[] { 9f, 15.5f }) { Daylight.I.hour = hr; yield return W(2); foreach (var (x, y, z) in new[] { (22f, 7f, 42f), (-26, 7, 38), (34, 9, 24), (8, 6, 46), (-36, 10, 18), (16, 5, 32) }) { P.transform.position = o + r * x + f * (z + 30); c.transform.position = ValleyLand.On(o + r * x + f * z) + Vector3.up * y; c.transform.LookAt(o + Vector3.up * 9 + f * 5); yield return W(.35f); yield return Pic("photo"); } } Paint.Off = false;
        }
        IEnumerator Grip() { while (S.Gripping && !S.Dead) { Pad.SMove = new Vector2(-S.Tug, 0); yield return null; } Stop(); }
        IEnumerator Hunt0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0; bool pa = false, pb = false, pc = false; while (Time.time - t0 < time && S.D.step == 0 && !S.Dead)
            {
                if (Time.time > tl) { tl = Time.time + 8; Say($"  {Time.time - t0:0}: part {S.Part}, herd {S.herd.State} fear {S.herd.Fear:0.00} at {Far(S.herd.Centre, P.Feet):0}, sister {S.mate.State} {S.mate.There} at {Far(S.mate.At, S.herd.Centre):0}, cubs {S.Cubs:0.00}"); }
                if (S.Gripping) { if (pics && !pc) { pc = true; Pad.SMove = new Vector2(-S.Tug, 0); yield return W(.8f); yield return Pic("hold"); } yield return Grip(); if (pics) { yield return W(.8f); yield return Pic("down"); } continue; }
                if (S.Part == 0) { float d = Far(S.herd.Centre, P.Feet); if (d > 120) { yield return To(S.herd.Centre, 115, 3, d > 190, null, d < 150); continue; } Steer(S.herd.Centre + Vector3.up * 8); Pad.SFreeze = true; if (S.mate.State == Huntmate.S.Follow && S.herd.State != Horses.S.Bolt) Pad.SEat = true; yield return null; }
                else if (S.Part == 1) { Pad.SFreeze = true; Pad.SMove = Vector2.zero; Steer(S.herd.Centre + Vector3.up * 8); if (pics && !pa && S.mate.There) { pa = true; yield return Pic("she_is_there"); } yield return null; }
                else if (S.Part == 2) { var h = S.herd.all.Where(q => !q.Dead && Vector3.Dot(Flat(q.At - P.Feet).normalized, P.Fwd) > .2f).OrderBy(q => Far(q.At, P.Feet)).FirstOrDefault(); if (!h) { Steer(S.herd.Centre); yield return null; continue; } float d = Far(h.At, P.Feet); float a = Steer(h.At + h.transform.forward * Mathf.Min(h.Speed * .2f, 10) + Vector3.up * 7); Pad.SFreeze = d > 50; Pad.SMove = d > 50 ? Vector2.zero : Vector2.up; if (pics && !pb && d < 80) { pb = true; yield return Pic("they_come"); } if (d < 42 && a < 14) { Pad.SJump = true; } yield return null; }
                else { Stop(); yield return null; }
            } Stop(); Say($"hunt: step {S.D.step}, {S.D.drives} drives, {S.D.misses} missed, cubs {S.Cubs:0.00}, life {S.D.health:0.00}, {Time.time - t0:0} s");
        }
        IEnumerator HuntT() { Set(0); yield return Hunt0(250, true); Ok("a horse is down", S.D.step == 1, $"{S.D.drives} drives"); Fps("hunt"); }
        IEnumerator Drive0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0; bool pa = false; while (Time.time - t0 < time && S.D.step == 1 && !S.Dead)
            {
                yield return null; if (Time.time > tl) { tl = Time.time + 6; Say($"  {Time.time - t0:0}: {string.Join(" ", S.men.men.Select(x => x.s + (x.you ? "!" : "") + Far(x.f.At, S.Kill).ToString("0")))}, sister {S.mate.State}, meat {S.Meat:0.00}, life {S.D.health:0.00}"); }
                var m = S.men.men.Where(x => x.s is Takers.S.Come or Takers.S.Cut && Far(x.f.At, S.Kill) < 80).OrderBy(x => Far(x.f.At, P.Feet) + (x.you ? 60 : 0)).FirstOrDefault(); if (m == null) { Stop(); continue; } Vector3 back = -m.f.transform.forward, goal = m.f.At + back * 26; bool behind = Vector3.Angle(m.f.transform.forward, Flat(P.Feet - m.f.At)) > 95; float d = Far(m.f.At, P.Feet); if (behind && d < 42) { Steer(m.f.Eye); Pad.SMove = Vector2.zero; if (pics && !pa) { pa = true; yield return W(.4f); yield return Pic("behind"); } Pad.SEat = true; yield return W(.25f); continue; }
                Vector3 c = Flat(P.Feet - m.f.At), g = Flat(goal - m.f.At); float a = Vector3.SignedAngle(c, g, Vector3.up); Vector3 q = m.f.At + Quaternion.Euler(0, Mathf.Clamp(a, -40, 40), 0) * c.normalized * (behind ? 30 : 58); Vector3 go = L.Round(P.Feet, Flat(q - P.Feet).normalized, 4); float b = Steer(P.Feet + go * 40, 4); Pad.SMove = b < 70 ? Vector2.up : Vector2.zero; Pad.SRun = b < 40 && P.Stamina > .25f;
            } Stop(); Say($"people: meat {S.Meat:0.00}, life {S.D.health:0.00}, {S.D.roars} roars, {S.D.hits} hits, {Time.time - t0:0} s");
        }
        IEnumerator PeopleT() { Set(1); yield return Drive0(150, true); Ok("the people leave", S.D.step == 2, $"meat {S.Meat:0.00}, life {S.D.health:0.00}"); Fps("people"); }
        IEnumerator Den0(float time, bool pics = false)
        {
            float t0 = Time.time, called = -9, logged = -99; bool pa = false, pb = false; while (Time.time - t0 < time && S.D.step == 2 && !S.Dead)
            {
                yield return null; if (Time.time - logged > 8) { logged = Time.time; Say($"  {Time.time - t0:0}: part {S.Part}, air {S.Air:0.00}, digs {S.D.digs}, me {P.Feet.x:0} {P.Feet.z:0}, den {S.den.x:0} {S.den.z:0}, sister {S.mate.At.x:0} {S.mate.At.z:0}, cubs {string.Join(" ", S.cubs.Select(x => x.Lost + " " + x.At.x.ToString("0") + " " + x.At.z.ToString("0")))}, heaps {string.Join(" ", S.heaps.Select(x => x.At.x.ToString("0") + " " + x.At.z.ToString("0") + (x.under ? "!" : "")))}"); } if (S.Part == 0) { yield return To(S.Kill, 15, 6); yield return Look(S.Kill, .5f); Pad.SUse = true; yield return W(.2f); } else if (S.Part == 1) yield return To(S.den, 20, 30, true, () => S.Part != 1);
                else if (S.Part == 2) { if (Time.time - called > 8) { called = Time.time; Pad.SEat = true; yield return W(.6f); if (pics && !pa) { pa = true; yield return Look(S.den, .6f); yield return Pic("they_answer"); } } var h = S.heaps.Where(x => x.under && x.under.Lost).OrderBy(x => Far(x.At, P.Feet)).First(); /* from behind, the rocks of the den are in the way: round to the open side first, as anybody would */ if (S.Near != h && Vector3.Dot(Flat(P.Feet - S.den), S.denLook) < 12) { Vector3 r = Vector3.Cross(Vector3.up, S.denLook); float sd = Mathf.Sign(Vector3.Dot(Flat(P.Feet - S.den), r)); yield return To(S.den + r * (sd * 52) + S.denLook * 14, 12, 8); yield return To(S.den + S.denLook * 46, 12, 8); } if (S.Near != h) yield return To(h.At, 8, 6, false, () => S.Near == h); yield return Look(h.At, .3f); Pad.SUse = true; yield return W(.3f); if (pics && !pb && h.Dug == 2) { pb = true; yield return Pic("dig"); } }
                else if (S.Part == 3) { if (Far(S.cubs[0].At, P.Feet + P.Fwd * 8) > 13) yield return To(S.cubs[0].At, 10, 4); yield return Look(S.cubs[0].At, .2f); if (pics) yield return Pic("found"); Pad.SUse = true; yield return W(.2f); } else { yield return To(S.newDen, 20, 45, true); if (pics) yield return Pic("new_den"); Pad.SUse = true; yield return W(.3f); }
            } Stop(); Say($"den: air {S.Air:0.00}, {S.D.digs} digs, {Time.time - t0:0} s, part {S.Part}, me {P.Feet.x:0} {P.Feet.z:0}");
        }
        IEnumerator DenT() { if (S.D.step != 2) Set(2); yield return Den0(200, true); Ok("both cubs are in the new den", S.D.step == 3, $"air {S.Air:0.00}"); Fps("den"); }
        IEnumerator Ring0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0, shout = -9; bool pa = false; while (Time.time - t0 < time && S.D.step == 3 && !S.Dead)
            {
                yield return null; if (S.Card != null) { Stop(); continue; } if (Time.time > tl) { tl = Time.time + 6; Say($"  {Time.time - t0:0}: nerve {S.Nerve:0.00}, old one {S.guard.State} at {Far(S.guard.At, P.Feet):0} sees {S.guard.Sees(P.Feet, 50)}, sister {S.mate.State} {Far(S.mate.At, S.stand):0}, life {S.D.health:0.00}"); } Vector3 w = S.stand + S.Side * 128; bool danger = S.guard.Hunting && Far(S.guard.At, P.Feet) < 90; if (danger) { Vector3 o = Flat(P.Feet - S.guard.At).normalized; float a = Steer(P.Feet + L.Round(P.Feet, o, 4) * 40, 2); Pad.SMove = a < 80 ? Vector2.up : Vector2.zero; Pad.SRun = true; continue; }
                bool go = S.mate.Loud && !S.guard.Sees(P.Feet, 60) && Time.time - shout > 3; if (S.Nerve <= 0) { Stop(); Steer(S.young.Head); continue; } if (go) { float d = Far(S.young.At, P.Feet); float a = Steer(S.young.At + Vector3.up * 12); if (d < 70 && a < 25) { Pad.SEat = true; shout = Time.time; if (pics && !pa) { pa = true; yield return W(.3f); yield return Pic("roar"); } } else { Pad.SMove = a < 60 ? Vector2.up : Vector2.zero; Pad.SRun = a < 30 && P.Stamina > .2f; } } else if (Far(P.Feet, w) > 16) { Vector3 g = L.Round(P.Feet, Flat(w - P.Feet).normalized, 4); float a = Steer(P.Feet + g * 40, 4); Pad.SRun = Far(S.guard.At, P.Feet) < 90 && P.Stamina > .4f; Pad.SMove = a < 70 ? Vector2.up : Vector2.zero; } else { Stop(); Steer(S.young.At + Vector3.up * 12); }
            } Stop(); Say($"ring: nerve {S.Nerve:0.00}, life {S.D.health:0.00}, {S.D.hits} hits, {Time.time - t0:0} s");
        }
        IEnumerator RingT() { if (S.D.step != 3) Set(3); yield return Ring0(170, true); Ok("the young one runs", S.D.step == 4, $"life {S.D.health:0.00}"); Fps("ring"); }
        IEnumerator Trail0(float time, bool pics = false)
        {
            float t0 = Time.time, tl = 0; bool pa = false, pb = false; while (Time.time - t0 < time && S.D.step == 4 && !S.Dead && !S.Ending)
            {
                yield return null; if (Time.time > tl) { tl = Time.time + 8; Say($"  {Time.time - t0:0}: part {S.Part}, trail {S.Trail:0.00}, young {S.young.State} at {Far(S.young.At, P.Feet):0}, old {S.guard.State} {S.guard.Shown} at {Far(S.guard.At, P.Feet):0}, life {S.D.health:0.00}"); } if (S.Gripping) { if (pics && !pa) { pa = true; Pad.SMove = new Vector2(-S.Tug, 0); yield return W(.8f); yield return Pic("hold_young"); } yield return Grip(); continue; }
                if (S.Part == 0) { int k = 0; float b = 1e9f; for (int i = 0; i < S.Prints.Count; i++) { float d = Far(S.Prints[i].at, P.Feet); if (d < b) { b = d; k = i; } } if (S.Feeling < 0) Pad.SSniff = true; yield return To(S.Prints[Mathf.Min(k + 6, S.Prints.Count - 1)].at, 9, 2, false, () => S.Part > 0); } else if (S.Part == 1) { float d = Far(S.young.At, P.Feet), a = Steer(S.young.At + Vector3.up * 8); Pad.SMove = a < 60 ? Vector2.up : Vector2.zero; Pad.SRun = d > 50; if (d < 40 && a < 15) Pad.SJump = true; }
                else { if (pics && !pb) { pb = true; yield return Look(S.guard.Head, .5f); yield return Pic("the_mother"); } Vector3 o = Flat(P.Feet - S.guard.At).normalized; float a = Steer(P.Feet + L.Round(P.Feet, o, 4) * 40, 2); Pad.SMove = a < 80 ? Vector2.up : Vector2.zero; Pad.SRun = true; }
            } Stop(); Say($"trail: {S.Trail:0.00} left, life {S.D.health:0.00}, {Time.time - t0:0} s");
        }
        IEnumerator TrailT() { if (S.D.step != 4) Set(4); yield return Trail0(150, true); Ok("you are safe again", S.Ending, $"trail {S.Trail:0.00}"); Fps("trail"); }
        IEnumerator TheEnd() { if (!S.Ending) { Set(4); yield return Trail0(150); } yield return W(5); yield return Pic("morning"); yield return W(4); yield return Pic("morning"); for (int i = 0; i < 4; i++) { yield return W(4); yield return Pic("cave"); } yield return Till(() => S.Summary, 40); yield return W(1); yield return Pic("summary"); Ok("ends", S.Summary && Chapters.LionDone); }
        /// <summary>Somebody who only stands there.</summary>
        IEnumerator Clumsy() { S.Ending = S.Summary = false; S.Black = 0; P.Locked = false; P.enabled = true; foreach (var b in new[] { P.body, P.shade }) b.gameObject.SetActive(true); foreach (var k in S.cubs) k.gameObject.SetActive(true); Daylight.I.deep = 0; Set(1); int l = S.D.lives; float t0 = Time.time; yield return Till(() => S.Dead, 150); Say($"clumsy: {(S.Dead ? "lost" : "still there")} after {Time.time - t0:0} s, meat {S.Meat:0.00}"); Ok("one can lose", S.Dead); yield return W(1); yield return Pic("lost"); yield return Till(() => !S.Dead, 12); yield return W(1); Ok("and only this part starts again", !S.Dead && S.D.step == 1 && S.D.lives == l + 1 && S.Meat > .9f); }
        IEnumerator Whole()
        {
            Time.timeScale = GameArgs.Has("-quick") ? 2 : 1; Set(0); float t0 = Time.time, tp = t0; int was = 0; while (!S.Ending && Time.time - t0 < 2400) { while (S.Dead) yield return null; if (S.D.step != was) { Say($"part {was} took {Time.time - tp:0} s"); was = S.D.step; tp = Time.time; } switch (S.D.step) { case 0: yield return Hunt0(250); break; case 1: yield return Drive0(150); break; case 2: yield return Den0(200); break; case 3: yield return Ring0(170); break; default: yield return Trail0(150); break; } yield return null; }
            Stop(); Ok("the chapter can be played from beginning to end", S.Ending, $"{(Time.time - t0) / 60:0.0} min, {S.D.drives} drives, {S.D.misses} missed, {S.D.roars} roars, {S.D.hits} hits, {S.D.lives} lives"); Fps("whole"); Time.timeScale = 1;
        }
    }
}
