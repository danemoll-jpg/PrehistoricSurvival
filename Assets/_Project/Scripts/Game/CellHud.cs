using UnityEngine;

namespace Prehistoric
{
    // The first chapter's screen: life, how much more you must eat, soft lights where the food is, the red one, the hunter.
    public sealed class CellHud : Paint
    {
        Texture2D two; protected override void Awake() { base.Awake(); two = Draw((x, y) => { bool C(float a) => (x - a) * (x - a) + y * y < .20f; return C(-.42f) || C(.42f) ? 1 : 0; }); }
        void OnGUI()
        {
            var S = CellRules.I; var P = Floater.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); var hn = S.hunter;
            if (S.HurtT > 0) Box(full, new Color(.45f, .10f, .12f, S.HurtT * .7f), vig); if (S.Fear > .1f) Box(full, new Color(.02f, .01f, .02f, S.Fear * .55f), vig); if (P.Held) Box(full, new Color(.35f, .12f, .20f, .45f + .15f * Mathf.Sin(Time.time * 9)), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Vector2 p; float an; if (!S.Scene && !S.Dead)
                {
                    foreach (var b in S.bugs.all) { if (b.inT >= 0 || !b.t.gameObject.activeSelf) continue; float d = (b.pos - P.Eye).magnitude; if (b.kind == 2) { bool v = Spot(b.pos, W, H, out p, out an); Color c = new Color(1, .45f, .22f, .55f + .25f * Mathf.Sin(Time.time * 4)); if (v) Box(new Rect(p.x - 40, p.y - 40, 80, 80), c, soft); continue; } if (d > 34 || d < 3 || !Spot(b.pos, W, H, out p, out _)) continue; float n = 1 - d / 34, z = Mathf.Lerp(8, 26, n); Box(new Rect(p.x - z, p.y - z, z * 2, z * 2), new Color(.95f, 1, .60f, Mathf.Lerp(.10f, .34f, n)), soft); }
                    // out of sight: the nearest red one, or the nearest cloud of food when nothing is close
                    if (S.Seeking) { var r = S.bugs.Nearest(P.Eye, 2); if (r != null) { bool v = Spot(r.pos, W, H, out p, out an); if (!v) Point(p, an, 14, 34, new Color(1, .5f, .25f)); } } else if (!S.Ready) { var r = S.bugs.Nearest(P.Eye); if (r != null && !Spot(r.pos, W, H, out p, out an)) Point(p, an, 14, 24, new Color(.9f, 1, .6f, .55f)); }
                    if (hn.Here && (hn.Hot || hn.Alert > .4f)) { bool v = Spot(hn.At, W, H, out p, out an); Color c = new Color(1, .35f, .30f, hn.Hot ? 1 : .7f); if (!v) { Box(new Rect(p.x - 20, p.y - 20, 40, 40), c, soft); Point(p, an, 14, 32 + (hn.Hot ? 8 * Mathf.Sin(Time.time * 9) : 0), c); } }
                }
                if (S.Card == null) GoalLine(S.Aim(), W - 46, H - 118); var dk = new Color(0, 0, 0, .55f); Box(new Rect(-240, H - 210, 760, 330), dk, soft); Bar(46, H - 112, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); Bar(46, H - 66, 270, S.D.meals / (float)S.Need, S.Ready ? new Color(.95f, .85f, .45f) : new Color(.62f, .74f, .32f), S.Seeking ? "Find the red one" : S.Ready ? "Ready to split" : "Food"); if (P.strong && P.DartWait > 0) { Box(new Rect(46, H - 40, 270, 5), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 270 * (1 - P.DartWait / 1.6f), 5), new Color(1, .62f, .35f, .85f)); }
                if (S.D.stage == 2) { Box(new Rect(W - 520, H - 210, 760, 330), dk, soft); small.alignment = TextAnchor.MiddleRight; Text(new Rect(W - 420, H - 80, 374, 34), S.D.cells == 1 ? "One cell" : $"{S.D.cells} cells, one body", small, S.TooBig ? new Color(.75f, .9f, .6f) : Cream); small.alignment = TextAnchor.MiddleLeft; }
                if (S.Prompt != null) { Box(new Rect(W / 2 - 330, H - 256, 660, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 600, H - 230, 1200, 44), S.Prompt, mid, Cream); } float bar = P.Held ? S.Pulls / (float)CellRules.Need3 : S.Splitting / CellRules.SplitTime; if (bar > 0 || P.Held) { Box(new Rect(W / 2 - 150, H - 180, 300, 10), new Color(0, 0, 0, .5f)); Box(new Rect(W / 2 - 150, H - 180, 300 * Mathf.Clamp01(bar), 10), new Color(1, .86f, .55f)); }
                if (S.NoteT > 0 && S.Card == null) { Box(new Rect(W / 2 - 640, 60, 1280, 122), new Color(0, 0, 0, .5f * Mathf.Clamp01(S.NoteT)), soft); Text(new Rect(W / 2 - 700, 96, 1400, 50), S.Note, mid, new Color(Cream.r, Cream.g, Cream.b, Mathf.Clamp01(S.NoteT))); }
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, (S.Ending ? H * .68f : H * .2f) - 80, 2000, 420), new Color(0, 0, 0, .75f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 130, 1720, 800) : S.Ending ? new Rect(W / 2 - 760, H * .70f, 1520, 200) : new Rect(W / 2 - 760, H * .2f, 1520, 260), S.Card, S.Summary ? mid : card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string q, string r) => Pad.N(q, r); Who(W, H, 150); Text(new Rect(W / 2 - 650, 240, 1300, 420), $"{a("Left stick", "W A S D")}   swim where you look, and swallow what you touch\n{a("Y", "Q")}   stretch out an arm\n{a("A", "Space")}   dash, once you have the strength\n{a("Left trigger or B", "Ctrl")}   hold still: hunters feel what moves\n{a("X", "E")}   split, when you have eaten enough", mid, Cream); Text(new Rect(W / 2 - 700, 700, 1400, 60), "Goal: " + (S.D.stage < 2 ? "eat, and grow big enough to split in two" : "split and hold on, until you are too big to swallow"), mid, Cream); Text(new Rect(W / 2 - 800, 790, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
