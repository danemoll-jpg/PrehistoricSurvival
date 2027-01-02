using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // The lioness's screen: your life, what is at stake in this part, where your sister is, and who looks at whom.
    public sealed class LionHud : Paint
    {
        Texture2D cat, tusk, man, horse, paw;
        protected override void Awake()
        {
            base.Awake(); static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; }
            tusk = Draw((x, y) => El(x, y, .52f, .36f, -.14f, .02f) || El(x, y, .28f, .30f, .36f, .36f) || El(x, y, .2f, .18f, .1f, .36f) || Seg(x, y, .58f, .25f, .7f, -.45f, .09f) || Seg(x, y, .7f, -.45f, .58f, -.6f, .07f) || Seg(x, y, .5f, .1f, .9f, -.1f, .05f) || Seg(x, y, .9f, -.1f, .94f, .2f, .045f) || Seg(x, y, -.48f, -.1f, -.48f, -.78f, .13f) || Seg(x, y, .18f, -.1f, .18f, -.78f, .13f) ? 1 : 0);
            cat = Draw((x, y) => El(x, y, .5f, .2f, -.05f, .08f) || El(x, y, .2f, .19f, .58f, .28f) || El(x, y, .07f, .09f, .5f, .48f) || Seg(x, y, -.5f, .1f, -.85f, .38f, .05f) || Seg(x, y, -.42f, 0, -.5f, -.62f, .085f) || Seg(x, y, -.25f, 0, -.22f, -.62f, .07f) || Seg(x, y, .28f, 0, .3f, -.62f, .08f) || Seg(x, y, .38f, .05f, .5f, -.6f, .065f) ? 1 : 0); man = Draw((x, y) => El(x, y, .15f, .17f, -.1f, .62f) || Seg(x, y, -.1f, .35f, -.1f, -.1f, .15f) || Seg(x, y, -.1f, -.1f, -.28f, -.8f, .09f) || Seg(x, y, -.1f, -.1f, .1f, -.8f, .09f) || Seg(x, y, 0, .3f, .38f, .2f, .07f) || Seg(x, y, .38f, -.8f, .38f, .85f, .04f) ? 1 : 0);
            horse = Draw((x, y) => El(x, y, .48f, .22f, -.1f, .05f) || Seg(x, y, .25f, .15f, .5f, .6f, .14f) || Seg(x, y, .5f, .62f, .82f, .42f, .11f) || Seg(x, y, -.45f, 0, -.5f, -.75f, .07f) || Seg(x, y, -.3f, 0, -.28f, -.75f, .06f) || Seg(x, y, .15f, 0, .17f, -.75f, .06f) || Seg(x, y, .28f, 0, .34f, -.75f, .07f) || Seg(x, y, -.55f, .12f, -.8f, -.35f, .06f) ? 1 : 0); paw = Draw((x, y) => El(x, y, .42f, .34f, 0, -.28f) || El(x, y, .15f, .2f, -.52f, .18f) || El(x, y, .15f, .22f, -.18f, .5f) || El(x, y, .15f, .22f, .18f, .5f) || El(x, y, .15f, .2f, .52f, .18f) ? 1 : 0);
        }
        static Color Alarm => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18)); static readonly Color Green = new Color(.62f, 1, .5f), Gold = new Color(1, .86f, .55f);
        void Senses(LionRules S, float W, float H)
        {
            Vector2 p; float an; Vector3 e = View.transform.position; void Put(Vector3 at, Texture2D i, float r, Color c) { bool v = Spot(at, W, H, out p, out an); Mark(p, an, v, r, c, 1, i, (at - e).magnitude); } void Level(float k, Color c) { Box(new Rect(p.x - 43, p.y - 50, 86, 11), new Color(0, 0, 0, .6f)); Box(new Rect(p.x - 41, p.y - 48, 82 * Mathf.Clamp01(k), 7), c); } int s = S.D.step;
            if (S.mate.Shown && (s < 2 || s == 3)) Put(S.mate.Head + Vector3.up * 5, cat, S.mate.Loud ? 28 : 20, S.mate.Loud || S.mate.There && s == 0 && S.Part == 1 ? Green : new Color(.75f, .85f, 1));
            if (s == 0 && S.herd.State != Horses.S.Bolt && S.herd.Fear > .02f && S.Part < 2) { var k = Color.Lerp(new Color(1, .9f, .5f), new Color(1, .3f, .18f), S.herd.Fear); Put(S.herd.Centre + Vector3.up * 18, horse, 26, k); Level(S.herd.Fear, k); } else if (s == 0 && S.Part == 0) Put(S.herd.Centre + Vector3.up * 18, horse, 26, Gold);
            if (s == 1) foreach (var m in S.men.men) if (m.s is Takers.S.Come or Takers.S.Cut) Put(m.f.Eye + Vector3.up * 8, man, m.you ? 26 : 22, m.you ? Alarm : Green);
            if (s == 2 && S.Part == 2) foreach (var h in S.heaps) if (!h.Open && !(S.Heard > 0 && h.under && h.under.Lost)) Put(h.At + Vector3.up * 8, paw, 13, new Color(.75f, .78f, .84f, .7f)); if (s == 2 && S.Heard > 0 && S.Part == 2) foreach (var h in S.heaps) if (h.under && h.under.Lost) Put(h.At + Vector3.up * 8, paw, 28 + 4 * Mathf.Sin(Time.time * 7), Gold);
            if (s == 3) { Put(S.young.Head + Vector3.up * 6, tusk, 24, Gold); Level(S.Nerve, Gold); bool you = S.guard.Hunting || S.guard.Sees(View.transform.position, 50) && Heavy.Far(S.guard.At, e) < 130; Put(S.guard.Head + Vector3.up * 12, tusk, you ? 34 : 28, you ? Alarm : Green); }
            if (s == 4 && S.Part < 2) { if (S.Feeling > 0) { int n = 0; for (int i = S.Old; i < S.Prints.Count && n < 5; i += 5) { var q = S.Prints[i].at; if (Heavy.Far(q, e) < 16 || Ahead(S, i, e)) continue; n++; Put(q + Vector3.up * 2, paw, 17, new Color(.8f, .92f, 1)); } } if (S.Part == 1) Put(S.young.Head + Vector3.up * 6, tusk, 26, Gold); } if (s == 4 && S.Part == 2 && S.guard.Hunting) Put(S.guard.Head + Vector3.up * 8, tusk, 34, Alarm);
            var mk = S.Mark; if (mk.HasValue && s == 2 && (mk.Value - e).magnitude > 24) Put(mk.Value, paw, 28, Gold);
        }
        /// <summary>Only the part of the trail that still lies before you.</summary>
        static bool Ahead(LionRules S, int i, Vector3 e) { int b = 0; float d = 1e9f; for (int k = 0; k < S.Prints.Count; k++) { float m = Heavy.Far(S.Prints[k].at, e); if (m < d) { d = m; b = k; } } return i < b; }
        void OnGUI()
        {
            var S = LionRules.I; var P = Prowler.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .6f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); if (P.low > .05f && !S.Gripping && !S.Ending) Box(full, new Color(.02f, .03f, .05f, P.low * .4f), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 900, 310), dk, soft); Bar(46, H - 66, 250, S.D.health, new Color(.72f, .20f, .16f), "You"); if (P.Stamina < .98f) { Box(new Rect(46, H - 40, 250, 6), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 250 * P.Stamina, 6), new Color(.75f, .85f, .7f, .85f)); }
                var (v, n) = S.D.step switch { 0 => (S.Cubs, "The cubs"), 1 => (S.Meat, "Your meat"), 2 => S.Part == 2 ? (S.Air, "The cubs' air") : (-1, null), 3 => (S.Nerve, "Its courage"), _ => S.Part < 2 ? (S.Trail, "The trail") : (-1, null) }; if (n != null) Bar(330, H - 66, 250, v, v < .35f && S.D.step != 3 ? Alarm : new Color(.48f, .68f, .38f), n);
                small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.Gripping) { float x = W / 2 - 220, y = H - 330; Box(new Rect(x - 60, y - 60, 560, 190), new Color(0, 0, 0, .5f), soft); Box(new Rect(x, y, 440, 16), new Color(0, 0, 0, .6f)); Box(new Rect(x + 2, y + 2, 436 * Mathf.Clamp01(S.Hold), 12), new Color(.95f, .62f, .42f)); Box(new Rect(x, y + 28, 440, 9), new Color(0, 0, 0, .6f)); Box(new Rect(x + 1, y + 29, 438 * S.Grip, 7), S.Grip < .35f ? new Color(1, .3f, .2f) : new Color(.75f, .85f, .7f)); if (S.Tug != 0) Point(new Vector2(W / 2 - S.Tug * 290, y + 16), S.Tug > 0 ? 180 : 0, 0, 40 + 6 * Mathf.Sin(Time.time * 12), new Color(1, .86f, .5f)); Text(new Rect(W / 2 - 500, y + 52, 1000, 40), $"{Pad.N("Left stick", "A, D")}: pull this way", mid, Cream); }
                if (S.Prompt != null) { Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 700, H - 230, 1400, 44), S.Prompt, mid, Cream); } if (S.Card == null) News(W / 2);
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * (S.Ending ? .76f : .2f) - 80, 2000, S.Ending ? 300 : 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : S.Ending ? new Rect(W / 2 - 800, H * .76f, 1600, 130) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   walk\n{a("Left trigger", "Ctrl")}   lie low and creep\n{a("Right trigger", "Shift")}   sprint, but only for a few breaths\n{a("A", "Space")}   leap\n{a("X", "E")}   take, dig, pick up\n{a("Y", "Q")}   your voice: send your sister, call the cubs, roar\n{a("Right bumper", "R")}   smell\n \nYou hunt as two. While somebody looks at your sister, you can come from the other side.\nA mark is green while that one looks away from you, and red when it has seen you.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
