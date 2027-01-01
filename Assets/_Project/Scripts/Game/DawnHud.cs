using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The screen of the Haikouichthys chapter: your life, your strength, the shadow your upper eyes see, and the next place to go.
    public sealed class DawnHud : Paint
    {
        public Texture2D fossil; Texture2D claw, sponge, speck, bug, spine, upper, eye; float above;
        protected override void Awake()
        {
            base.Awake(); PerMetre = 200; static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; }
            claw = Draw((x, y) => { float b = Mathf.Abs(x); return El(x, y, .22f, .62f, 0, -.18f) || Seg(b, y, .1f, .36f, .36f, .62f, .08f) || Seg(b, y, .36f, .62f, .16f, .92f, .06f) || El(b, y, .11f, .11f, .34f, .30f) || Seg(b, y, .15f, .05f, .62f, -.02f, .07f) || Seg(b, y, .15f, -.2f, .62f, -.3f, .07f) || Seg(b, y, .12f, -.45f, .5f, -.58f, .06f) ? 1 : 0; });
            sponge = Draw((x, y) => { bool T(float cx, float w, float lo, float hi) => Mathf.Abs(x - cx) < w * (1 + .25f * (y - lo)) && y > lo && y < hi; return T(-.1f, .2f, -.85f, .85f) || T(-.58f, .14f, -.85f, .35f) || T(.44f, .16f, -.85f, .5f) ? 1 : 0; }); speck = Draw((x, y) => El(x, y, .26f, .26f, -.3f, .2f) || El(x, y, .2f, .2f, .36f, .42f) || El(x, y, .22f, .22f, .2f, -.34f) ? 1 : 0);
            bug = Draw((x, y) => (El(x, y, .62f, .5f, 0, .25f) && y > .18f || Mathf.Abs(x) < .5f * (1 - (.2f - y) / 1.15f) && y < .2f && y > -.85f) && !(y < .12f && Mathf.Repeat(y * 6, 1) < .2f) ? 1 : 0); spine = Draw((x, y) => El(x, y, .8f, .15f, 0, -.15f) || Enumerable.Range(0, 5).Any(i => Seg(x, y, -.6f + i * .3f, -.1f, -.5f + i * .3f, .8f, .045f) || Seg(x, y, -.6f + i * .3f, -.2f, -.62f + i * .3f, -.75f, .05f)) ? 1 : 0); upper = Draw((x, y) => Seg(x, y, 0, -.6f, 0, .3f, .13f) || y > .1f && y < .8f && Mathf.Abs(x) < (.8f - y) * .8f ? 1 : 0); eye = Draw((x, y) => { float r = x * x + y * y; return r < .1f || r is > .32f and < .62f ? 1 : 0; });
        }
        static Color Alarm => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18)); static readonly Color Green = new Color(.62f, 1, .5f), Gold = new Color(1, .86f, .55f), Yellow = new Color(1, .9f, .5f), Red = new Color(1, .3f, .18f);
        void OnGUI()
        {
            var S = DawnRules.I; var P = Fry.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .6f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black)); var h = S.hunter;
            if (S.Fossil && fossil) { float s = 1180, t = s * fossil.height / fossil.width; Box(new Rect(W / 2 - s / 2, 120, s, t), new Color(1, 1, 1, 1 - S.Black), fossil); }
            if (S.Black < .5f && !S.Ending)
            {
                Vector3 e = P.Eye; float up = 0; if (h.Here) { var q = h.transform.position - P.Pos; up = Mathf.Clamp01(q.y / 12 - .3f) * Mathf.Clamp01(1.5f - new Vector2(q.x, q.z).magnitude / 46); } above = Mathf.MoveTowards(above, up, Time.unscaledDeltaTime * 2); if (above > .02f) { Box(new Rect(W * .18f, -230, W * .64f, 400), new Color(0, .01f, .02f, above * .8f), soft); for (int s = -1; s < 2; s += 2) Box(new Rect(W / 2 + s * 24 - 15, 18, 30, 30), new Color(1, .78f, .45f, above), eye); }
                void Put(Vector3 at, Texture2D i, float r, Color c) { bool v = Spot(at, W, H, out var p, out float an); Mark(p, an, v, r, c, 1, i, (at - e).magnitude); }
                if (h.Here && (h.HeadAt - e).magnitude < 190) { bool hot = h.State is Claw.S.Hunt or Claw.S.Wind or Claw.S.Strike; Put(h.HeadAt + Vector3.up * 5, claw, hot ? 36 : 27, hot ? Alarm : h.State == Claw.S.Look ? Yellow : h.State is Claw.S.Hurt or Claw.S.Leave ? Green : Color.Lerp(Green, Yellow, h.Alert * 2)); }
                if (S.Mark.HasValue) Put(S.Mark.Value, S.D.step switch { 0 => speck, 1 => sponge, 2 => bug, 3 => spine, _ => upper }, 28, S.D.step == 4 ? Alarm : S.D.step == 1 ? Green : Gold);
                var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 900, 310), dk, soft); Bar(46, H - 66, 250, S.D.health, new Color(.72f, .20f, .16f), "You"); if (P.Stamina < .98f) { Box(new Rect(46, H - 40, 250, 6), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 250 * P.Stamina, 6), new Color(.75f, .85f, .7f, .85f)); }
                if (S.D.step is 0 or 2) Bar(330, H - 66, 250, S.Food, new Color(.48f, .68f, .38f), "Your strength"); if (S.D.step == 4) Bar(330, H - 66, 250, S.Breath, S.Breath < .4f ? Alarm : new Color(.35f, .62f, .85f), "Clean gills"); if (S.D.step is 1 or 2 or 3) Text(new Rect(S.D.step == 2 ? 612 : 330, H - 74, 300, 32), S.D.step == 3 ? S.Spines(P.Pos) ? "Beside the spines" : "" : S.Hidden > .6f ? "Hidden" : "In the open", small, S.Hidden > .6f || S.D.step == 3 ? Green : Yellow);
                small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.NoteT > 0 && S.Card == null) { Box(new Rect(W / 2 - 620, 60, 1240, 122), new Color(0, 0, 0, .5f * Mathf.Clamp01(S.NoteT)), soft); Text(new Rect(W / 2 - 640, 80, 1280, 90), S.Note, mid, new Color(Cream.r, Cream.g, Cream.b, Mathf.Clamp01(S.NoteT))); }
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * (S.Ending ? .76f : .2f) - 80, 2000, S.Ending ? 300 : 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : S.Ending ? new Rect(W / 2 - 800, H * .78f, 1600, 130) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   swim\n{a("Right stick", "Mouse")}   look, and steer up or down\n{a("Right trigger", "Shift")}   swim fast, but only for a few breaths\n{a("Left trigger", "Ctrl")}   keep still\n{a("A", "Space")}   dart away\n \nYou eat by swimming into the specks.\nThe hunter finds you with its eyes. It loses you between sponges and in muddy water.\nIts sign is green while it does not see you, yellow when it looks, and red when it comes.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
