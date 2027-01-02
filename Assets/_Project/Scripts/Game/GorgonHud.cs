using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The screen of the Inostrancevia chapter: your life, what this part is about, who has noticed you, the next shade.
    public sealed class GorgonHud : Paint
    {
        Texture2D beast, tusk, thief, leaf, drop, tree, paw;
        protected override void Awake()
        {
            base.Awake(); static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; } static bool Legs(float x, float y, float w) => Seg(x, y, -.42f, 0, -.5f, -.66f, w) || Seg(x, y, -.25f, 0, -.22f, -.66f, w) || Seg(x, y, .2f, 0, .2f, -.66f, w) || Seg(x, y, .32f, 0, .4f, -.66f, w);
            beast = Draw((x, y) => El(x, y, .52f, .22f, -.08f, .05f) || El(x, y, .30f, .15f, .58f, .26f) || Seg(x, y, -.5f, .08f, -.92f, .05f, .06f) || Seg(x, y, .78f, .2f, .76f, -.06f, .035f) || Legs(x, y, .08f) ? 1 : 0); thief = Draw((x, y) => El(x, y, .46f, .16f, -.05f, .0f) || El(x, y, .22f, .14f, .52f, .16f) || Seg(x, y, -.45f, .05f, -.9f, .2f, .05f) || Legs(x, y, .06f) ? 1 : 0);
            tusk = Draw((x, y) => El(x, y, .55f, .32f, -.15f, .05f) || El(x, y, .28f, .22f, .52f, .10f) || Seg(x, y, .74f, .02f, .84f, -.2f, .07f) || Seg(x, y, .55f, -.05f, .58f, -.34f, .05f) || Legs(x, y, .10f) ? 1 : 0); leaf = Draw((x, y) => { float u = (x + y) * .707f, v = (x - y) * .707f; return Mathf.Abs(u) < .85f && Mathf.Abs(v) < .34f * (1 - u * u / .74f) && Mathf.Abs(v) > .035f || Seg(x, y, -.58f, -.58f, -.8f, -.8f, .05f) ? 1 : 0; });
            drop = Draw((x, y) => El(x, y, .42f, .42f, 0, -.25f) || y > -.25f && y < .8f && Mathf.Abs(x) < .40f * (1 - (y + .25f) / 1.05f) ? 1 : 0); tree = Draw((x, y) => Seg(x, y, -.1f, -.8f, .1f, .8f, .08f) || Seg(x, y, 0, 0, .5f, .4f, .06f) || Seg(x, y, .03f, .25f, -.4f, .6f, .05f) || Seg(x, y, -.04f, -.25f, -.5f, .1f, .055f) ? 1 : 0); paw = Draw((x, y) => El(x, y, .42f, .34f, 0, -.28f) || El(x, y, .15f, .2f, -.52f, .18f) || El(x, y, .15f, .22f, -.18f, .5f) || El(x, y, .15f, .22f, .18f, .5f) || El(x, y, .15f, .2f, .52f, .18f) ? 1 : 0);
        }
        static Color Alarm => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18)); static readonly Color Green = new Color(.62f, 1, .5f), Gold = new Color(1, .86f, .55f), Yellow = new Color(1, .9f, .5f), Red = new Color(1, .3f, .18f);
        void Senses(GorgonRules S, float W, float H)
        {
            Vector2 p; float an; Vector3 e = View.transform.position; void Put(Vector3 at, Texture2D i, float r, Color c) { bool v = Spot(at, W, H, out p, out an); Mark(p, an, v, r, c, 1, i, (at - e).magnitude); } void Level(float k, Color c) { Box(new Rect(p.x - 43, p.y - 50, 86, 11), new Color(0, 0, 0, .6f)); Box(new Rect(p.x - 41, p.y - 48, 82 * Mathf.Clamp01(k), 7), c); } int s = S.D.step; Vector3 up = Vector3.up;
            if (s == 0 && S.Part == 0) { float f = S.herd.Running ? 1 : S.herd.Fear; var k = f > .02f ? Color.Lerp(Yellow, Red, f) : Gold; Put(S.herd.Centre + up * 15, tusk, 26, k); if (f > .02f) Level(f, k); } if (s == 0 && S.Part == 1 && S.Hurtone) { var b = S.Hurtone; bool a = b.Angry > 0; Put(b.Eye + up * 9, tusk, a ? 34 : 26, a ? Alarm : Gold); Level(1 - b.Blood, new Color(.85f, .2f, .15f)); }
            if (s == 1) { foreach (var r in S.robbers) if (r.Here) Put(r.Head + up * 7, thief, r.Near ? 34 : 20, r.Near ? Alarm : new Color(.9f, .8f, .55f, .8f)); if (!S.Eating && (S.Kill - e).magnitude > 30) Put(S.Kill + up * 6, paw, 26, Gold); }
            if (s == 2 && S.NextShade >= 0) Put(GorgonLand.I.ShadeAt(S.NextShade) + up * 5, leaf, S.Heat > .6f ? 32 : 26, S.Heat > .75f ? Alarm : Green); if (s == 2 && S.Mark.HasValue) Put(S.Mark.Value, drop, 24, S.Part == 0 ? Gold : new Color(.6f, .85f, 1));
            if (s == 3) { var g = S.giant; bool hot = g.State == Shield.S.Charge || g.Sees && g.Anger > .35f; Put(g.Head + up * 9, tusk, hot ? 34 : 28, g.State == Shield.S.Charge ? Alarm : g.Sees ? Color.Lerp(Yellow, Red, g.Anger) : g.State == Shield.S.Lift ? Yellow : Green); if (g.Anger > .02f) Level(g.Anger, Red); if (!S.Drinking && S.Water < 1) { Vector3 q = GorgonLand.I.last; q.y = River.I.level + 3; if ((q - e).magnitude > 75) Put(q, drop, 24, new Color(.6f, .85f, 1)); } }
            if (s == 4) { if (S.Part == 1 || S.Heard > 0) Put(S.mate.transform.position + up * 13, beast, S.Part == 1 ? 26 : 28 + 4 * Mathf.Sin(Time.time * 7), Gold); foreach (var t in S.Trees) if (t.State is Topple.S.Creaks or Topple.S.Falls) Put(t.At + up * 16, tree, 34, Alarm); }
            var mk = S.Mark; if (s == 0 && mk.HasValue) Put(mk.Value, paw, 28, Gold);
        }
        void OnGUI()
        {
            var S = GorgonRules.I; var P = Prowler.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .6f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); if (P.low > .05f && !S.Ending) Box(full, new Color(.02f, .03f, .05f, P.low * .4f), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 900, 310), dk, soft); Bar(46, H - 66, 250, S.D.health, new Color(.72f, .20f, .16f), "You"); if (P.Stamina < .98f) { Box(new Rect(46, H - 40, 250, 6), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 250 * P.Stamina, 6), new Color(.75f, .85f, .7f, .85f)); }
                var (v, n, bad) = S.D.step switch { 0 => (S.Food, "Your strength", S.Food < .3f), 1 => (S.Eaten, "How full you are", false), 2 => (S.Heat, "Heat", S.Heat > .75f), 3 => (S.Water, "Water", false), _ => (S.Breath, "Your breath", S.Breath < .35f) }; Bar(330, H - 66, 250, v, bad ? Alarm : S.D.step == 2 ? Color.Lerp(new Color(.85f, .7f, .35f), new Color(.95f, .35f, .15f), S.Heat) : S.D.step == 3 ? new Color(.35f, .62f, .85f) : new Color(.48f, .68f, .38f), n); if (S.D.step == 1) Bar(614, H - 66, 250, S.Meat, S.Meat < .5f ? Alarm : new Color(.75f, .36f, .28f), "Meat that is left"); if (S.D.step == 2 && S.Shade > .6f) Text(new Rect(600, H - 74, 300, 32), "In the shade", small, Green);
                small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.Prompt != null) { Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 700, H - 230, 1400, 44), S.Prompt, mid, Cream); } if (S.Card == null) News(W / 2);
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * (S.Ending ? .76f : .2f) - 80, 2000, S.Ending ? 300 : 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : S.Ending ? new Rect(W / 2 - 800, H * .76f, 1600, 130) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   walk\n{a("Left trigger", "Ctrl")}   creep low and keep still\n{a("Right trigger", "Shift")}   run, but only for a few breaths\n{a("A", "Space")}   leap and bite\n{a("Y", "Q")}   eat, drink, and call in the storm\n{a("X", "E")}   growl, lie down\n \nBite once, get away from the tusks, and wait. A bleeding animal grows weak.\nA mark is green while that one does not mind you, and red when it is dangerous.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
