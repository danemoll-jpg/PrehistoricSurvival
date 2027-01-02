using UnityEngine;

namespace Prehistoric
{
    // The T. rex's screen: life, breath for the charge, whether the herd sees you, the wind, the nerve of whoever stands against you, and the way to go.
    public sealed class RexHud : Paint
    {
        Texture2D duck, rex, horn, drop, wind, eye, meat;
        protected override void Awake()
        {
            base.Awake(); PerMetre = 1 / .3f; static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; }
            duck = Draw((x, y) => El(x, y, .42f, .24f, -.05f, .05f) || Seg(x, y, -.4f, .05f, -.92f, .12f, .07f) || Seg(x, y, .28f, .15f, .55f, .5f, .11f) || Seg(x, y, .5f, .55f, .85f, .42f, .1f) || Seg(x, y, -.2f, 0, -.22f, -.8f, .1f) || Seg(x, y, .22f, 0, .24f, -.8f, .07f) ? 1 : 0); rex = Draw((x, y) => El(x, y, .36f, .22f, -.05f, .1f) || Seg(x, y, -.3f, .1f, -.95f, .25f, .08f) || Seg(x, y, .2f, .2f, .4f, .5f, .15f) || (El(x, y, .38f, .2f, .55f, .58f) && !Seg(x, y, .62f, .47f, .98f, .44f, .035f)) || Seg(x, y, -.05f, 0, .08f, -.4f, .12f) || Seg(x, y, .08f, -.4f, -.05f, -.8f, .07f) || Seg(x, y, -.05f, -.82f, .15f, -.82f, .06f) || Seg(x, y, .25f, .02f, .36f, -.1f, .04f) ? 1 : 0);
            horn = Draw((x, y) => El(x, y, .45f, .3f, -.2f, .02f) || El(x, y, .17f, .42f, .28f, .28f) || El(x, y, .28f, .18f, .5f, .02f) || Seg(x, y, .4f, .2f, .92f, .55f, .05f) || Seg(x, y, .68f, .1f, .82f, .28f, .04f) || Seg(x, y, -.45f, 0, -.45f, -.7f, .11f) || Seg(x, y, .08f, 0, .1f, -.7f, .1f) || Seg(x, y, -.6f, .02f, -.95f, -.2f, .06f) ? 1 : 0); drop = Draw((x, y) => { float r = new Vector2(x, y + .25f).magnitude; return r < .5f || y > -.1f && y < .85f && Mathf.Abs(x) < (.85f - y) * .47f ? 1 : 0; });
            wind = Draw((x, y) => Mathf.Abs(x) < .12f && y > -.8f && y < .3f || y >= .1f && y < .85f && Mathf.Abs(x) < (.85f - y) * .6f ? 1 : 0); eye = Draw((x, y) => { float a = new Vector2(x, y + .62f).magnitude, b = new Vector2(x, y - .62f).magnitude, r = new Vector2(x, y).magnitude; bool lid = a < 1.08f && b < 1.08f; return lid && (r > .36f || r < .17f) && !(a < .92f && b < .92f && r > .36f && false) ? 1 : 0; }); meat = Draw((x, y) => { float d = new Vector2(x + .15f, y - .1f).magnitude; bool bone = Mathf.Abs(x + y - .2f) < .14f && x > .2f && x < .85f; return d < .55f && d > .12f || bone ? 1 : 0; });
        }
        void Head(Vector3 at, float W, float H, Texture2D icon, float v, Color c) { bool s = Spot(at, W, H, out var p, out float an); Mark(p, an, s, 26, c, 1, icon, (at - View.transform.position).magnitude); Box(new Rect(p.x - 53, p.y - 52, 106, 13), new Color(0, 0, 0, .6f)); Box(new Rect(p.x - 51, p.y - 50, 102 * Mathf.Clamp01(v), 9), c); }
        void Senses(RexRules S, float W, float H)
        {
            Vector2 p; float an; Vector3 e = View.transform.position; var gold = new Color(1, .86f, .55f); float show = Mathf.Clamp01(S.Feeling) * Mathf.Clamp01((10 - S.Feeling) * 3); Color Hot(float f) => Color.Lerp(new Color(1, .9f, .5f), new Color(1, .3f, .18f), f);
            if (S.D.step == 0) { var h = S.herd; var hurt = h.Hurt; if (hurt) { Vector3 a = hurt.At + Vector3.up * 19; bool v = Spot(a, W, H, out p, out an); Mark(p, an, v, 28, new Color(1, .55f, .35f), 1, duck, (a - e).magnitude); } Vector3 c = h.Centre + Vector3.up * 20; float d = (c - e).magnitude; if (d < 300 && h.State != Duckbills.S.Bolt && h.Fear > .02f) Head(c, W, H, duck, h.Fear, Hot(h.Fear)); else if (!hurt && (show > 0 || h.State == Duckbills.S.Bolt && d < 500)) { bool v = Spot(c, W, H, out p, out an); Mark(p, an, v, 26, gold, h.State == Duckbills.S.Bolt ? 1 : show, duck, d); } if (S.young.Busy) { Vector3 a = S.young.At + Vector3.up * 13; bool v = Spot(a, W, H, out p, out an); Mark(p, an, v, 20, new Color(.72f, .9f, .62f), .9f, rex, (a - e).magnitude); } }
            if (S.D.step == 2 && !S.rival.Done) { var r = S.rival; bool w = r.State == Rival.S.Warn; Color c = r.State == Rival.S.Reel ? new Color(.62f, 1, .5f) : w ? Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18)) : new Color(1, .66f, .4f); Head(r.At + Vector3.up * 21, W, H, rex, r.nerve / Rival.Full, c); }
            if (S.D.step == 3 && !S.bull.Gone && (S.bull.At - e).magnitude < 190) { var b = S.bull; Color c = b.State == Threehorn.S.Rest ? new Color(.62f, 1, .5f) : b.State is Threehorn.S.Stamp or Threehorn.S.Charge ? Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18)) : new Color(1, .66f, .4f); Head(b.At + Vector3.up * 18, W, H, horn, b.heart / Threehorn.Full, c); }
            var m = S.Mark; if (m.HasValue && !(S.D.step == 0)) { float d = (m.Value - e).magnitude; if (d > 34) { bool v = Spot(m.Value, W, H, out p, out an); Mark(p, an, v, 32, gold, 1, S.D.step == 1 ? meat : drop, d); } }
        }
        void OnGUI()
        {
            var S = RexRules.I; var P = Tyrant.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .75f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); if (P.low > .05f) Box(full, new Color(.02f, .02f, 0, P.low * .4f), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 760, 310), dk, soft); Bar(46, H - 66, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); if (P.Stamina < .98f) { Box(new Rect(46, H - 40, 270, 6), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 270 * P.Stamina, 6), new Color(.75f, .85f, .7f, .85f)); }
                if (S.D.step == 0)
                {
                    float a = Vector3.SignedAngle(P.Fwd, Duckbills.Wind, Vector3.up); var mt = GUI.matrix; var c = new Vector2(396, H - 78); GUI.matrix = mt * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, a), Vector3.one); Box(new Rect(-24, -24, 48, 48), new Color(.8f, .88f, .9f, .9f), wind); GUI.matrix = mt; small.alignment = TextAnchor.MiddleCenter; Text(new Rect(c.x - 60, c.y + 26, 120, 30), "Wind", small, Cream);
                    bool hid = S.Hidden > .55f; var k = hid ? new Color(.62f, .82f, .52f) : new Color(1, .74f, .42f); Box(new Rect(486, H - 102, 48, 48), k, eye); Text(new Rect(510 - 90, c.y + 26, 180, 30), hid ? "Hidden" : "In the open", small, k);
                }
                if (S.D.step == 1) for (int i = 0; i < RexRules.Mouthfuls; i++) Box(new Rect(W - 238 + i * 48, H - 130, 40, 40), i < S.Eaten ? new Color(.95f, .62f, .42f) : new Color(.5f, .48f, .42f, .6f), meat);
                small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.Prompt != null) { Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 700, H - 230, 1400, 44), S.Prompt, mid, Cream); } if (S.Card == null) News(W / 2);
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * .2f - 80, 2000, 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   walk\n{a("Right trigger", "Shift")}   charge, for a few breaths; with the stick to the side: step aside\n{a("Left trigger or B", "Ctrl")}   go low and slow\n{a("A", "Space")}   bite\n{a("X", "E")}   send your young one, or roar\n{a("Y", "Q")}   eat, drink\n{a("Right bumper", "R")}   smell for the duck-bills\n \nDuck-bills see what moves in the open, and smell you when the wind blows from you to them.\nAmong the trees they hardly see you. A lunge or a charge that misses you is your moment to bite.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
