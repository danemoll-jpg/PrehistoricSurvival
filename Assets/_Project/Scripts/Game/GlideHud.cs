using UnityEngine;

namespace Prehistoric
{
    // The glider's screen: the ring where this flight ends, who is after you, cones you smell, how close the ash is.
    public sealed class GlideHud : Paint
    {
        Texture2D ring, cone, glider, claw, wing, leafy, cloud; static readonly Color Gold = new Color(1, .86f, .55f), Red = new Color(1, .36f, .24f), Green = new Color(.75f, .95f, .6f), Warm = new Color(1, .68f, .38f); static Color Blink => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18));
        protected override void Awake()
        {
            base.Awake(); static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1;
            ring = Draw((x, y) => { float r = Mathf.Sqrt(x * x + y * y); return r < .95f && r > .78f || r < .10f ? 1 : 0; }); cone = Draw((x, y) => El(x, y, .5f - y * .18f, .75f, 0, -.05f) && Mathf.Repeat(x * 2.2f + y * 2.6f, 1) > .16f && Mathf.Repeat(-x * 2.2f + y * 2.6f, 1) > .16f ? 1 : 0);
            glider = Draw((x, y) => El(x, y, .2f, .62f, 0, 0) || El(x, y, .17f, .2f, 0, .62f) || Mathf.Abs(x) < .85f && Mathf.Abs(y) < .42f - .18f * (1 - Mathf.Abs(x) / .85f) || Mathf.Abs(x) < .05f && y < -.5f && y > -.97f ? 1 : 0);
            claw = Draw((x, y) => { for (int i = -1; i < 2; i++) { float u = (y + .8f) / 1.6f, c = i * .42f + .25f * u * u; if (u is > 0 and < 1 && Mathf.Abs(x - c + .1f) < .13f * u + .02f) return 1; } return 0; }); wing = Draw((x, y) => { float a = Mathf.Abs(x), m = .25f + .35f * a - .55f * a * a; return a < .97f && y < m && y > m - .34f * (1 - a) - .08f || El(x, y, .1f, .34f, 0, .1f) ? 1 : 0; });
            leafy = Draw((x, y) => El(x, y, .62f, .5f, 0, .32f) || Mathf.Abs(x) < .11f && y < 0 && y > -.92f ? 1 : 0); cloud = Draw((x, y) => El(x, y, .42f, .36f, -.42f, -.12f) || El(x, y, .5f, .5f, .05f, .12f) || El(x, y, .36f, .32f, .55f, -.15f) ? 1 : 0);
        }
        void At(Vector3 at, Color c, Texture2D t, float r, float W, float H, float al = 1) { bool v = Spot(at, W, H, out var p, out float an); Mark(p, an, v, r, c, al, t, (at - View.transform.position).magnitude); }
        void Plate(float x, float y, string s, Color c) { var a = small.alignment; small.alignment = TextAnchor.MiddleCenter; Text(new Rect(x - 300, y, 600, 30), s, small, c); small.alignment = a; }
        void Senses(GlideRules S, Glider P, float W, float H)
        {
            Vector3 e = P.Eye; int st = S.D.step; var L = GlideLand.I; var g = S.Goal; if (st != 1 && g.HasValue && (g.Value - e).magnitude > 14) At(g.Value + Vector3.up * (st == 0 ? 2.5f : 0), Gold, st == 0 ? glider : leafy, 28, W, H, .9f);
            if (st == 1 && S.D.cones < GlideRules.Cones) { float on = Mathf.Clamp01(S.Sense); for (int i = 0; i < L.cones.Length; i++) if (!S.Eaten[i]) { float d = (L.cones[i] - e).magnitude; bool near = g.HasValue && (g.Value - L.cones[i]).sqrMagnitude < .1f; float a = near ? 1 : Mathf.Max(on, d < 45 ? .8f : 0); if (a > .02f) At(L.cones[i] + Vector3.up * 1.2f, Green, cone, near ? 22 : 17, W, H, a); } if (S.guard.Active) At(S.guard.Middle + Vector3.up * 2, S.guard.State == Percher.S.Warn ? Blink : S.guard.Hot ? Warm : Cream, claw, S.guard.State == Percher.S.Warn ? 34 : 24, W, H, S.guard.Hot ? 1 : .8f); }
            if (st == 2 && S.hunter.Active) At(S.hunter.Middle + Vector3.up * 2, S.hunter.State == Percher.S.Warn ? Blink : S.hunter.Far < 45 ? Red : Warm, claw, S.hunter.State == Percher.S.Warn ? 38 : 28, W, H);
            if (st == 3) foreach (var f in S.flyers) if (f.State != Ptero.S.Away) At(f.Middle + Vector3.up * 3, f.State == Ptero.S.Dive ? Blink : f.State == Ptero.S.Aim ? Red : Cream, wing, f.Hot ? 38 : 24, W, H, f.Hot ? 1 : .8f);
            // where you will land
            if (P.RingOn && Spot(P.RingAt, W, H, out var p, out _)) { float d = (P.RingAt - e).magnitude, r = Mathf.Clamp(1500 / Mathf.Max(d, 1), 15, 54); var c = P.RingLow ? Warm : Green; c.a = .9f; Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), new Color(0, 0, 0, .35f), disc); Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), c, ring); if (P.RingLow) Plate(p.x, p.y + r + 4, P.RingAt.y < L.level + 1 && P.RingAt.z < 1000 ? "water" : "ground", Warm); }
        }
        void OnGUI()
        {
            var S = GlideRules.I; var P = Glider.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080, x = W / 2; var full = new Rect(0, 0, W, H);
            if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .7f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, P, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 760, 310), dk, soft); Bar(46, H - 66, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); if (P.Stamina < .98f) Bar(46, H - 124, 270, P.Stamina, new Color(.75f, .68f, .32f), "Breath"); GoalLine(S.Aim(), W - 46, H - 74);
                if (S.D.step == 1) for (int i = 0; i < GlideRules.Cones; i++) Box(new Rect(W - 46 - (GlideRules.Cones - i) * 44, H - 128, 36, 36), i < S.D.cones ? Green : new Color(1, 1, 1, .22f), cone);
                if (S.Ash) { float d = P.transform.position.z - S.Front; Box(new Rect(W - 214, H - 134, 42, 42), d < 50 ? Blink : Cream, cloud); Text(new Rect(W - 164, H - 130, 200, 34), d > 0 ? $"{d / 10:0} m behind" : "here!", small, d < 50 ? Red : Cream); }
                if (S.Prompt != null) Plate(x, H - 250, S.Prompt, Gold);
            }
            if (S.NoteT > 0 && S.Note != null && S.Card == null) { float a = Mathf.Clamp01(S.NoteT); float h = mid.CalcHeight(new GUIContent(S.Note), 1200); Box(new Rect(x - 760, 58, 1520, h + 90), new Color(0, 0, 0, .55f * a), soft); Text(new Rect(x - 600, 96, 1200, h + 6), S.Note, mid, new Color(.96f, .92f, .82f, a)); }
            if (S.Card != null && !S.Paused) { if (!S.Summary && S.Black < .6f) Box(S.Ending ? new Rect(x - 900, H * .74f, 1800, 260) : new Rect(x - 1000, H * .2f - 80, 2000, 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(x - 860, 110, 1720, 860) : S.Ending ? new Rect(x - 800, H * .78f, 1600, 150) : new Rect(x - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) Menu(W, H);
        }
        void Menu(float W, float H)
        {
            float x = W / 2; Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(x - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   climb; in the air it steers too\n{a("Right stick", "Mouse")}   look. In the air you fly where you look\n{a("A", "Space")}   jump. Your skin opens by itself\n{a("Left trigger", "Ctrl")}   in the air: fold your skin and drop\n{a("Right trigger", "Shift")}   run\n{a("Right bumper", "R")}   smell for cones\n \nThe ring shows where you will land. Green is bark, orange is the ground or water.\nYou always land lower than you started. Climb up before the next glide.", mid, Cream); Text(new Rect(x - 700, 850, 1400, 60), GlideRules.I.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(x - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {a("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f));
        }
    }
}
