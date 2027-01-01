using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The mammoth's screen: your life, the calf's, breath for the charge, warmth in the storm, where the lions and the hunters are, and the way to go.
    public sealed class TuskHud : Paint
    {
        Texture2D cat, tusk, man, grass, gate, drop;
        protected override void Awake()
        {
            base.Awake(); static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; }
            tusk = Draw((x, y) => El(x, y, .52f, .36f, -.14f, .02f) || El(x, y, .28f, .30f, .36f, .36f) || El(x, y, .2f, .18f, .1f, .36f) || Seg(x, y, .58f, .25f, .7f, -.45f, .09f) || Seg(x, y, .7f, -.45f, .58f, -.6f, .07f) || Seg(x, y, .5f, .1f, .9f, -.1f, .05f) || Seg(x, y, .9f, -.1f, .94f, .2f, .045f) || Seg(x, y, -.48f, -.1f, -.48f, -.78f, .13f) || Seg(x, y, .18f, -.1f, .18f, -.78f, .13f) ? 1 : 0);
            cat = Draw((x, y) => El(x, y, .5f, .2f, -.05f, .08f) || El(x, y, .2f, .19f, .58f, .28f) || El(x, y, .07f, .09f, .5f, .48f) || Seg(x, y, -.5f, .1f, -.85f, .38f, .05f) || Seg(x, y, -.42f, 0, -.5f, -.62f, .085f) || Seg(x, y, -.25f, 0, -.22f, -.62f, .07f) || Seg(x, y, .28f, 0, .3f, -.62f, .08f) || Seg(x, y, .38f, .05f, .5f, -.6f, .065f) ? 1 : 0); man = Draw((x, y) => El(x, y, .15f, .17f, -.1f, .62f) || Seg(x, y, -.1f, .35f, -.1f, -.1f, .15f) || Seg(x, y, -.1f, -.1f, -.28f, -.8f, .09f) || Seg(x, y, -.1f, -.1f, .1f, -.8f, .09f) || Seg(x, y, 0, .3f, .38f, .2f, .07f) || Seg(x, y, .38f, -.8f, .38f, .85f, .04f) ? 1 : 0);
            grass = Draw((x, y) => Seg(x, y, 0, -.7f, 0, .75f, .07f) || Seg(x, y, -.1f, -.7f, -.42f, .5f, .065f) || Seg(x, y, .1f, -.7f, .42f, .5f, .065f) || Seg(x, y, -.2f, -.7f, -.72f, .12f, .055f) || Seg(x, y, .2f, -.7f, .72f, .12f, .055f) ? 1 : 0); gate = Draw((x, y) => { float r = new Vector2(x, y + .15f).magnitude; return y > -.15f ? r > .42f && r < .82f ? 1 : 0 : y > -.8f && Mathf.Abs(x) > .42f && Mathf.Abs(x) < .82f ? 1 : 0; }); drop = Draw((x, y) => Seg(x, y, -.8f, .1f, -.2f, .1f, .1f) || Seg(x, y, -.2f, -.15f, .35f, -.15f, .1f) || Seg(x, y, .2f, .2f, .8f, .2f, .1f) || Seg(x, y, -.7f, -.45f, .7f, -.45f, .1f) ? 1 : 0);
        }
        static Color Alarm => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18));
        void Senses(TuskRules S, float W, float H)
        {
            Vector2 p; float an; Vector3 e = View.transform.position; var gold = new Color(1, .86f, .55f); void Put(Vector3 at, Texture2D i, float r, Color c) { bool v = Spot(at, W, H, out p, out an); Mark(p, an, v, r, c, 1, i, (at - e).magnitude); }
            if (S.D.step == 2) foreach (var l in S.lions) if (l.State is not (SnowLion.S.Away or SnowLion.S.Gone)) { Put(l.Head + Vector3.up * 6, cat, l.Hot ? 30 : 22, l.Hot ? Alarm : l.State == SnowLion.S.Back ? new Color(.62f, 1, .5f) : new Color(1, .66f, .4f)); Box(new Rect(p.x - 43, p.y - 50, 86, 11), new Color(0, 0, 0, .6f)); Box(new Rect(p.x - 41, p.y - 48, 82 * Mathf.Clamp01(l.nerve / SnowLion.Full), 7), new Color(1, .66f, .4f)); }
            if (S.D.step == 4) foreach (var m in S.men.men) if (m.s is not (Spearmen.S.Gone or Spearmen.S.Flee)) Put(m.f.Eye + Vector3.up * 8, man, m.s is Spearmen.S.Calf or Spearmen.S.Round ? 26 : 20, m.s is Spearmen.S.Calf or Spearmen.S.Round ? Alarm : new Color(1, .66f, .4f));
            if (S.InWater || S.D.step == 2 && Heavy.Far(S.calf.At, e) > 50 || S.D.step == 4 && Heavy.Far(S.calf.At, e) > 60) Put(S.calf.Head + Vector3.up * 5, tusk, 24, S.CalfT > 0 ? Alarm : new Color(.72f, .9f, .62f)); var k = S.Mark; if (k.HasValue && (k.Value - e).magnitude > 30) Put(k.Value, S.D.step switch { 0 => grass, 1 => drop, 3 => tusk, _ => gate }, 30, gold);
        }
        void OnGUI()
        {
            var S = TuskRules.I; var P = Matriarch.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .6f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); if (S.D.step == 3 && !S.Ending) Box(full, new Color(.75f, .85f, 1, (1 - S.Warm) * .35f), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 900, 310), dk, soft); Bar(46, H - 66, 250, S.D.health, new Color(.72f, .20f, .16f), "You"); if (P.Stamina < .98f) { Box(new Rect(46, H - 40, 250, 6), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 250 * P.Stamina, 6), new Color(.75f, .85f, .7f, .85f)); }
                Bar(330, H - 66, 250, S.InWater ? S.Strength : S.D.calf, S.CalfT > 0 || S.InWater && S.Strength < .35f ? Alarm : new Color(.48f, .68f, .38f), S.InWater ? "The calf's strength" : "The calf"); if (S.D.step == 3) Bar(46, H - 128, 250, S.Warm, new Color(.95f, .62f, .25f), "Warmth");
                if (S.InWater && S.Holding) { for (int i = 0; i < TuskRules.Heaves; i++) Box(new Rect(W / 2 - 96 + i * 48, H - 306, 40, 40), i < S.Pulls ? new Color(.62f, .9f, .5f) : new Color(.5f, .48f, .42f, .6f), disc); if (S.calf.Kick > .12f) Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(.2f, .55f, .15f, .75f), soft); }
                small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.Prompt != null) { Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 700, H - 230, 1400, 44), S.Prompt, mid, Cream); } if (S.NoteT > 0 && S.Card == null) { Box(new Rect(W / 2 - 620, 60, 1240, 122), new Color(0, 0, 0, .5f * Mathf.Clamp01(S.NoteT)), soft); Text(new Rect(W / 2 - 640, 80, 1280, 90), S.Note, mid, new Color(Cream.r, Cream.g, Cream.b, Mathf.Clamp01(S.NoteT))); }
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * (S.Ending ? .76f : .2f) - 80, 2000, S.Ending ? 300 : 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : S.Ending ? new Rect(W / 2 - 800, H * .76f, 1600, 130) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   walk\n{a("Right trigger", "Shift")}   charge, with the stick forward\n{a("A", "Space")}   sweep your tusks: snow, and whoever comes too close\n{a("X", "E")}   your trunk: eat, pull, touch the calf\n{a("Y", "Q")}   call\n \nYou are strong but slow. A charge needs a few steps to get going.\nLions and people are afraid of you, not of the calf: stay between them and the calf.\nSpears that hit your head do less harm than spears in your side.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
