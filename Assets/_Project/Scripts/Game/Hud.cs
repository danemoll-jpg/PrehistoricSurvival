using System.Collections.Generic;
using UnityEngine;

namespace Prehistoric
{
    // Quiet screen: food and wounds bottom left, what is in the cheeks, one prompt, one line of news. Nothing else over the picture.
    public sealed class Hud : MonoBehaviour
    {
        public Texture2D[] icons; Texture2D w, vig, disc, soft, home, arrow; GUIStyle big, mid, small, card; float show = 1;
        void Awake()
        { w = Texture2D.whiteTexture; vig = new Texture2D(128, 128, TextureFormat.RGBA32, false); disc = new Texture2D(64, 64, TextureFormat.RGBA32, false); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64f; vig.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (d - .45f) / .8f))); } vig.Apply(); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31 - new Vector2(x - 31.5f, y - 31.5f).magnitude))); disc.Apply();
            Texture2D Draw(System.Func<float, float, float> f) { var t = new Texture2D(96, 96, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++) { float a = 0; for (int q = 0; q < 4; q++) a += Mathf.Clamp01(f((x + .25f + q % 2 * .5f) / 48 - 1, (y + .25f + q / 2 * .5f) / 48 - 1)); t.SetPixel(x, y, new Color(1, 1, 1, a / 4)); } t.Apply(); return t; }
            soft = Draw((x, y) => { float d = x * x + y * y; return d > 1 ? 0 : (1 - d) * (1 - d); }); arrow = Draw((x, y) => x > -.7f && Mathf.Abs(y) < (.8f - x) * .55f ? 1 : 0);
            // a trunk with a round hole in it: home
            home = Draw((x, y) => { float half = .34f + Mathf.Max(0, -y - .35f) * .55f; bool trunk = Mathf.Abs(x) < half && Mathf.Abs(y) < .86f, limb = y > .28f && y < .5f && x > .2f && x < .85f, hole = x * x / .045f + (y + .02f) * (y + .02f) / .09f < 1; return (trunk || limb) && !hole ? 1 : 0; }); }
        // where a place is on the screen; when it is out of sight, the spot on the edge nearest to it and which way it lies
        static bool Spot(Vector3 at, float W, float H, out Vector2 p, out float ang)
        {
            var c = Climber.I.cam; Vector3 q = c.transform.InverseTransformPoint(at); float t = Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad), x = q.x / (t * c.aspect), y = q.y / t; float z = Mathf.Max(Mathf.Abs(q.z), .01f); bool seen = q.z > .1f && Mathf.Abs(x / z) < .9f && Mathf.Abs(y / z) < .84f; Vector2 d = new Vector2(x, y) / z;
            if (!seen) { if (q.z < 0) d.y = Mathf.Min(d.y, -.2f) - .4f; float m = Mathf.Max(Mathf.Abs(d.x) / .9f, Mathf.Abs(d.y) / (d.y < 0 ? .62f : .84f)); d /= Mathf.Max(m, 1e-4f); } p = new Vector2((d.x + 1) * .5f * W, (1 - d.y) * .5f * H); ang = Mathf.Atan2(-d.y * H, d.x * W) * Mathf.Rad2Deg; return seen;
        }
        void Point(Vector2 p, float ang, float far, float size, Color c) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, ang), Vector3.one); Box(new Rect(far, -size / 2, size, size), c, arrow); GUI.matrix = m; }
        readonly List<(float d, Food k, Vector3 p)> smelt = new List<(float, Food, Vector3)>();
        readonly List<Vector2> drawn = new List<Vector2>();
        void Senses(Survival S, float W, float H, Color cream)
        {
            if (S.Dead || S.Asleep) return; Vector3 e = Climber.I.Eye; Vector2 p; float an; bool sniff = S.Sniffing > 0; float range = sniff ? 190 : 55, show = sniff ? Mathf.Clamp01(S.Sniffing) * Mathf.Clamp01((6 - S.Sniffing) * 3) : 1; smelt.Clear(); if (!S.Safe || sniff) for (int i = 0; i < S.Bits; i++) if (S.BitAt(i, out var k, out var at)) { float d = (at - e).magnitude; if (d < range && d > 3.2f) smelt.Add((d, k, at)); }
            drawn.Clear(); smelt.Sort((a, b) => a.d.CompareTo(b.d)); bool any = false; int n = 0; foreach (var (d, k, at) in smelt)
            {
                if (n >= (sniff ? 9 : 6)) break; bool seen = Spot(at, W, H, out p, out an); if (!seen) continue; any = true; bool crowded = false; foreach (var o in drawn) crowded |= Mathf.Abs(o.x - p.x) < 74 && Mathf.Abs(o.y - p.y) < 66; if (sniff && crowded) continue; drawn.Add(p); n++; float near = 1 - d / range; Color c = Survival.KeepsWell(k) ? new Color(1, .84f, .42f) : new Color(1, .55f, .36f); float pulse = .85f + .15f * Mathf.Sin(Time.time * 2.4f + n);
                float z = Mathf.Lerp(22, 46, near); c.a = Mathf.Lerp(.4f, .95f, near) * pulse; Box(new Rect(p.x - z, p.y - z, z * 2, z * 2), c, soft); if (sniff) { Box(new Rect(p.x - 27, p.y - 27, 54, 54), new Color(0, 0, 0, .42f * show), disc); if (icons != null && icons[(int)k]) Box(new Rect(p.x - 22, p.y - 22, 44, 44), new Color(1, 1, 1, show), icons[(int)k]); small.alignment = TextAnchor.MiddleCenter; Text(new Rect(p.x - 60, p.y + 25, 120, 28), Metres(d), small, new Color(cream.r, cream.g, cream.b, show * .9f)); small.alignment = TextAnchor.MiddleLeft; }
            }
            if (!any && smelt.Count > 0) { Spot(smelt[0].p, W, H, out p, out an); Color c = new Color(1, .84f, .42f, .7f * show); Box(new Rect(p.x - 15, p.y - 15, 30, 30), c, soft); Point(p, an, 12, 20, c); }
            if (S.Safe) return; bool wants = S.Mouth.Count >= Survival.Cheeks || Daylight.I.hour > 18 || Daylight.I.Night || S.thief && S.thief.Here; float beat = wants ? .5f + .5f * Mathf.Sin(Time.time * 4) : 0; Vector3 door = WorldInfo.I.den + new Vector3(.3f, 2.6f, 8.6f); float dh = (door - e).magnitude; bool vis = Spot(door, W, H, out p, out an); float r = 38 + beat * 5, al = Mathf.Lerp(.88f, 1, beat) * (vis ? Mathf.Clamp01((dh - 5) / 8) : 1); if (al <= 0) return;
            Color hc = Color.Lerp(cream, new Color(1, .78f, .35f), beat); hc.a = al; Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), new Color(0, 0, 0, .62f * al), disc); Box(new Rect(p.x - r * .68f, p.y - r * .68f, r * 1.36f, r * 1.36f), hc, home); if (!vis) Point(p, an, r + 3, 30, hc); small.alignment = TextAnchor.MiddleCenter; bool below = !vis && an > 25 && an < 155; Text(new Rect(p.x - 60, below ? p.y - r - 28 : p.y + r - 1, 120, 28), Metres(dh), small, hc); small.alignment = TextAnchor.MiddleLeft;
        }
        static string Metres(float units) => units < 100 ? $"{units / 10:0.0} m" : $"{units / 10:0} m";
        void Box(Rect r, Color c, Texture2D t = null) { GUI.color = c; GUI.DrawTexture(r, t ? t : w); GUI.color = Color.white; }
        void Text(Rect r, string s, GUIStyle g, Color c) { var o = r; o.x += 1.5f; o.y += 1.5f; g.normal.textColor = new Color(0, 0, 0, c.a * .75f); GUI.Label(o, s, g); g.normal.textColor = c; GUI.Label(r, s, g); }
        void OnGUI()
        {
            var S = Survival.I; if (!S || Event.current.type != EventType.Repaint) return; float k = Screen.height / 1080f; if (small == null) { var f = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "DejaVu Serif", "Arial" }, 32); GUIStyle M(int z, TextAnchor a) => new GUIStyle { font = f, fontSize = z, alignment = a, wordWrap = true }; big = M(40, TextAnchor.MiddleCenter); mid = M(30, TextAnchor.MiddleCenter); small = M(24, TextAnchor.MiddleLeft); card = M(36, TextAnchor.MiddleCenter); }
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 1080; Color cream = new Color(.96f, .92f, .82f);
            if (S.HurtT > 0) Box(new Rect(0, 0, W, H), new Color(.55f, .02f, 0, S.HurtT * .75f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0) Box(new Rect(0, 0, W, H), new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); var rp = S.raptor; if (rp && rp.Alert > .25f) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, rp.Alert * .55f), vig); if (S.bird && S.bird.Fear > .05f) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, S.bird.Fear * .5f), vig); if (Climber.I.Frozen) Box(new Rect(0, 0, W, H), new Color(0, .02f, 0, .45f), vig);
            if (S.Black > 0) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, S.Black));
            if (S.Black < .5f)
            {
                Senses(S, W, H, cream); Bar(46, H - 66, 270, S.D.food, S.Hungry ? new Color(.95f, .45f, .2f) : new Color(.86f, .68f, .30f), "Food"); Bar(46, H - 112, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); if (Climber.I.Stamina < .98f) { Box(new Rect(46, H - 40, 270, 5), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 270 * Climber.I.Stamina, 5), new Color(.75f, .85f, .7f, .85f)); }
                for (int i = 0; i < Survival.Cheeks; i++) { var r = new Rect(350 + i * 62, H - 96, 54, 54); Box(r, i < S.Mouth.Count ? new Color(.80f, .74f, .60f, .55f) : new Color(0, 0, 0, .34f), disc); if (i < S.Mouth.Count && icons != null && icons[(int)S.Mouth[i]]) { r = new Rect(r.x + 5, r.y + 5, 44, 44); GUI.DrawTexture(r, icons[(int)S.Mouth[i]]); } }
                float hr = Daylight.I.hour; string tm = hr < 5.6f || hr > 19.9f ? "Night" : hr < 9 ? "Morning" : hr < 15 ? "Day" : hr < 18 ? "Afternoon" : "Dusk"; var rs = new Rect(W - 420, H - 118, 374, 34); small.alignment = TextAnchor.MiddleRight; Text(rs, $"Day {S.D.day}   {tm}", small, cream); rs.y += 38; Text(rs, $"Store {S.D.stored} of {S.Need}", small, S.D.stored >= S.Need ? new Color(.75f, .9f, .6f) : cream); small.alignment = TextAnchor.MiddleLeft;
                if (S.Prompt != null) Text(new Rect(W / 2 - 500, H - 230, 1000, 44), S.Prompt, mid, cream); if (S.NoteT > 0) Text(new Rect(W / 2 - 600, 96, 1200, 50), S.Note, mid, new Color(cream.r, cream.g, cream.b, Mathf.Clamp01(S.NoteT)));
            }
            if (S.Card != null) Text(new Rect(W / 2 - 700, H * .26f, 1400, 240), S.Card, card, cream);
            if (S.Paused) { Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .72f)); string a(string p, string q) => Pad.N(p, q); Text(new Rect(W / 2 - 500, 190, 1000, 60), "PREHISTORIC SURVIVAL", big, cream); Text(new Rect(W / 2 - 600, 300, 1200, 430), $"{a("Left stick", "W A S D")}   walk and climb any bark\n{a("Right trigger", "Shift")}   run\n{a("A", "Space")}   jump, far when you run\n{a("Left trigger or B", "Ctrl")}   freeze: very hard to notice\n{a("X", "E")}   take, store, sleep\n{a("Y", "Q")}   eat\n{a("Right bumper", "R")}   sniff out food, near and far", mid, cream); Text(new Rect(W / 2 - 600, 770, 1200, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and quit", mid, new Color(.8f, .78f, .7f)); }
        }
        void Bar(float x, float y, float wd, float v, Color c, string n) { Box(new Rect(x, y, wd, 16), new Color(0, 0, 0, .45f)); Box(new Rect(x + 2, y + 2, (wd - 4) * Mathf.Clamp01(v), 12), c); Text(new Rect(x, y - 27, 200, 26), n, small, new Color(.96f, .92f, .82f, .9f)); }
    }
}
