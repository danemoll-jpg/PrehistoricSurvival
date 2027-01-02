using UnityEngine;

namespace Prehistoric
{
    // The owl's screen: rings where something rustles, what you know about it, the branch or the prey you would fly to, the nest, and who is after it.
    public sealed class OwlHud : Paint
    {
        Texture2D mouse, ring, owl, fox, branch, nest, claw; static readonly Color Green = new Color(.78f, .95f, .55f), Warm = new Color(1, .66f, .4f), Gold = new Color(1, .86f, .55f);
        protected override void Awake()
        {
            base.Awake(); static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; }
            mouse = Draw((x, y) => El(x, y, .5f, .32f, .05f, -.1f) || El(x, y, .26f, .22f, .58f, 0) && !El(x, y, .05f, .05f, .64f, .05f) || El(x, y, .13f, .15f, .42f, .24f) || Seg(x, y, -.4f, -.2f, -.92f, .1f, .05f) || Seg(x, y, -.2f, -.3f, -.2f, -.5f, .06f) || Seg(x, y, .35f, -.3f, .35f, -.5f, .06f) ? 1 : 0);
            ring = Draw((x, y) => { float d = Mathf.Sqrt(x * x + y * y); return d > .86f && d < .95f ? 1 : 0; }); owl = Draw((x, y) => (El(x, y, .55f, .75f, 0, -.1f) || Seg(x, y, -.4f, .5f, -.48f, .8f, .12f) || Seg(x, y, .4f, .5f, .48f, .8f, .12f)) && !(El(Mathf.Abs(x), y, .19f, .19f, .23f, .22f) && !El(Mathf.Abs(x), y, .08f, .08f, .22f, .22f)) ? 1 : 0);
            fox = Draw((x, y) => El(x, y, .5f, .22f, -.05f, 0) || El(x, y, .22f, .18f, .58f, .2f) || Seg(x, y, .5f, .3f, .48f, .5f, .07f) || Seg(x, y, .65f, .16f, .88f, .1f, .07f) || Seg(x, y, -.45f, .05f, -.95f, .3f, .11f) || Seg(x, y, .28f, -.1f, .32f, -.6f, .07f) || Seg(x, y, -.38f, -.1f, -.4f, -.6f, .07f) ? 1 : 0); branch = Draw((x, y) => Seg(x, y, -.9f, -.25f, .9f, .05f, .12f) || Seg(x, y, .1f, -.05f, .5f, .55f, .08f) || El(x, y, .2f, .12f, .6f, .62f) ? 1 : 0);
            nest = Draw((x, y) => El(x, y, .8f, .5f, 0, -.35f) && y < -.1f || El(Mathf.Abs(x), y, .26f, .34f, .3f, .1f) && !El(Mathf.Abs(x), y, .07f, .07f, .3f, .2f) ? 1 : 0); claw = Draw((x, y) => { for (int i = -1; i < 2; i++) { float q = x - i * .5f; if (Seg(q, y, 0, .7f, .05f, -.2f, .13f) || Seg(q, y, .05f, -.2f, -.1f, -.75f, .07f)) return 1; } return 0; });
        }
        static Color Blink => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18));
        void Senses(OwlRules S, Flier P, float W, float H)
        {
            Vector2 p; float an; Vector3 e = View.transform.position; foreach (var m in S.prey)
            {
                float d = (m.At - e).magnitude, age = Time.time - m.Rang; if (age < 1.5f && m.Sure <= 0) { bool v = Spot(m.RangAt + Vector3.up, W, H, out p, out an); float k = age / 1.5f, r = Mathf.Lerp(10, P.Listening ? 76 : 46, Mathf.Sqrt(k)), al = (1 - k) * (P.Listening ? 1 : .6f); var c = Color.Lerp(new Color(.72f, .84f, 1), Green, m.Heard); c.a = al; if (v) { Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), c, ring); float q = r * .55f; c.a = al * .7f; Box(new Rect(p.x - q, p.y - q, q * 2, q * 2), c, ring); } else Point(p, an, -6, 34, c); }
                if (m.Heard > 0 && m.Heard < 1 && m.Sure <= 0 && Spot(m.At + Vector3.up, W, H, out p, out an)) { Box(new Rect(p.x - 34, p.y + 24, 68, 8), new Color(0, 0, 0, .55f)); Box(new Rect(p.x - 33, p.y + 25, 66 * m.Heard, 6), Green); }
                if (m.Sure > 0 && m != S.Held && m.State != OwlPrey.S.Hidden) { bool v = Spot(m.At + Vector3.up * 3.5f, W, H, out p, out an); bool scared = m.State is OwlPrey.S.Alert or OwlPrey.S.Bolt; if (P.Target != m) Mark(p, an, v, 24, scared ? Warm : Green, Mathf.Clamp01(m.Sure / 3), mouse, d); }
            }
            if (S.Lost) { var y = S.young[0]; float age = Time.time - y.Rang; if (age < 1.5f && !S.Known) { bool v = Spot(y.At, W, H, out p, out an); float k = age / 1.5f, r = Mathf.Lerp(12, P.Listening ? 84 : 52, Mathf.Sqrt(k)); var c = Gold; c.a = (1 - k) * (P.Listening ? 1 : .7f); if (v) { Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), c, ring); r *= .55f; Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), c, ring); } else Point(p, an, -6, 34, c); } } var t = P.Target; if (t && !P.Striking) { bool v = Spot(t.At + Vector3.up * 1.5f, W, H, out p, out an); if (v) { float r = Mathf.Lerp(74, 34, (t.At - e).magnitude / 90); bool bad = t is OwlRaider { State: OwlRaider.S.Rear }; var c = bad ? Blink : Green; Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), c, ring); Box(new Rect(p.x - 15, p.y + r + 2, 30, 30), c, claw); } }
            else if (P.HasPerch && P.State != Flier.S.Landing) { bool v = Spot(P.PerchAt + Vector3.up, W, H, out p, out an); if (v) Mark(p, an, true, 19, Cream, .75f, branch, (P.PerchAt - e).magnitude); }
            if (S.raider.State is OwlRaider.S.Climb or OwlRaider.S.Rear or OwlRaider.S.Slip && t != S.raider) { bool v = Spot(S.raider.Head, W, H, out p, out an); Mark(p, an, v, 30, S.raider.State == OwlRaider.S.Rear ? Blink : Warm, 1, fox, (S.raider.At - e).magnitude); Box(new Rect(p.x - 53, p.y - 56, 106, 13), new Color(0, 0, 0, .6f)); Box(new Rect(p.x - 51, p.y - 54, 102 * S.raider.Part, 9), Warm); }
            if (S.rival.State is OwlRival.S.Sits or OwlRival.S.Flies && t != S.rival) { bool v = Spot(S.rival.At + Vector3.up * 5, W, H, out p, out an); Mark(p, an, v, 28, Warm, 1, owl, (S.rival.At - e).magnitude); }
            var k2 = S.Mark; if (k2.HasValue) { float d = (k2.Value - e).magnitude; if (d > 8) { bool v = Spot(k2.Value, W, H, out p, out an); Mark(p, an, v, 30, Gold, 1, S.Lost ? owl : S.Held ? nest : branch, d); } } if (S.D.step == 5 && S.young[0].Busy) { bool v = Spot(S.young[0].transform.position + Vector3.up * 3, W, H, out p, out an); Mark(p, an, v, 24, Green, .9f, owl, (S.young[0].transform.position - e).magnitude); }
        }
        void OnGUI()
        {
            var S = OwlRules.I; var P = Flier.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .75f), vig); float low = Mathf.Clamp01(1 - S.D.health / .5f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.4f + .12f * Mathf.Sin(Time.time * 5))), vig); if (P.Listening) Box(full, new Color(0, .01f, .04f, .75f), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, P, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 760, 310), dk, soft); Bar(46, H - 66, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); if (P.Stamina < .98f) Bar(346, H - 66, 190, P.Stamina, new Color(.60f, .72f, .50f), "Wings"); if (P.State == Flier.S.Flying) { float q = P.Noise; small.alignment = TextAnchor.MiddleLeft; Text(new Rect(46, H - 132, 400, 30), q > .6f ? "Your wings are loud" : q > .2f ? "The air rushes" : "Silent", small, q > .6f ? Warm : q > .2f ? Gold : Green); }
                if (S.D.step is 2 or 3) for (int i = 0; i < S.Want; i++) Box(new Rect(W - 190 + i * 50, H - 134, 42, 42), i < S.D.fed ? Green : new Color(.5f, .48f, .42f, .6f), mouse); small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.Prompt != null) { Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 700, H - 230, 1400, 44), S.Prompt, mid, Cream); } if (S.Card == null) News(W / 2);
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * .2f - 80, 2000, 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Either stick", "Mouse, W A S D")}   look; you fly where you look\n{a("Right trigger", "Shift")}   beat your wings: faster, higher, and loud\n{a("Left trigger or B", "Ctrl")}   in the air: slow down. On a branch: listen\n{a("A", "Space")}   take off; land on the branch you look at; strike\n{a("Right bumper", "R")}   call your young one\n \nSit on a branch and listen. Rings show where something rustles. Look straight at them\nuntil you know where it is, and glide down without beating your wings.\nA Vulpavus can only be struck while it climbs. When it shows its teeth, wait.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {a("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
