using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Prehistoric
{
    // -psCheck <dir>: plays the game through the real controls from the animal's view, takes pictures, writes report.txt and quits. Does nothing otherwise.
    public sealed class Check : MonoBehaviour
    {
        string dir; readonly StringBuilder rep = new StringBuilder(); int shot, bad; float worst; readonly List<float> ft = new List<float>(); Climber P; Survival S; int errors; float lost;
        void Awake() { dir = GameArgs.Value("-psCheck"); if (dir == null) { enabled = false; return; } Directory.CreateDirectory(dir); Pad.Scripted = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { if (m.StartsWith("Failed to get first mouse")) return; /* only because the test desktop has no mouse */ errors++; if (errors < 9) rep.AppendLine("ERROR " + m + " " + (st.Length > 300 ? st.Substring(0, 300) : st)); } }; StartCoroutine(Go()); }
        void Update() { if (dir == null) return; ft.Add(Time.unscaledDeltaTime); if (P && !P.Grounded) lost += Time.deltaTime; }
        void Ok(string n, bool b, string x = "") { if (!b) bad++; rep.AppendLine((b ? "ok    " : "FAIL  ") + n + "  " + x); }
        void Fps(string n) { if (ft.Count < 20) return; ft.Sort(); float sum = 0; foreach (var f in ft) sum += f; rep.AppendLine($"fps   {n}: {ft.Count / sum:0} average, {1 / ft[(int)(ft.Count * .99f)]:0} in the slowest 1%"); ft.Clear(); }
        IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{++shot:00}_{n}.jpg"), t.EncodeToJPG(90)); Destroy(t); yield return null; ft.Clear(); }
        static void Stop() { Pad.SMove = Vector2.zero; Pad.SRun = false; Pad.SLook = Vector2.zero; }
        // turn the head like a stick would, then walk; pitch is held level with the bark unless told
        bool Steer(Vector3 to, float pitch = 8)
        {
            Vector3 f = P.Fwd, u = P.Up, d = Vector3.ProjectOnPlane(to - P.transform.position, u); if (d.sqrMagnitude < .01f) d = f; float a = Vector3.SignedAngle(Vector3.ProjectOnPlane(f, u), d, u); Pad.SLook = new Vector2(Mathf.Clamp(a * 7, -260, 260), Mathf.Clamp((P.Pitch - pitch) * 5, -120, 120)); return Mathf.Abs(a) < 40;
        }
        IEnumerator Walk(Vector3 to, bool run, float near, float time, bool pics = false)
        { float t = 0, tp = 0; while (t < time && (P.transform.position - to).magnitude > near) { bool ok = Steer(to); Pad.SMove = ok ? Vector2.up : Vector2.zero; Pad.SRun = run && ok; t += Time.deltaTime; tp += Time.deltaTime; if (pics && tp > 1.3f) { tp = 0; yield return Pic("run"); } yield return null; } Stop(); reached = (P.transform.position - to).magnitude <= near; }
        bool reached;
        IEnumerator Look(Vector3 at, float s = .6f) { float t = 0; while (t < s) { Vector3 d = at - P.Eye; float pi = Mathf.Asin(Mathf.Clamp(Vector3.Dot(d.normalized, P.cam.transform.up * 0 + P.Up), -1, 1)) * -Mathf.Rad2Deg; Steer(at, pi); t += Time.deltaTime; yield return null; } Stop(); }
        static Vector3 Top(Vector3 p, float up = 6) => Physics.Raycast(p + Vector3.up * up, Vector3.down, out var h, 30, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.point : p;
        IEnumerator Take(int want, float time)
        {   // the nearest food, through the real prompt and button
            float t = 0; while (t < time && S.Mouth.Count < want) { Vector3 best = Vector3.zero; float bd = 1e9f; foreach (Transform c in transform) { if (!c.gameObject.activeSelf || c.name.StartsWith("Loop") || !c.GetComponentInChildren<MeshRenderer>() || W.InDen(c.position) || tried.Contains(c)) continue; float d = (c.position - P.transform.position).magnitude; if (Mathf.Abs(c.position.y - P.transform.position.y) > 12) d += 100; if (d < bd) { bd = d; best = c.position; last = c; } } if (bd > 60) yield break; int had = S.Mouth.Count; yield return Walk(best, false, 1.7f, 9); yield return Look(best, .5f); if (S.Prompt != null && had == 0) yield return Pic("food"); Pad.SUse = true; yield return null; yield return null; Pad.SUse = false; if (S.Mouth.Count == had) tried.Add(last); t += 5; }
        }
        Transform last; readonly HashSet<Transform> tried = new HashSet<Transform>(); WorldInfo W;
        static readonly Vector3[] Limb = { new Vector3(.3f, 119, 8), new Vector3(.8f, 119, 18), new Vector3(3.5f, 120, 30), new Vector3(4, 120, 42), new Vector3(12, 120, 55), new Vector3(28, 121, 67), new Vector3(42, 120, 78) };

        IEnumerator Go()
        {
            yield return null; P = Climber.I; S = Survival.I; W = WorldInfo.I; Daylight.I.running = false; Daylight.I.hour = 7.4f; S.thief.Hold(1e6f); S.bird.Hold(1e6f); rep.AppendLine($"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} low={Quality.Low}");
            yield return new WaitForSeconds(3.5f); foreach (var x in new (string n, System.Func<IEnumerator> f)[] { ("walk", Walking), ("leap", Leaping), ("trunk", Trunk), ("ground", Hunter), ("giants", Giants), ("snake", Serpent), ("smell", Smell), ("bird", Swoop), ("thief", Raid), ("alone", Alone), ("sky", Skies), ("photos", Photos) }) if (GameArgs.Value("-part") == null || GameArgs.Value("-part").Contains(x.n)) yield return x.f();
            foreach (var kv in Sfx.Played) rep.Append(kv.Key + " " + kv.Value + ", "); rep.AppendLine();
            Ok("no errors", errors == 0, errors + ""); rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); File.WriteAllText(Path.Combine(dir, "report.txt"), rep.ToString()); Application.Quit();
        }
        IEnumerator Walking()
        {
            float t; yield return Pic("start"); yield return new WaitForSeconds(2); Fps("hollow"); yield return Look(new Vector3(-2.5f, 119.2f, -4.5f), 1); yield return Pic("family"); yield return Look(new Vector3(3.3f, 118.3f, 2.6f), 1); yield return Pic("floor");
            lost = 0; foreach (var p in new[] { Limb[0], Limb[1], Limb[2] }) { yield return Walk(Top(p), false, 1.6f, 9); Ok("walk to " + p, reached, $"at {P.transform.position:0.0}"); yield return Pic("walk"); } Fps("walking out"); Ok("feet stay on the bark", lost < .4f, $"{lost:0.00} s in the air");
            yield return Look(P.Eye + new Vector3(-20, -30, 40), .8f); yield return Pic("down"); yield return Look(new Vector3(0, 121, 9), 1.2f); yield return Pic("home"); yield return Take(2, 40); Ok("take food on the home limb", S.Mouth.Count > 0, S.Mouth.Count + " in the cheeks");
            for (int i = 2; i < 7; i++) { yield return Walk(Top(Limb[i]), true, 2, 6, i == 3 || i == 5); } Ok("run to the end of the right limb", reached, $"at {P.transform.position:0.0}"); Fps("running");
        }
        IEnumerator Leaping()
        {
            P.Place(Top(Limb[6]), new Vector3(1, 0, 1)); Vector3 g = Top(new Vector3(58, 114, 91)); yield return Look(g + Vector3.up * 4, .8f); yield return Pic("gap"); Pad.SMove = Vector2.up; Pad.SRun = true; yield return new WaitForSeconds(.12f); Pad.SJump = true; yield return new WaitForSeconds(.3f); yield return Pic("leap"); float t = 0; while (!P.Grounded && t < 5) { t += Time.deltaTime; yield return null; } Stop(); Ok("leap to the ginkgo", P.transform.position.y > 80, $"at {P.transform.position:0.0} life {S.D.health:0.00}"); yield return Pic("landed");
            if (P.transform.position.y < 80) P.Place(g, new Vector3(1, 0, 1)); yield return Take(4, 45); Ok("fill the cheeks in the ginkgo", S.Mouth.Count >= 3, S.Mouth.Count + ""); yield return Pic("ginkgo");
            // home with it
            P.Place(Top(new Vector3(3.5f, 120, 34)), Vector3.back); foreach (int i in new[] { 1, 0 }) yield return Walk(Top(Limb[i]), true, 2, 8); yield return Walk(new Vector3(1.5f, 118.6f, 1), false, 1.5f, 6); Ok("home", S.Safe, $"at {P.transform.position:0.0}"); yield return Look(new Vector3(3.3f, 118.3f, 2.6f)); int st = S.D.stored; Pad.SUse = true; yield return null; yield return null; Ok("put it in the store", S.D.stored > st, $"{st} > {S.D.stored}"); while (S.D.stored < 9) S.TestStore(9); yield return new WaitForSeconds(.5f); yield return Pic("store"); float fd = S.D.food; S.D.food = .4f; Pad.SEat = true; yield return new WaitForSeconds(.5f); yield return Pic("eating"); yield return new WaitForSeconds(.6f); Ok("eat", S.D.food > .5f, $"{S.D.food:0.00}");
        }
        IEnumerator Trunk()
        {
            // three starts on the outside of the home tree, head first to the ground; the slowest one counts
            float t; int k = 0; foreach (var from in new[] { new Vector3(9.5f, 112, 3), new Vector3(-9.5f, 112, 3), new Vector3(8, 112, 6) })
            {
                P.Place(from, new Vector3(-1, 0, 0)); { Vector3 c = new Vector3(0, from.y, 0); if (Physics.Raycast(c + (from - c).normalized * 30, (c - from).normalized, out var h, 30, ~(1 << 2))) P.transform.position = h.point + h.normal * .3f; } t = 0; float tr = 0; var sb = new StringBuilder(); ft.Clear();
                while (t < 12) { Vector3 to = P.transform.position + Vector3.down * 10; Steer(to, 12); Pad.SMove = Vector2.up; Pad.SRun = t > 1; t += Time.deltaTime; if ((tr += Time.deltaTime) > 1) { tr = 0; sb.Append($"{P.transform.position:0} {P.Ground}{(P.Grounded ? "" : " AIR")} up {P.Up:0.0} | "); } if (k == 0 && Mathf.Abs(t - 3) < Time.deltaTime * .6f) yield return Pic("trunk"); if (P.transform.position.y < 12) break; yield return null; }
                Stop(); Ok($"climb down the trunk {++k}", P.transform.position.y < 14, $"height {P.transform.position.y:0} in {t:0.0} s, life {S.D.health:0.00}"); if (P.transform.position.y >= 14) rep.AppendLine("      " + sb); S.D.health = 1;
            }
            Fps("climbing down");
        }
        IEnumerator Hunter()
        {
            float t; P.Place(Top(new Vector3(20, 6, 66), 20), new Vector3(.6f, 0, -.7f)); S.D.health = 1; yield return Look(new Vector3(30, 6, 44), .8f); yield return Pic("ground"); var R = S.raptor; R.transform.position = Top(new Vector3(-28, 6, 78), 20); float hp = S.D.health; bool chase = false; t = 0; int n = 0; float close = 999; while (t < 16 && S.D.health >= hp) { Vector3 e = R.transform.position + Vector3.up * 6; Steer(e, -Mathf.Asin((e - P.Eye).normalized.y) * Mathf.Rad2Deg); Pad.SMove = R.State == Raptor.S.Chase || R.State == Raptor.S.Strike ? Vector2.zero : new Vector2(0, .5f); chase |= R.State == Raptor.S.Chase; float dd = (e - P.Eye).magnitude; close = Mathf.Min(close, dd); if (n == 0 && dd < 44) { n++; yield return Pic("raptor_far"); } if (n == 1 && dd < 20) { n++; yield return Pic("raptor_near"); } if (n == 2 && dd < 10) { n++; yield return Pic("raptor_close"); } t += Time.deltaTime; yield return null; } Stop();
            Ok("the hunter sees you and runs", chase, $"closest {close:0}"); Ok("the hunter bites", S.D.health < hp, $"life {S.D.health:0.00}"); yield return Pic("bitten"); Fps("hunter"); S.D.health = 1;
            P.Place(Top(new Vector3(38, 3, 40), 0), new Vector3(1, 0, -.5f)); yield return new WaitForSeconds(1.5f); Ok("the log hides you", W.InLog(P.transform.position), $"at {P.transform.position:0.0}"); yield return Look(P.Eye + new Vector3(-10, 0, 6), 1); yield return Pic("in_the_log"); hp = S.D.health; yield return new WaitForSeconds(5); Ok("safe in the log", S.D.health >= hp - .01f); R.Restart();
        }
        IEnumerator Giants()
        {
            foreach (var gi in new[] { S.rex, S.trike, S.herd[0] }) { P.Place(Top(new Vector3(38, 95, 160)), new Vector3(0, 0, 1)); if (gi.Walking) rep.AppendLine($"note  {gi.name} was already walking by itself, x {gi.body.transform.position.x:0}"); gi.Hide(); gi.Go(330); yield return new WaitForSeconds(3); yield return Look(gi.body.transform.position + Vector3.up * 40, .8f); yield return Pic(gi.name.Replace(' ', '_')); P.Place(Top(new Vector3(20, 6, 205), 20), new Vector3(0, 0, 1)); yield return Look(gi.body.transform.position + Vector3.up * 40, 1); yield return Pic(gi.name.Replace(' ', '_') + "_ground"); Fps(gi.name); Ok(gi.name + " walks", gi.Walking); gi.Hide(); }
        }
        IEnumerator Serpent()
        {
            float t; int n; { var k = W.snakeTrack; P.Place(k[k.Length - 4], k[k.Length - 14] - k[k.Length - 4]); S.D.health = 1; t = 0; bool warn = false, hit = false; n = 0; while (t < 40 && !hit) { Vector3 h = S.snake.Head; Steer(h, 10); Pad.SMove = (h - P.Eye).magnitude > 8 ? new Vector2(0, .5f) : Vector2.zero; warn |= S.snake.State == "warn"; if (S.snake.State == "warn" && n == 0) { n = 1; yield return Look(S.snake.Head, .8f); yield return Pic("snake"); } hit = S.D.health < .9f; t += Time.deltaTime; yield return null; } Stop(); Ok("the snake warns", warn); Ok("the snake strikes", hit); yield return Pic("snake_after"); Fps("snake"); }
        }
        IEnumerator Smell()
        {   // the home marker in sight and behind you, food nearby, and a long sniff
            P.Place(Top(Limb[2]), Vector3.forward); yield return new WaitForSeconds(7); yield return Pic("smell"); Pad.SSniff = true; yield return new WaitForSeconds(.9f); Ok("sniff", S.Sniffing > 0); yield return Pic("sniff"); yield return Look(W.den + new Vector3(0, 3, 8), 1.4f); yield return Pic("home_seen"); P.Place(Top(new Vector3(60, 6, 120), 20), new Vector3(.4f, 0, 1)); yield return new WaitForSeconds(1); yield return Pic("home_ground"); Fps("smell");
        }
        IEnumerator Alone()
        {   // the visitors come by their own clocks, not only when the check calls them
            S.D.health = 1; S.TestStore(9); P.Place(Top(Limb[3]), Vector3.forward); S.thief.Gone(); S.thief.Hold(1); float t = 0; while (!S.thief.Here && t < 3) { t += Time.deltaTime; yield return null; } bool again = S.thief.Here; Daylight.I.day++; t = 0; while (!S.thief.Here && t < 6) { t += Time.deltaTime; yield return null; } Ok("the thief comes once a day by itself", !again && S.thief.Here); S.thief.Gone(); S.thief.Hold(1e6f); Daylight.I.day--;
            S.bird.Hold(1); t = 0; while (!S.bird.Coming && t < 40) { t += Time.deltaTime; yield return null; } Ok("the bird comes by itself", S.bird.Coming, $"after {t:0} s"); while (S.bird.Coming) yield return null; S.bird.Hold(1e6f); S.D.health = 1;
        }
        IEnumerator Swoop()
        {   // once standing in the open, once holding still, once the way in is blocked
            var B = S.bird; S.D.health = 1; int came = 0; foreach (int i in new[] { 3, 4, 5, 2 }) { P.Place(Top(Limb[i]), Vector3.forward); yield return null; if (B.Come()) { came = i; break; } } Ok("the bird finds a way in", came > 0, "limb point " + came); if (came == 0) yield break; float hp = S.D.health; float t = 0; int n = 0; ft.Clear();
            while (B.Coming && t < 12) { float d = (B.transform.position - P.Eye).magnitude; if (B.Result == "") { Vector3 e = B.transform.position; Steer(e, -Mathf.Asin((e - P.Eye).normalized.y) * Mathf.Rad2Deg); } else Pad.SLook = Vector2.zero; if (n == 0 && d < 75) { n++; yield return Pic("bird_far"); } if (n == 1 && d < 24) { n++; yield return Pic("bird_near"); } if (n == 2 && d < 11) { n++; yield return Pic("bird_strike"); } t += Time.deltaTime; yield return null; } Stop(); Ok("the bird catches you in the open", B.Result == "hit" && S.D.health < hp, $"{B.Result}, life {S.D.health:0.00}"); Fps("bird");
            yield return new WaitForSeconds(1.5f); S.D.health = 1; P.Place(Top(Limb[came]), Vector3.forward); yield return null; bool c2 = false; for (int i = 0; i < 8 && !c2; i++) c2 = B.Come(); Pad.SFreeze = true; t = 0; while (B.Coming && t < 12) { t += Time.deltaTime; yield return null; } Pad.SFreeze = false; Ok("holding still, it loses you", c2 && B.Result == "lost you" && S.D.health > .99f, $"{B.Result}, life {S.D.health:0.00}");
        }
        IEnumerator Raid()
        {
            var T = S.thief; S.D.health = 1; S.Mouth.Clear(); S.TestStore(9); P.Place(Top(new Vector3(3.5f, 120, 31)), Vector3.back); T.Come(); float t = 0; int n = 0; float far = 0; Vector3 was = T.transform.position; while (T.State != Thief.S.Raid && t < 45) { Vector3 e = T.Head; Steer(e, -Mathf.Asin((e - P.Eye).normalized.y) * Mathf.Rad2Deg); far = Mathf.Max(far, (T.transform.position - was).magnitude); was = T.transform.position; if (n == 0 && T.transform.position.y > 111) { n++; yield return Pic("thief_climbs"); } if (n == 1 && T.State == Thief.S.Turn) { n++; yield return Pic("thief_limb"); } t += Time.deltaTime; yield return null; } Stop(); Ok("the thief climbs to the hollow", T.State == Thief.S.Raid, $"{t:0} s, at {T.transform.position:0.0}, biggest step {far:0.00}");
            yield return new WaitForSeconds(1); yield return Pic("thief_raid_outside"); P.Place(W.den + new Vector3(0, .3f, -3), Vector3.forward); yield return new WaitForSeconds(4); yield return Look(T.Head, .6f); yield return Pic("thief_raid_inside"); Ok("it eats from the store", S.D.stored < 9, $"{S.D.stored} left"); Fps("thief"); t = 0; while (!T.CanBite && t < 6) { Steer(T.Head); Pad.SMove = Vector2.up; t += Time.deltaTime; yield return null; } Stop(); yield return Pic("thief_nose"); Pad.SUse = true; yield return null; yield return null; Pad.SUse = false; Ok("bite its nose and it runs", T.State == Thief.S.Back || T.State == Thief.S.Down, T.State + $", life {S.D.health:0.00}"); int st = S.D.stored; yield return new WaitForSeconds(4); Ok("the rest is safe", S.D.stored == st, st + ""); T.Gone(); T.Hold(1e6f); S.D.health = 1;
        }
        IEnumerator Skies()
        {
            S.D.health = 1; P.Place(Top(Limb[2]), Vector3.forward); Daylight.I.hour = 10; S.TestRain(); yield return new WaitForSeconds(15); yield return Look(P.Eye + new Vector3(4, -1, 20), .6f); yield return Pic("rain"); Fps("rain"); S.TestRain(false); Daylight.I.rain = 0; Daylight.I.hour = 13; yield return new WaitForSeconds(1); yield return Pic("noon"); Daylight.I.hour = 18.9f; yield return new WaitForSeconds(1); yield return Pic("dusk"); Daylight.I.hour = 22; yield return new WaitForSeconds(1); yield return Pic("night");
            P.Place(W.den + new Vector3(-1.6f, .3f, 1), new Vector3(-.4f, 0, -1)); yield return new WaitForSeconds(1.2f); yield return Pic("den_night"); int day = S.D.day; S.Mouth.Clear(); yield return null; yield return null; Pad.SUse = true; yield return new WaitForSeconds(5.5f); Ok("sleep to the next day", S.D.day == day + 1, $"day {S.D.day}, store {S.D.stored}, food {S.D.food:0.00}"); yield return Pic("new_day");
            S.D.health = .01f; S.Hurt(1, "Test.", Vector3.up); yield return new WaitForSeconds(9); Ok("a new life after death", !S.Dead && S.D.health > .9f && S.Safe);
        }
        IEnumerator Photos()
        {   // portraits from a free camera: how the animals really stand and look
            P.enabled = false; P.transform.position = new Vector3(0, 300, 0); foreach (var r in FindObjectsByType<Paws>()) r.gameObject.SetActive(false); var c = P.cam.transform; Daylight.I.hour = 9.5f; P.cam.fieldOfView = 40;
            IEnumerator Shot(string n, Vector3 at, Vector3 off) { c.position = at + off; c.LookAt(at); for (int i = 0; i < 25; i++) { c.position = at + off; c.LookAt(at); yield return null; } yield return Pic(n); }
            var k = FindAnyObjectByType<Kin>(); yield return Shot("kin", k.transform.position + Vector3.up * .6f, new Vector3(2.6f, 1.1f, 3)); var kb = k.gameObject; kb.transform.SetPositionAndRotation(Top(new Vector3(4, 121, 40)), Quaternion.Euler(0, 60, 0)); yield return new WaitForSeconds(1.2f); yield return Shot("mammal_side", kb.transform.position + Vector3.up * .55f, new Vector3(3, 1.2f, -3.4f)); yield return Shot("mammal_front", kb.transform.position + Vector3.up * .55f, new Vector3(3.6f, .8f, 1));
            var R = S.raptor; R.enabled = false; R.transform.SetPositionAndRotation(Top(new Vector3(20, 6, 80), 20), Quaternion.Euler(0, 90, 0)); R.body.speed = 0; R.body.lookAt = null; yield return new WaitForSeconds(.8f); yield return Shot("raptor_side", R.transform.position + Vector3.up * 5.5f, new Vector3(-3, 1, -26)); yield return Shot("raptor_front", R.transform.position + Vector3.up * 5.5f, new Vector3(22, 0, -8)); R.body.lookAt = R.transform.position + new Vector3(14, 0, 0); for (float q = 0; q < .5f; q += .02f) { R.body.lunge = Mathf.Sin(q * Mathf.PI); yield return null; } yield return Shot("raptor_lunge", R.transform.position + Vector3.up * 5, new Vector3(10, 0, -20));
            foreach (var g in new[] { S.rex, S.trike, S.herd[0] }) { g.Go(430); yield return new WaitForSeconds(1.5f); var b = g.body; yield return Foot(g.name, b, "foot"); for (int i = 0; i < 40; i++) { c.position = b.transform.position + new Vector3(20, 14, -150); c.LookAt(b.transform.position + Vector3.up * 26); yield return null; } yield return Pic(g.name.Replace(' ', '_')); g.Hide(); }
            R.gameObject.SetActive(false); var T = S.thief; T.enabled = false; T.body.enabled = true; foreach (var q in T.GetComponentsInChildren<Renderer>(true)) q.enabled = true; T.transform.SetPositionAndRotation(Top(new Vector3(20, 6, 80), 20), Quaternion.Euler(0, 90, 0)); T.body.lookAt = null; T.body.speed = 0; yield return new WaitForSeconds(.6f); yield return Shot("thief_side", T.transform.position + Vector3.up * 1.7f, new Vector3(-1, 2, -13)); yield return Shot("thief_front", T.transform.position + Vector3.up * 1.7f, new Vector3(11, .6f, -5));
            var B = S.bird; P.transform.position = Top(Limb[4]); for (int i = 0; i < 40; i++) if (B.Come(110)) break; for (int k2 = 0; k2 < 5; k2++) { float till = Time.time + (k2 == 0 ? .6f : .5f); while (Time.time < till && B.Coming) { c.position = B.transform.position + B.transform.right * 9 + B.transform.forward * 5 + Vector3.up * 2; c.LookAt(B.transform.position); yield return null; } yield return Pic("bird_" + k2); }
            yield return Shot("snake_side", S.snake.Head, new Vector3(7, 6, -6)); yield return Shot("snake_top", S.snake.Head + new Vector3(0, 0, 0), new Vector3(-3, 16, 3));
        }
        IEnumerator Foot(string n, Animal b, string bone) { float lo = 999, hi = -999; for (int i = 0; i < 60; i++) { yield return new WaitForEndOfFrame(); foreach (var s in new[] { ".L", ".R" }) { var f = b.Bone(bone + s); if (!f) continue; float y = f.position.y - Top(f.position, 20).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } } rep.AppendLine($"feet  {n}: {lo:0.0} to {hi:0.0} above the ground"); }
        void OnApplicationQuit() { if (dir != null) File.WriteAllText(Path.Combine(dir, "report.txt"), rep.ToString()); }
    }
}
