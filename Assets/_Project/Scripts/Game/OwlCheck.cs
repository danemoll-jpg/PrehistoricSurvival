using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Prehistoric
{
    // -psCheck <dir> -chapter owl: plays the owl's nights through the real controls, takes pictures, writes report.txt and quits. Does nothing otherwise.
    public sealed class OwlCheck : MonoBehaviour
    {
        string dir; readonly StringBuilder rep = new StringBuilder(); int shot, bad, errors, bumps; readonly List<float> ft = new List<float>(); Flier P; OwlRules S; OwlLand N;
        void Awake() { dir = GameArgs.Value("-psCheck"); if (dir == null) { enabled = false; return; } Directory.CreateDirectory(dir); Pad.Scripted = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { if (m.StartsWith("Failed to get first mouse")) return; errors++; if (errors < 9) rep.AppendLine("ERROR " + m + " " + (st.Length > 300 ? st.Substring(0, 300) : st)); } }; StartCoroutine(Go()); }
        void Update() { if (dir != null) ft.Add(Time.unscaledDeltaTime); } void Write(string f) => File.WriteAllText(Path.Combine(dir, f), rep.ToString()); void Say(string s) { rep.AppendLine($"      {Time.time:0} s  {s}"); Write("so-far.txt"); } void Ok(string n, bool b, string x = "") { if (!b) bad++; rep.AppendLine((b ? "ok    " : "FAIL  ") + n + "  " + x); Write("so-far.txt"); }
        void Fps(string n) { if (ft.Count < 20) return; ft.Sort(); rep.AppendLine($"fps   {n}: {ft.Count / ft.Sum():0} average, {1 / ft[(int)(ft.Count * .99f)]:0} in the slowest 1%"); ft.Clear(); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), t.EncodeToJPG(90)); Destroy(t); yield return null; ft.Clear(); }
        static void Stop() { Pad.SMove = Pad.SLook = Vector2.zero; Pad.SRun = Pad.SFreeze = false; } IEnumerator Till(System.Func<bool> f, float s) { for (float t = 0; t < s && !f(); t += Time.deltaTime) yield return null; }
        float Steer(Vector3 to) { Vector3 d = to - P.Eye; float a = Mathf.DeltaAngle(P.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), b = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg - P.Pitch; Pad.SLook = new Vector2(Mathf.Clamp(a * 5, -170, 170), Mathf.Clamp(-b * 5, -120, 120)); return Vector3.Angle(P.Look, d); }
        IEnumerator Look(Vector3 at, float s = 1) { for (float t = 0; t < s; t += Time.deltaTime) { Steer(at); yield return null; } Pad.SLook = Vector2.zero; } bool Sits => P.State == Flier.S.Perched;
        bool Up => !S.Dead && !S.Ending && S.Card == null;
        void Card() { if (S.Card != null && !S.Dead && !S.Ending) Pad.SJump = true; }
        IEnumerator Ready() { float t = 0; while (!Up && !S.Ending && (t += Time.deltaTime) < 20) { Card(); yield return null; } Pad.SJump = false; yield return null; }
        /// <summary>Flies to a perch and lands on it, as a player would: up first if it is higher, then look and press A.</summary>
        IEnumerator FlyTo(int perch, float time, string pic = null)
        {
            Vector3 to = N.perches.p[perch]; float t = 0; bool took = false; int turns = 0; float near = 1e9f, since = 0; while (t < time && !S.Dead && !S.Ending)
            {
                if (S.Card != null) { Card(); yield return null; continue; } t += Time.deltaTime; if (Sits) { if (took && (P.Perch - to).magnitude < 14 || P.PerchIx == perch) break; Steer(to + Vector3.up * 8); if (Steer(to + Vector3.up * 8) < 30 && P.Stamina > .3f) { Pad.SJump = true; took = true; } yield return null; continue; }
                Vector3 d = to + Vector3.up * 4 - P.Eye; float flat = new Vector2(d.x, d.z).magnitude; Vector3 aim = to + Vector3.up * (flat > 60 ? 10 : 3.5f); if (d.y > 8 && flat < d.y * 1.4f) aim = P.Eye + Vector3.ProjectOnPlane(P.Look, Vector3.up).normalized * 30 + Vector3.Cross(Vector3.up, P.Look) * 14 + Vector3.up * 24; float a = Steer(aim); Pad.SRun = (d.y > -4 || flat > 130) && P.Stamina > .1f; Pad.SFreeze = flat < 45 && d.y < -14; if (P.HasPerch && (P.PerchAt - to).magnitude < 9 && P.Target == null) Pad.SJump = true; else if (d.magnitude < near - 1) { near = d.magnitude; since = 0; } else if ((since += Time.deltaTime) > 7) { turns++; since = 0; near = 1e9f; } if (pic != null && t > 2.2f && !Sits) { yield return Pic(pic); pic = null; } yield return null;
            }
            Stop(); Pad.SJump = false; yield return null;
        }
        /// <summary>Listens from a branch until it knows where something is, glides down and strikes.</summary>
        IEnumerator Hunt(float time, System.Action<bool> done, bool pics = false, bool noisy = false)
        {
            float t0 = Time.time; int tries = 0; while (Time.time - t0 < time && !S.Held && Up && S.Hunts)
            {
                if (!Sits) { int k = N.way[6]; yield return FlyTo(k, 45); if (!Sits) continue; } Pad.SFreeze = true; OwlPrey m = null; float t1 = Time.time; bool pa = false; while (Time.time - t1 < 30 && Up)
                { m = S.prey.Where(p => p.Sure > 3 && p.State is OwlPrey.S.Feed or OwlPrey.S.Walk && Clear(p)).OrderBy(p => (p.At - P.Eye).sqrMagnitude).FirstOrDefault(); if (m) break; var h = S.prey.Where(p => p.Open && Time.time - p.Rang < 3 && Clear(p)).OrderBy(p => (p.At - P.Eye).sqrMagnitude).FirstOrDefault(); if (h) { Steer(h.RangAt); if (pics && !pa && Time.time - h.Rang < .5f && h.Heard > .3f) { pa = true; Pad.SLook = Vector2.zero; yield return Pic("listening"); } } else Pad.SLook = new Vector2(26, 0); yield return null; }
                Stop(); if (!m) { Say("    heard nothing it could reach"); yield return null; if (Sits) { Steer(OwlLand.On(N.glades[0])); } continue; } yield return Look(m.At, .7f); tries++; if (!Up) break; Pad.SJump = true; yield return null; yield return null; bool pb = false, struck = false; t1 = Time.time; while (Time.time - t1 < 9 && !S.Held && Up && !Sits) { Steer(m.At + Vector3.up * 1); Pad.SRun = noisy; if (P.Target && !struck && (P.Target.At - P.Eye).magnitude < 62) { if (pics && !pb) { pb = true; yield return Pic("strike_now"); } Pad.SJump = true; struck = true; } if (pics && P.Striking && (m.At - P.Eye).magnitude < 20 && shot < 90) { yield return Pic("feet"); pics = false; } if (m.State is OwlPrey.S.Hidden or OwlPrey.S.Bolt && !P.Striking) break; yield return null; } Stop(); if (!S.Held) Say($"    missed: prey {m.State}, heard by it {S.D.bolted}");
            }
            done(S.Held); Say($"  caught {(bool)S.Held} after {Time.time - t0:0} s and {tries} tries");
        }
        bool Clear(OwlPrey p) => !Physics.Linecast(P.Eye, p.At + Vector3.up * 2.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        void Set(int s, int fed = 0) { S.D.fed = fed; S.D.hop = 0; S.D.raided = false; S.D.health = 1; S.Enter(s, true); }
        IEnumerator Go()
        {
            yield return null; P = Flier.I; S = OwlRules.I; N = OwlLand.I; var b0 = P.Bumped; P.Bumped = s => { bumps++; b0(s); }; rep.AppendLine($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} low={Quality.Low}"); yield return new WaitForSeconds(3);
            foreach (var x in new (string n, System.Func<IEnumerator> f)[] { ("photo", Photo), ("views", Views), ("feet", FeetT), ("fly", FlyT), ("hunt", HuntT), ("raid", RaidT), ("fallen", FallenT), ("rival", RivalT), ("young", YoungT), ("end", TheEnd), ("whole", Whole) }) if (GameArgs.Value("-part") == null ? x.n != "whole" && x.n != "feet" && x.n != "views" && x.n != "photo" : GameArgs.Value("-part").Split(',').Contains(x.n)) { Stop(); yield return Ready(); Say("part " + x.n); yield return x.f(); }
            foreach (var kv in Sfx.Played) rep.Append(kv.Key + " " + kv.Value + ", "); rep.AppendLine(); Ok("no errors", errors == 0, errors + ""); rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); Write("report.txt"); Application.Quit();
        }
        IEnumerator At(Vector3 from, Vector3 to, string n) { P.Held = true; P.cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); P.cam.fieldOfView = 55; yield return new WaitForSeconds(.5f); yield return Pic(n); P.Held = false; }
        IEnumerator Photo()
        {   // the picture for the title page: an owl gliding at the camera over the moonlit wood
            Paint.Off = true; Set(4); yield return new WaitForSeconds(1); S.rival.enabled = false; var b = S.rival.body; b.fold = 0; b.beat = 0; b.Snap(); Daylight.I.hour = 21.2f; Vector3 g = N.glades[0]; g.y = 62; Vector3 d = new Vector3(.25f, -.06f, -1).normalized; b.transform.SetPositionAndRotation(g, Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, 10)); foreach (var (q, n) in new[] { (new Vector3(-9, -2, -15), "photo"), (new Vector3(5, 3, -17), "photo"), (new Vector3(-14, 1, -6), "photo_side"), (new Vector3(3, -7, -13), "photo_under"), (new Vector3(0, 14, 2), "photo_above") }) yield return At(g + q, g + Vector3.up * .5f, n); b.claws = 1; yield return new WaitForSeconds(.6f); yield return At(g + new Vector3(-6, -3, -14), g, "photo_strike"); b.claws = 0; b.beat = 1; yield return new WaitForSeconds(.5f); yield return At(g + new Vector3(-8, 1, -16), g, "photo_beat"); b.beat = 0; b.fold = 1; b.transform.SetPositionAndRotation(N.perches.p[N.way[6]] + Vector3.up * 2.8f, Quaternion.LookRotation(new Vector3(.2f, 0, 1))); yield return new WaitForSeconds(.7f); foreach (var q in new[] { new Vector3(3, 1.5f, 10), new Vector3(10, 1, 2), new Vector3(-4, 2, -9) }) yield return At(b.transform.position + q, b.transform.position, "photo_perched"); S.rival.enabled = true; Paint.Off = false;
        }
        IEnumerator Views()
        {
            yield return Pic("start"); Set(0); yield return new WaitForSeconds(1); yield return Pic("porch"); yield return Look(N.nest + Vector3.up * 3, 2); yield return Pic("nest"); yield return At(N.nest + new Vector3(3, 5, 16), N.nest + Vector3.up * 2, "young_near"); yield return At(new Vector3(160, 190, -160), new Vector3(0, 40, 60), "from_above"); yield return At(new Vector3(-30, 110, 60), OwlLand.On(N.glades[0]), "glade_above"); yield return At(new Vector3(N.glades[0].x, 12, N.glades[0].z), new Vector3(0, 60, 0), "glade_floor"); yield return At(new Vector3(40, 60, -130), new Vector3(120, 0, -205), "pond"); foreach (var h in new[] { 22.5f, 6.4f }) { Daylight.I.hour = h; yield return At(new Vector3(-30, 130, 10), OwlLand.On(N.glades[0]), "hour" + h); } Daylight.I.hour = 20.6f;
            Set(1); yield return new WaitForSeconds(1); yield return Pic("lookout"); { var m = S.prey.First(p => !p.tree && p.Open); yield return At(m.At + new Vector3(5, 3, -5), m.At + Vector3.up, "small_mammal"); m = S.prey.First(p => p.tree); if (m.State == OwlPrey.S.Hidden) m.Out(); yield return At(m.At + new Vector3(6, 3, -6), m.At + Vector3.up, "primate"); } Fps("views");
        }
        /// <summary>Where the own body has to hang so that the feet are seen: a row of pictures.</summary>
        IEnumerator FeetT()
        {
            Set(1); yield return new WaitForSeconds(1); P.enabled = false; var c = P.cam.transform; c.position = new Vector3(N.glades[0].x, 50, N.glades[0].z); var q = Quaternion.Euler(30, 20, 0); c.rotation = q; P.cam.fieldOfView = 82; var b = P.body; b.fold = b.beat = 0; b.Snap(); foreach (float r in new[] { 20f, 55 }) foreach (var o in new[] { new Vector3(0, -3.4f, .7f), new Vector3(0, -3.2f, -1), new Vector3(0, -1.8f, -1), new Vector3(0, -.6f, -1), new Vector3(0, -1.6f, -.2f), new Vector3(0, -.4f, -.2f) }) { b.claws = 1; b.reach = r; b.transform.SetPositionAndRotation(c.position + q * o, q); yield return new WaitForSeconds(.5f); yield return Pic($"feet_{r}_{o.y}_{o.z}"); } P.enabled = true;
        }
        IEnumerator FlyT()
        {
            Set(0); float t0 = Time.time; yield return FlyTo(N.way[6], 60, "flying"); Ok("the first flight lands at the glade", S.D.step == 1, $"{Time.time - t0:0} s, {bumps} bumps"); yield return Pic("lookout"); // to and fro through the wood with the eyes on where it wants to go
            var pick = N.perches; var rnd = new System.Random(4); int ok = 0, n = 10; bumps = 0; float far = 0; t0 = Time.time; for (int i = 0; i < n; i++) { int to; do to = rnd.Next(pick.p.Length); while (pick.p[to].y < 35 || new Vector2(pick.p[to].x, pick.p[to].z).magnitude > 330 || (pick.p[to] - P.Eye).magnitude is < 90 or > 260 || Physics.CheckSphere(pick.p[to] + Vector3.up * 6.5f, 3.6f)); Vector3 a = P.Eye; yield return FlyTo(to, 50); bool good = Sits && (P.Perch - pick.p[to]).magnitude < 15; if (good) ok++; far += (P.Perch - a).magnitude; Say($"  flight {i}: {good}, left {(P.Eye - pick.p[to]).magnitude:0}, {P.State}"); if (!Sits) { Vector3 q = pick.p[to]; P.Place(q, Vector3.up, -q); } }
            Ok("flies to branches all over the wood", ok >= n - 2, $"{ok} of {n}, {bumps} hard bumps, {far / Mathf.Max(1, Time.time - t0):0} units a second"); Ok("rarely hits a tree", bumps <= 3, bumps + ""); Fps("flying");
            // straight on for a long time with the wings beating: it must never get stuck
            P.Place(pick.p[N.way[6]], Vector3.up, Vector3.forward); bumps = 0; yield return null; Pad.SJump = true; yield return null; float still = 0, worst = 0; Vector3 was = P.Eye; for (float t = 0, u = 0; t < 60; t += Time.deltaTime) { Pad.SRun = P.Stamina > .3f; Pad.SLook = new Vector2(22 * Mathf.Sin(t * .4f), (P.Height < 40 ? P.Pitch + 8 : P.Pitch) * 2); if (Sits) Pad.SJump = true; if ((u += Time.deltaTime) > 1) { u = 0; still = (P.Eye - was).magnitude < 8 ? still + 1 : 0; worst = Mathf.Max(worst, still); was = P.Eye; } yield return null; } Stop(); Ok("a blind minute through the wood never gets stuck", worst < 4, $"{bumps} bumps, {worst} s still, life {S.D.health:0.00}"); Fps("blind");
        }
        IEnumerator HuntT()
        {
            Set(1); float t0 = Time.time; bool got = false; yield return Hunt(90, b => got = b, true); Ok("hears, glides and catches", got, $"{Time.time - t0:0} s"); if (!got) yield break; yield return new WaitForSeconds(.6f); yield return Pic("carrying"); yield return new WaitForSeconds(.5f); yield return Pic("carrying"); t0 = Time.time; yield return FlyTo(N.porch, 60); Ok("brings it to the nest", S.D.fed == 1, $"{Time.time - t0:0} s"); yield return Look(N.nest + Vector3.up * 2, 1); yield return Pic("fed"); int b0 = S.D.bolted; yield return FlyTo(N.way[6], 50); yield return Hunt(35, _ => { }, false, true); Ok("beating wings are heard", S.D.bolted > b0, $"{S.D.bolted - b0} ran"); Fps("hunt");
        }
        IEnumerator RaidT()
        {
            Set(3, 1); yield return null; S.raider.Come(); yield return new WaitForSeconds(2); yield return Look(S.raider.At, 1); yield return Pic("raider"); float t0 = Time.time; yield return Raid(75, true); Ok("the Vulpavus can be driven off", S.raider.Hits >= S.raider.Need, $"{Time.time - t0:0} s, {S.D.hits} bites"); yield return Till(() => S.raider.State == OwlRaider.S.Away, 12);
            Set(3, 1); yield return null; S.raider.Come(); t0 = Time.time; yield return Till(() => S.raider.State is OwlRaider.S.Leave or OwlRaider.S.Away, 90); Ok("left alone it takes one meal", S.D.fed == 0, $"after {Time.time - t0:0} s"); S.raider.Go(); S.D.health = 1; Fps("raid");
        }
        /// <summary>Out from the tree, turn, and at it while it climbs.</summary>
        IEnumerator Raid(float time, bool pics = false)
        {
            float t0 = Time.time; bool pa = false; while (Time.time - t0 < time && S.raider.State is not (OwlRaider.S.Away or OwlRaider.S.Leave) && !S.Dead)
            {
                if (S.Card != null) { Card(); yield return null; continue; } Vector3 r = S.raider.At, o = P.Eye - N.trunk; o.y = 0; float d = (r - P.Eye).magnitude; if (Sits) { Vector3 side = S.raider.Head - N.trunk; side.y = 0; Steer(P.Eye + side.normalized * 40); Pad.SJump = true; yield return null; yield return null; continue; }
                bool away = o.magnitude < 34 && !P.Striking || P.Eye.y < r.y - 20; if (away) { Vector3 side = r - N.trunk; side.y = 0; for (float t = 0; t < 1.5f && !S.Dead; t += Time.deltaTime) { Steer(new Vector3(r.x, r.y + 12, r.z) + side.normalized * 75 + Vector3.up * 8); Pad.SRun = true; yield return null; } } float t1 = Time.time; while (Time.time - t1 < 5 && !S.Dead && S.raider.State is not (OwlRaider.S.Away or OwlRaider.S.Leave)) { Steer(S.raider.At); Pad.SRun = P.Eye.y < r.y + 3; if (P.Target == S.raider && S.raider.State == OwlRaider.S.Climb && !P.Striking) { if (pics && !pa) { pa = true; yield return Pic("raider_target"); } Pad.SJump = true; yield return Till(() => P.Striking, .1f); yield return Till(() => !P.Striking, 2); break; } if ((S.raider.At - P.Eye).magnitude < 22 && !P.Striking) break; yield return null; } yield return null;
            }
            Stop();
        }
        IEnumerator Chase(float time, bool pics = false)
        {
            float t0 = Time.time; bool pa = false; while (Time.time - t0 < time && S.rival.Hits < OwlRival.Need && !S.Dead) { if (S.Card != null) { Card(); yield return null; continue; } var r = S.rival; Steer(r.At + Vector3.up * (Sits ? 6 : 1)); if (Sits) { if (Vector3.Angle(P.Look, r.At - P.Eye) < 40 && P.Stamina > .4f) Pad.SJump = true; yield return null; continue; } Pad.SRun = P.Stamina > .08f; if (P.Target == r && !P.Striking) { if (pics && !pa) { pa = true; yield return Pic("rival_target"); } Pad.SJump = true; } yield return null; } Stop();
        }
        /// <summary>Finds the fallen young one by ear, flies to it, and keeps the climber off.</summary>
        IEnumerator Rescue(float time, bool pics = false)
        {
            float t0 = Time.time; bool pa = false, pb = false, pc = false; while (Time.time - t0 < time && S.Lost && !S.Dead)
            {
                if (S.Card != null) { Card(); yield return null; continue; } var y = S.young[0]; if (S.raider.State is OwlRaider.S.Climb or OwlRaider.S.Rear or OwlRaider.S.Slip) { if (pics && !pc) { pc = true; yield return At(y.At + (y.At - N.trunk).normalized * 26 + new Vector3(6, -6, 0), y.At - Vector3.up * 7, "chased"); } yield return Raid(40); continue; }
                if (y.Mode != OwlYoung.M.Fallen) { if (pics && !pb && y.Mode == OwlYoung.M.Climbs && y.Y > 9) { pb = true; yield return At(y.At + new Vector3(9, 2, 12), y.At, "climbs"); } Steer(y.At); Pad.SRun = !Sits && P.Eye.y < 45; if (!Sits && P.HasPerch) Pad.SJump = true; yield return null; continue; }
                if (!S.Known && Sits) { Pad.SFreeze = true; if (Time.time - y.Rang < 2.5f) Steer(y.At); yield return null; if (pics && !pa && P.Listening && Time.time - y.Rang < .5f) { pa = true; yield return Pic("fallen_rings"); } continue; }
                Pad.SFreeze = false; float q = Steer(y.At + Vector3.up * 9); if (Sits) { if (q < 30) Pad.SJump = true; yield return null; continue; } Pad.SRun = P.Eye.y < 14; yield return null;
            }
            Stop();
        }
        IEnumerator FallenT()
        {
            Set(3, 1); yield return null; S.D.raided = true; S.D.saved = false; float t0 = Time.time; yield return Till(() => S.Lost, 12); Ok("one of the young falls out of the nest", S.Lost); yield return Till(() => !S.young[0].Busy, 8); yield return At(S.young[0].At + new Vector3(7, 4, 9), S.young[0].At, "on_the_ground"); yield return Rescue(150, true); Ok("found, guarded, and back in the nest", S.D.saved, $"{Time.time - t0:0} s, {S.raider.Hits} strikes, {S.D.hits} hurts"); yield return Till(() => !S.young[0].Busy, 5); yield return Pic("back");
            Set(3, 1); yield return null; S.D.raided = true; S.D.saved = false; yield return Till(() => S.Lost && !S.young[0].Busy, 16); t0 = Time.time; int slips = 0; bool was = false; while (Time.time - t0 < 170 && !S.D.saved) { var y = S.young[0]; if (y.Mode == OwlYoung.M.Fallen) { if (was) slips++; was = false; y.Climb(); } else if (y.Mode == OwlYoung.M.Climbs) was = true; yield return null; } Ok("without help it takes longer, but it always gets home", S.D.saved && slips > 0, $"{Time.time - t0:0} s, slipped {slips} times"); S.raider.Go(); Fps("fallen");
        }
        IEnumerator RivalT() { Set(4); yield return new WaitForSeconds(1); yield return Look(S.rival.At, 1); yield return Pic("rival"); float t0 = Time.time; yield return Chase(110, true); Ok("the other owl can be driven off", S.rival.Hits >= OwlRival.Need, $"{S.rival.Hits} hits, {Time.time - t0:0} s, {bumps} bumps"); Fps("rival"); }
        IEnumerator Lead(bool pics = false)
        {
            for (int h = S.D.hop; h < 3 && !S.Dead; h++) { int to = N.way[h * 2 + 2]; yield return FlyTo(to, 55); if (!Sits) yield return FlyTo(to, 40); yield return Look(S.young[0].transform.position, 1); yield return Till(() => !S.young[0].Busy, 9); Pad.SSniff = true; yield return new WaitForSeconds(1.1f); if (pics) yield return Pic("young_flies"); yield return Till(() => !S.young[0].Busy, 9); Say($"  hop {h + 1}: {S.D.hop}, at {P.State} {P.PerchIx} of {to}"); }
        }
        IEnumerator YoungT()
        {
            Set(5); float t0 = Time.time; yield return Lead(true); Ok("the young one follows over three branches", S.D.hop == 3, $"{Time.time - t0:0} s"); yield return Till(() => S.D.step == 6, 8); Ok("then it wants to see a catch", S.D.step == 6); bool got = false; yield return Hunt(100, b => got = b); Ok("you show it", got); yield return FlyTo(N.way[6], 60); yield return Till(() => S.young[0].Hunting, 5); yield return Look(S.young[0].transform.position, .8f); yield return Pic("young_hunts"); yield return Till(() => S.Ending, 16); Ok("and it catches its own", S.Ending); Fps("young");
        }
        IEnumerator TheEnd() { if (!S.Ending) { S.SendMessage("Finish"); } yield return new WaitForSeconds(7); yield return Pic("sunrise"); yield return new WaitForSeconds(7); yield return Pic("found"); yield return Till(() => S.Summary, 16); yield return new WaitForSeconds(1); yield return Pic("closing"); Ok("the end page comes", S.Summary); }
        IEnumerator Whole()
        {
            S.D = new OwlRules.Data { seen = true }; S.Enter(0, true); float t0 = Time.time, ts = t0; int last = 0; void Mark() { if (S.D.step != last) { Say($"== step {S.D.step} after {Time.time - ts:0} s, {S.D.caught} caught, {S.D.missed} missed, {S.D.bolted} ran, {S.D.hits} hits, {bumps} bumps, life {S.D.health:0.00}"); last = S.D.step; ts = Time.time; } }
            while (!S.Ending && Time.time - t0 < 1500)
            {
                if (S.Dead || S.Card != null) { yield return Ready(); } Mark(); switch (S.D.step) { case 0: yield return FlyTo(N.way[6], 60); break; case 1: case 2: case 3: if (S.raider.State is OwlRaider.S.Climb or OwlRaider.S.Rear or OwlRaider.S.Slip && !S.Held) { yield return Raid(60); Say($"  raid over, {S.raider.Hits} hits"); } else if (S.Lost) { float q0 = Time.time; yield return Rescue(120); Say($"  rescue {S.D.saved} after {Time.time - q0:0} s"); } else if (S.Held) yield return FlyTo(N.porch, 60); else if (S.D.fed >= S.Want) yield return new WaitForSeconds(1); else yield return Hunt(70, _ => { }); break; case 4: if (S.rival.Hits >= OwlRival.Need) yield return new WaitForSeconds(1); else yield return Chase(100); break; case 5: if (S.D.hop < 3) yield return Lead(); else yield return new WaitForSeconds(1); break; case 6: if (S.Held) yield return FlyTo(N.way[6], 60); else if (!S.Held && !S.young[0].Hunting && S.Hunts && !S.young[0].Busy) yield return Hunt(70, _ => { }); yield return new WaitForSeconds(1); break; } yield return null;
            }
            Ok("the whole chapter", S.Ending, $"{(Time.time - t0) / 60:0.0} minutes, lives {S.D.lives}, {S.D.caught} caught, {S.D.missed} missed, {bumps} bumps"); Fps("whole"); if (S.Ending) yield return TheEnd();
        }
    }
}
