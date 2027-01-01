using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Prehistoric
{
    // -psCheck <dir> -chapter giant: plays the Basilosaurus chapter through the real controls, takes pictures, writes report.txt and quits. Does nothing otherwise.
    public sealed class GiantCheck : MonoBehaviour
    {
        string dir; readonly StringBuilder rep = new StringBuilder(); int shot, bad, errors; readonly List<float> ft = new List<float>(); Fluke P; GiantRules S; River V; SeaLand L; bool air;
        void Awake() { dir = GameArgs.Value("-psCheck"); if (dir == null) { enabled = false; return; } Directory.CreateDirectory(dir); Pad.Scripted = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { if (m.StartsWith("Failed to get first mouse")) return; errors++; if (errors < 9) rep.AppendLine("ERROR " + m + " " + (st.Length > 400 ? st.Substring(0, 400) : st)); } }; StartCoroutine(Go()); }
        void Update() { if (dir != null) ft.Add(Time.unscaledDeltaTime); } void Flush() => File.WriteAllText(Path.Combine(dir, "so-far.txt"), rep.ToString());
        void Say(string s) { rep.AppendLine($"      {Time.time:0} s  {s}"); Flush(); } void Ok(string n, bool b, string x = "") { if (!b) bad++; rep.AppendLine((b ? "ok    " : "FAIL  ") + n + "  " + x); Flush(); }
        void Fps(string n) { if (ft.Count < 20) return; ft.Sort(); rep.AppendLine($"fps   {n}: {ft.Count / ft.Sum():0} average, {1 / ft[(int)(ft.Count * .99f)]:0} in the slowest 1%"); ft.Clear(); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), t.EncodeToJPG(90)); Destroy(t); yield return null; ft.Clear(); }
        static void Stop() { Pad.SMove = Vector2.zero; Pad.SRun = false; Pad.SLook = Vector2.zero; Pad.SFreeze = false; } IEnumerator Till(System.Func<bool> f, float s) { for (float t = 0; t < s && !f(); t += Time.deltaTime) yield return null; }
        IEnumerator Ready() { Stop(); yield return Till(() => { if (S.Card != null && !S.Dead) Pad.SJump = true; return S.Card == null && !S.Dead; }, 14); Pad.SJump = false; yield return null; }
        float Steer(Vector3 to) { Vector3 d = to - P.Eye; float a = Vector3.SignedAngle(P.Fwd, new Vector3(d.x, 0, d.z), Vector3.up), want = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; Pad.SLook = new Vector2(Mathf.Clamp(a * 4, -175, 175), Mathf.Clamp((P.Pitch - want) * 4, -150, 150)); return Mathf.Max(Mathf.Abs(a), Mathf.Abs(P.Pitch - want)); }
        float Swim(Vector3 to, bool run = false, float gait = 1) { if (S.Air < .25f) air = true; if (S.Air > .95f) air = false; Vector3 d = to - P.Eye; if (air) { Vector3 f = d; f.y = 0; Steer(P.Eye + f.normalized * 60 + Vector3.up * (P.Under ? 50 : 0)); Pad.SMove = Vector2.up; Pad.SRun = false; return 180; } Vector3 g = L.Round(P.transform.position, d.normalized, 14, 12); float a = Steer(P.Eye + g * 60); Pad.SMove = Vector2.up * (a > 100 ? .5f : gait); Pad.SRun = run && P.Stamina > .1f && a < 60; Pad.SFreeze = false; return a; }
        IEnumerator To(System.Func<Vector3> at, float near, float time, System.Func<bool> until = null, bool run = false) { Vector3 was = P.Eye; float st = 0; for (float t = 0; t < time; t += Time.deltaTime) { if ((at() - P.Eye).magnitude < near || S.Dead || until != null && until()) break; Swim(at(), run); if ((st += Time.deltaTime) > 5) { if ((P.Eye - was).magnitude < 15) Say($"stuck at {P.Eye:0}, going to {at():0}"); was = P.Eye; st = 0; } yield return null; } Stop(); }
        void Set(int s) { S.D.health = 1; S.Enter(s, true); S.Card = null; S.Breathe(); P.Stamina = 1; }
        IEnumerator At(Vector3 p, Vector3 look, string n, float s = .8f) { P.Place(p, look - p); P.Aim(look); yield return new WaitForSeconds(s); yield return Pic(n); }
        IEnumerator Free(Vector3 p, Vector3 look, string n) { P.enabled = false; var sn = P.body.GetComponent<WhaleSnout>(); sn.enabled = false; bool o = Paint.Off; Paint.Off = true; var c = P.cam.transform; c.position = p; c.rotation = Quaternion.LookRotation(look - p); yield return null; c.position = p; c.rotation = Quaternion.LookRotation(look - p); yield return Pic(n); Paint.Off = o; P.enabled = sn.enabled = true; }

        IEnumerator Go()
        {
            yield return null; P = Fluke.I; S = GiantRules.I; V = River.I; L = SeaLand.I; rep.AppendLine($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} low={Quality.Low}"); yield return new WaitForSeconds(3); var part = GameArgs.Value("-part");
            foreach (var x in new (string n, System.Func<IEnumerator> f)[] { ("views", Views), ("photo", Photo), ("start", StartT), ("fish", FishT), ("hunt", HuntT), ("rival", RivalT), ("lagoon", LagoonT), ("end", TheEnd), ("whole", Whole) }) if (part == null ? x.n is not ("whole" or "views" or "photo") : part.Split(',').Contains(x.n)) yield return x.f();
            foreach (var kv in Sfx.Played) rep.Append(kv.Key + " " + kv.Value + ", "); rep.AppendLine(); Ok("no errors", errors == 0, errors + ""); rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); File.WriteAllText(Path.Combine(dir, "report.txt"), rep.ToString()); Application.Quit();
        }
        IEnumerator Views()
        {
            yield return Pic("card"); yield return Ready(); yield return new WaitForSeconds(1); yield return Pic("start"); Pad.SMove = Vector2.up; yield return new WaitForSeconds(2); yield return Pic("swimming"); P.Gape = true; yield return new WaitForSeconds(.6f); yield return Pic("jaws_open"); P.Gape = false; Stop(); Set(1); yield return new WaitForSeconds(1); var f = S.Near(); yield return At(f.transform.position + new Vector3(-34, 6, -34), f.transform.position, "fish", .25f); yield return Free(f.transform.position + f.transform.right * 22 + Vector3.up * 2, f.transform.position, "fish_side");
            yield return At(S.calf.Middle + S.calf.transform.right * 40, S.calf.Middle, "calf", .1f); Set(3); yield return new WaitForSeconds(.5f); var y = S.pod.young; yield return At(y.Middle + new Vector3(20, -75, -50), y.Middle, "from_below", .3f); yield return At(y.Middle + y.transform.right * 50, y.Middle, "young_side", .2f); Set(4); yield return new WaitForSeconds(.5f); var r = S.rival; P.Place(r.Middle + r.transform.right * 110 + r.Dir * 30, -r.transform.right); P.Aim(r.Middle); yield return new WaitForSeconds(.2f); yield return Pic("stranger"); Fps("views");
            Set(0); P.enabled = true; yield return new WaitForSeconds(.5f); Vector3 e = P.Eye; yield return Free(e + P.transform.right * 90 + P.Fwd * 30, e - P.Fwd * 50, "self_side"); yield return Free(e + P.Fwd * 50 + Vector3.right * 30 + Vector3.up * 6, e - P.Fwd * 10, "self_front");
        }
        /// <summary>For the chapter page: you and your calf, seen from outside.</summary>
        IEnumerator Photo()
        {
            yield return Ready(); Set(0); Paint.Off = true; P.Place(P.transform.position - Vector3.up * 14, new Vector3(1, 0, .15f)); Pad.SMove = Vector2.up; yield return new WaitForSeconds(3.5f); for (int i = 0; i < 8; i++) { Vector3 e = P.Eye, f = P.Fwd, r = Vector3.Cross(Vector3.up, f); float s = i < 4 ? 1 : -1; Vector3 p = e + f * (18 + 9 * (i % 4)) + r * s * (58 + 8 * (i % 2)) + Vector3.down * (6 - (i % 4) * 5); yield return Free(p, e - f * 16 + Vector3.down * 2, "photo"); yield return new WaitForSeconds(.8f); } Stop(); Paint.Off = false;
        }
        IEnumerator StartT()
        {
            Ok("the sea was baked", V.Bed(0, 1500) < -50, $"{V.Bed(0, 1500):0}"); yield return Ready(); Set(0); // how wide are its turns?
            Pad.SMove = Vector2.up; yield return new WaitForSeconds(3); Vector3 f = P.Fwd; float t0 = Time.time; Pad.SLook = new Vector2(175, 0); yield return Till(() => Vector3.Angle(f, P.Fwd) > 90, 9); Say($"a quarter turn cruising {Time.time - t0:0.0} s"); Pad.SLook = Vector2.zero; yield return new WaitForSeconds(1.5f); Pad.SRun = true; yield return new WaitForSeconds(1.5f); f = P.Fwd; t0 = Time.time; Pad.SLook = new Vector2(175, 0); yield return Till(() => Vector3.Angle(f, P.Fwd) > 90, 9); Say($"at speed {P.Speed:0}: {Time.time - t0:0.0} s"); Stop(); Set(0); t0 = Time.time; yield return To(() => S.Goal ?? P.Eye, 20, 60, () => S.D.step == 1); Ok("finds the rocks", S.D.step == 1, $"{Time.time - t0:0} s");
        }
        IEnumerator Fish(float time, bool pics = false) { float t0 = Time.time; bool p1 = false; while (S.D.step == 1 && S.D.fish < GiantRules.Meals && Time.time - t0 < time) { var f = S.Near(); Vector3 q = f.transform.position; float d = (q - P.Mouth).magnitude; float a = Steer(q); if (d > 110 || air) Swim(q); else { Pad.SRun = false; Pad.SMove = Vector2.up; Pad.SFreeze = d < 60 && P.Speed < 34; if (pics && !p1 && d < 50 && a < 20) { p1 = true; yield return Pic("fish_near"); } if (d < 38 && a < 16 && P.Strike <= 0) { Pad.SJump = true; yield return null; } } yield return null; } Stop(); }
        IEnumerator FishT() { yield return Ready(); S.D.fish = 0; Set(1); float t0 = Time.time; yield return Fish(150, true); Ok("catches three big fish", S.D.fish >= 3, $"{Time.time - t0:0} s"); yield return Pic("eaten"); yield return Till(() => S.D.step == 2, 6); yield return Milk(true); Ok("gives milk", S.D.step == 3); Fps("fish"); }
        IEnumerator Milk(bool pic = false) { bool p = false; for (float t = 0; t < 40 && S.D.step == 2; t += Time.deltaTime) { Swim(P.Eye + P.Fwd * 60); Pad.SFreeze = true; if (pic && !p && S.Milk > .5f) { p = true; yield return Pic("milk"); } yield return null; } Stop(); }
        /// <summary>Down under them, then up at the one that lags behind.</summary>
        IEnumerator Hunt(float time, bool pics = false)
        {
            float t0 = Time.time, tell = 0; bool p1 = false, up = false; Pad.SSniff = true; while (S.D.step == 3 && !S.Held && Time.time - t0 < time && !S.Dead)
            {
                if (S.Card != null) { yield return Ready(); continue; } var pod = S.pod; var y = pod.young; Vector3 q = y.Middle; float flat = Vector3.ProjectOnPlane(q - P.Eye, Vector3.up).magnitude, d = (q - P.Mouth).magnitude; if (Time.time > tell) { tell = Time.time + 6; Say($"  hunt: {pod.State} alert {pod.Alert:0.00}, {d:0} away, {P.Eye.y - q.y:0} over it, air {S.Air:0.0}"); }
                if (pod.State == GiantPod.S.Flee || air && d > 90) { Swim(q + Vector3.down * 80); up = false; yield return null; continue; } if (!up) { Vector3 under = new Vector3(q.x, Mathf.Max(V.Bed(q.x, q.z) + 14, q.y - 75), q.z) + y.Way * 2; Swim(under, false); if (flat < 55) up = true; } else { float a = Steer(q + y.Way * .4f); Pad.SMove = Vector2.up; Pad.SRun = a < 25; if (pics && !p1 && d < 60 && a < 25) { p1 = true; yield return Pic("from_the_dark"); } if (d < 42 && a < 15 && P.Strike <= 0 && P.Stamina > .1f) { Pad.SJump = true; yield return null; } if (flat > 120) up = false; } yield return null;
            }
            Stop();
        }
        IEnumerator Carry(bool pics = false) { float t0 = Time.time; bool p = false; Vector3 f = P.Eye - S.pod.Middle; f.y = 0; while (S.Held && Time.time - t0 < 40 && !S.Dead) { Vector3 to = P.Eye + (S.Rock - P.Eye).normalized * 80 + Vector3.down * 20; if (S.pod.Dash) to = P.Eye + Vector3.Cross(Vector3.up, S.pod.Ram.Dir) * 60 + Vector3.down * 40; Swim(to, true); if (pics && !p && S.pod.Ram) { p = true; Steer(S.pod.Ram.Middle); yield return Pic("ram"); } yield return null; } Stop(); }
        IEnumerator HuntT() { yield return Ready(); Set(3); S.D.tries = 0; float t0 = Time.time; yield return Hunt(200, true); Ok("catches the young one from below", S.Held, $"{Time.time - t0:0} s, they fled {S.pod.Fled} times"); yield return new WaitForSeconds(.3f); yield return Pic("caught"); yield return Carry(true); Ok("carries it away", S.D.step == 4, $"life {S.D.health:0.00}, {S.pod.Rams} rams, {S.pod.Dodged} missed"); Fps("hunt");
            Set(3); int f0 = S.pod.Fled; yield return Till(() => { Swim(S.pod.Middle, true); return S.pod.Fled > f0 || S.Held; }, 40); Ok("coming openly they flee", S.pod.Fled > f0); yield return Pic("they_flee"); Stop(); }
        /// <summary>Waits for his run, swims aside, turns and bites.</summary>
        IEnumerator Fight(float time, bool pics = false)
        {
            float t0 = Time.time, tell = 0; bool p1 = false, p2 = false; var r = S.rival; while (S.D.step == 4 && r.State is not (GiantRival.S.Gone or GiantRival.S.Leave) && Time.time - t0 < time && !S.Dead)
            {
                if (S.Card != null) { yield return Ready(); continue; } if (Time.time > tell) { tell = Time.time + 4; Say($"  fight: {r.State} {(r.Middle - P.Eye).magnitude:0} away, his calf {(r.Middle - S.calf.Middle).magnitude:0}, bites {r.Bites}, struck {r.Struck}, missed {r.Missed}, life {S.D.health:0.00}"); } Vector3 d = r.Middle - P.Eye;
                if (r.State == GiantRival.S.Come) Swim(r.Middle, d.magnitude > 200); else if (r.State is GiantRival.S.Wind) { Swim(P.Eye + Vector3.Cross(Vector3.up, d).normalized * 80); if (pics && !p1 && r.Since > 1) { p1 = true; P.Aim(r.HeadAt); yield return Pic("he_winds_up"); } } else if (r.State == GiantRival.S.Run) Swim(P.Eye + Vector3.Cross(Vector3.up, r.Dir).normalized * (Vector3.Dot(Vector3.Cross(Vector3.up, r.Dir), P.Fwd) > 0 ? 80 : -80), true); else { float a = Swim(r.Middle, d.magnitude > 60); if (r.Off(P.Mouth) < 40 && Vector3.Angle(P.Look, r.Middle - P.Eye) < 40 && P.Strike <= 0) { if (pics && !p2) { p2 = true; yield return Pic("his_side"); } Pad.SJump = true; yield return null; } } yield return null;
            }
            Stop();
        }
        IEnumerator RivalT() { yield return Ready(); Set(4); yield return null; float t0 = Time.time; yield return Fight(150, true); Ok("the stranger can be driven off", S.rival.Bites >= GiantRival.Need, $"{Time.time - t0:0} s, {S.rival.Struck} bites taken, {S.rival.Missed} dodged, calf bitten {S.rival.AtCalf}"); yield return To(() => S.calf.Middle, 60, 60, () => S.D.step == 5); yield return Till(() => S.D.step == 5, 6); Ok("back to the calf", S.D.step == 5); Fps("rival"); Set(4); t0 = Time.time; yield return Till(() => S.Dead, 170); Ok("doing nothing loses", S.Dead, $"after {Time.time - t0:0} s, {S.Card}"); yield return Pic("lost"); yield return Ready(); Ok("and it begins again", S.D.step == 4 && S.D.health > .9f); }
        IEnumerator Lagoon(bool pics = false)
        {
            float t0 = Time.time, tell = 0; bool p1 = false, p2 = false; while (S.D.step == 5 && Time.time - t0 < 260 && !S.Dead)
            {
                if (S.Card != null) { yield return Ready(); continue; } if (Time.time > tell) { tell = Time.time + 10; Say($"  lagoon: at {P.Eye:0}, found {S.Found}, level {V.level:0.0}, family {S.pod.State}, calf {(S.calf.Middle - P.Eye).magnitude:0} away, life {S.D.health:0.00}"); } if (pics && !p1 && S.Found) { p1 = true; P.Aim(S.calf.Middle); yield return Pic("found"); } if (pics && !p2 && S.pod.Ram) { p2 = true; P.Aim(S.pod.Ram.HeadAt); yield return Pic("they_stand_up"); } Vector3 g = S.Goal ?? P.Eye; if (S.Found && P.Eye.z < SeaLand.Ridge - 90 && P.Eye.x < 60) g = new Vector3(200, -35, 760); if (S.pod.Dash) g = P.Eye + (g - P.Eye).normalized * 40 + Vector3.Cross(Vector3.up, S.pod.Ram.Dir) * 50; Swim(g, S.Found && (S.calf.Middle - P.Eye).magnitude < 90 && S.pod.State == GiantPod.S.Guard || !S.Found && P.Stamina > .5f); yield return null;
            }
            Stop();
        }
        IEnumerator LagoonT() { yield return Ready(); Set(5); yield return new WaitForSeconds(1); yield return Pic("channel"); float t0 = Time.time; yield return Lagoon(true); Ok("fetches the calf out", S.D.step == 6, $"{Time.time - t0:0} s, {S.pod.Rams} rams, {S.pod.Dodged} missed, life {S.D.health:0.00}"); Fps("lagoon"); }
        IEnumerator TheEnd()
        {
            yield return Ready(); if (S.D.step != 6) Set(6); if (!S.Ending) { float t0 = Time.time; yield return To(() => S.Goal.Value, 30, 120, () => P.Eye.z > SeaLand.Edge + 330, true); yield return Till(() => { Steer(P.Eye + P.Fwd * 60 + Vector3.up * (P.Under ? 50 : 0)); Pad.SMove = Vector2.up; return S.calf.Flying || S.Ending; }, 60); yield return new WaitForSeconds(.5f); yield return Pic("calf_leaps"); Stop(); yield return Till(() => S.Ending, 20); Ok("the last swim ends", S.Ending, $"{Time.time - t0:0} s"); }
            yield return new WaitForSeconds(6); yield return Pic("years"); yield return Till(() => S.bones.activeSelf, 20); float t1 = Time.time; foreach (float s in new[] { 4f, 8, 13, 17, 20, 23, 26, 30, 35 }) { yield return Till(() => Time.time - t1 > s, 10); yield return Pic("valley"); } Fps("valley"); yield return Till(() => S.Summary, 20); yield return new WaitForSeconds(2); yield return Pic("closing"); Ok("the end page comes", S.Summary);
        }
        IEnumerator Whole()
        {
            yield return Ready(); S.D = new GiantRules.Data { seen = true }; S.Enter(0, true); float t0 = Time.time, ts = t0; int last = 0; while (!S.Ending && Time.time - t0 < 1500)
            {
                if (S.Dead || S.Card != null) yield return Ready(); if (S.D.step != last) { Say($"== step {S.D.step} after {Time.time - ts:0} s, {S.D.hits} hits, lives {S.D.lives}, life {S.D.health:0.00}"); last = S.D.step; ts = Time.time; }
                switch (S.D.step) { case 0: yield return To(() => S.Goal ?? P.Eye, 20, 60, () => S.D.step != 0); break; case 1: if (S.D.fish < GiantRules.Meals) yield return Fish(100); else yield return new WaitForSeconds(1); break; case 2: yield return Milk(); break; case 3: if (S.Held) yield return Carry(); else yield return Hunt(150); break; case 4: if (S.rival.Bites >= GiantRival.Need) yield return To(() => S.calf.Middle, 50, 40, () => S.D.step != 4); else yield return Fight(120); break; case 5: yield return Lagoon(); break; case 6: yield return To(() => S.Goal.Value, 30, 120, () => P.Eye.z > SeaLand.Edge + 330 || S.Ending, true); yield return Till(() => { Steer(P.Eye + P.Fwd * 60 + Vector3.up * (P.Under ? 50 : 0)); Pad.SMove = Vector2.up; return S.Ending; }, 40); Stop(); break; } yield return null;
            }
            Ok("the whole chapter", S.Ending, $"{(Time.time - t0) / 60:0.0} minutes, lives {S.D.lives}, {S.D.hits} hits, {S.D.dodged} dodged, family fled {S.D.tries} times"); Fps("whole"); if (S.Ending) yield return TheEnd();
        }
    }
}
