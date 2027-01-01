using UnityEngine;

namespace Prehistoric
{
    // The Hylonomus's screen: life, the tail you still have or not, where the insects are, who is after you, and the way to go.
    public sealed class SwampHud : Paint
    {
        Texture2D leaf, bug, tail, newt, fly, stump, giant, egg;
        protected override void Awake()
        {
            base.Awake(); static bool El(float x, float y, float a, float b, float cx, float cy) => (x - cx) * (x - cx) / (a * a) + (y - cy) * (y - cy) / (b * b) < 1; static bool Seg(float x, float y, float ax, float ay, float bx, float by, float r) { var d = new Vector2(bx - ax, by - ay); var p = new Vector2(x - ax, y - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude < r; }
            leaf = Draw((x, y) => { float w = (1 - y) * .42f * (Mathf.Repeat(y * 4.5f + Mathf.Abs(x) * 1.2f, 1) < .68f ? 1 : .12f); return y > -.85f && y < .95f && Mathf.Abs(x) < Mathf.Max(.05f, y < -.6f ? .05f : w) ? 1 : 0; });
            bug = Draw((x, y) => El(x, y, .34f, .55f, 0, -.1f) && Mathf.Abs(x) > .03f || El(x, y, .2f, .18f, 0, .55f) || Mathf.Abs(Mathf.Abs(x) - .5f) < .3f && Mathf.Abs(Mathf.Repeat(y + .55f - Mathf.Abs(x) * .3f, .38f) - .1f) < .045f && Mathf.Abs(y) < .6f ? 1 : 0);
            tail = Draw((x, y) => { float t = Mathf.InverseLerp(-.9f, .9f, x); return x > -.9f && x < .9f && Mathf.Abs(y - Mathf.Sin(x * 4.2f) * .3f) < Mathf.Lerp(.26f, .02f, t) ? 1 : 0; });
            newt = Draw((x, y) => El(x, y, .5f, .2f, -.05f, 0) || El(x, y, .3f, .2f, .6f, .06f) && !Seg(x, y, .62f, -.02f, .95f, -.02f, .03f) || Seg(x, y, -.45f, 0, -.95f, .14f, .09f) || Seg(x, y, .25f, 0, .32f, -.45f, .08f) || Seg(x, y, -.32f, 0, -.4f, -.45f, .08f) ? 1 : 0);
            fly = Draw((x, y) => Seg(x, y, 0, .5f, 0, -.9f, .07f) || El(x, y, .14f, .2f, 0, .45f) || El(Mathf.Abs(x), y, .46f, .12f, .5f, .38f - Mathf.Abs(x) * .05f) || El(Mathf.Abs(x), y, .44f, .13f, .48f, .06f) ? 1 : 0);
            stump = Draw((x, y) => Mathf.Abs(x) < .42f + Mathf.Max(0, -.45f - y) * .8f && y > -.8f && y < .5f + .18f * Mathf.Sin(x * 13) && !(El(x, y, .2f, .32f, 0, -.62f)) ? 1 : 0); giant = Draw((x, y) => { for (int i = 0; i < 6; i++) { float cx = -.75f + i * .3f, cy = .12f * Mathf.Sin(i * 1.1f); if (El(x, y, .19f, .27f, cx, cy) || Seg(x, y, cx, cy, cx - .06f, cy - .5f, .04f)) return 1; } return 0; }); egg = Draw((x, y) => El(x, y, .5f, .68f, 0, 0) ? 1 : 0);
        }
        static Color Blink => Color.Lerp(new Color(1, .2f, .1f), new Color(1, .8f, .4f), .5f + .5f * Mathf.Sin(Time.time * 18));
        void Senses(SwampRules S, float W, float H)
        {
            Vector2 p; float an; Vector3 e = View.transform.position; var gold = new Color(1, .86f, .55f); float show = Mathf.Clamp01(S.Feeling);
            if (show > 0) { int n = 0; foreach (var m in S.insects) { if (m.eaten) continue; float d = (m.At - e).magnitude; if (d > 55) continue; bool v = Spot(m.At + m.Up * .5f, W, H, out p, out an); if (!v) continue; Mark(p, an, true, Mathf.Lerp(22, 13, d / 55), new Color(.78f, .95f, .55f), show, bug, d); n++; } if (n == 0) { Morsel b = null; float bd = 1e9f; foreach (var m in S.insects) { if (m.eaten) continue; float d = (m.At - e).sqrMagnitude; if (d < bd) { bd = d; b = m; } } if (b) { bool v = Spot(b.At, W, H, out p, out an); Mark(p, an, v, 20, new Color(.78f, .95f, .55f), show, bug, Mathf.Sqrt(bd)); } } }
            foreach (var h in S.hunters) if (h.State is Newt.S.Stalk or Newt.S.Rise or Newt.S.Strike) { bool v = Spot(h.Head + Vector3.up * 1.2f, W, H, out p, out an); Mark(p, an, v, 26, h.State == Newt.S.Stalk ? new Color(1, .66f, .4f) : Blink, 1, newt, (h.Head - e).magnitude); }
            { var h = S.guard; if (h.State is Newt.S.Chase or Newt.S.Door or Newt.S.Look) { bool v = Spot(h.Head + Vector3.up * 1.2f, W, H, out p, out an); Color c = h.State == Newt.S.Look ? Blink : new Color(1, .66f, .4f); Mark(p, an, v, 28, c, 1, newt, (h.Head - e).magnitude); if (h.State == Newt.S.Look) { Box(new Rect(p.x - 53, p.y - 54, 106, 13), new Color(0, 0, 0, .6f)); Box(new Rect(p.x - 51, p.y - 52, 102 * h.Reach, 9), c); } } }
            if (S.fly.isActiveAndEnabled) { var f = S.fly; float d = (f.At - e).magnitude; if (d < 80) { bool warn = f.State is Griffin.S.Spot or Griffin.S.Swoop; bool v = Spot(f.At + Vector3.up * 2.2f, W, H, out p, out an); if (warn || !v) Mark(p, an, v, warn ? 28 : 20, warn ? Blink : new Color(1, .82f, .6f), warn ? 1 : .7f, fly, d); } }
            var k = S.Mark; if (k.HasValue) { float d = (k.Value - e).magnitude; if (d > 4) { bool v = Spot(k.Value, W, H, out p, out an); Mark(p, an, v, 30, gold, 1, S.D.step == 3 && !Scurrier.I.Rides ? giant : S.D.step == 5 ? S.Brought < SwampRules.Lining && !S.Carries ? leaf : egg : stump, d); } }
        }
        void OnGUI()
        {
            var S = SwampRules.I; var P = Scurrier.I; if (Off || !S || !P || Event.current.type != EventType.Repaint) return; View = P.cam; float W = Begin(), H = 1080; var full = new Rect(0, 0, W, H); if (S.HurtT > 0) Box(full, new Color(.55f, .02f, 0, S.HurtT * .75f), vig); float low = Mathf.Clamp01(1 - S.D.health / .5f); if (low > 0 && !S.Ending) Box(full, new Color(.35f, 0, 0, low * (.4f + .12f * Mathf.Sin(Time.time * 5))), vig); if (P.Frozen) Box(full, new Color(.02f, .02f, 0, .4f), vig); if (S.Black > 0) Box(full, new Color(0, 0, 0, S.Black));
            if (S.Black < .5f && !S.Ending)
            {
                Senses(S, W, H); var dk = new Color(0, 0, 0, .55f); Box(new Rect(W - 520, H - 190, 760, 310), dk, soft); Box(new Rect(-240, H - 190, 760, 310), dk, soft); Bar(46, H - 66, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); if (P.Stamina < .98f) { Box(new Rect(46, H - 40, 270, 6), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 270 * P.Stamina, 6), new Color(.75f, .85f, .7f, .85f)); }
                { bool t = S.Tail; var c = t ? new Color(.66f, .86f, .52f) : new Color(1, .62f, .42f); Box(new Rect(360, H - 104, 62, 50), t ? c : new Color(c.r, c.g, c.b, .4f), tail); small.alignment = TextAnchor.MiddleCenter; Text(new Rect(391 - 120, H - 54, 240, 30), t ? "Tail" : $"Tail: eat {S.D.grow}", small, c); }
                if (S.D.step == 0) for (int i = 0; i < SwampRules.Hungry; i++) Box(new Rect(W - 286 + i * 48, H - 130, 40, 40), i < S.D.eaten ? new Color(.78f, .95f, .55f) : new Color(.5f, .48f, .42f, .6f), bug); if (S.D.step == 5 && S.Laid) for (int i = 0; i < S.eggs.Length; i++) Box(new Rect(W - 286 + i * 48, H - 134, 40, 44), i < S.D.eggs ? new Color(.95f, .90f, .78f) : new Color(.4f, .3f, .28f, .5f), egg);
                small.alignment = TextAnchor.MiddleLeft; GoalLine(S.Aim(), W - 46, H - 80);
                if (S.Prompt != null) { Box(new Rect(W / 2 - 430, H - 256, 860, 96), new Color(0, 0, 0, .45f), soft); Text(new Rect(W / 2 - 700, H - 230, 1400, 44), S.Prompt, mid, Cream); } if (S.NoteT > 0 && S.Card == null) { Box(new Rect(W / 2 - 620, 60, 1240, 122), new Color(0, 0, 0, .5f * Mathf.Clamp01(S.NoteT)), soft); Text(new Rect(W / 2 - 640, 80, 1280, 90), S.Note, mid, new Color(Cream.r, Cream.g, Cream.b, Mathf.Clamp01(S.NoteT))); }
            }
            if (S.Card != null && !S.Paused) { if (!S.Summary) Box(new Rect(W / 2 - 1000, H * .2f - 80, 2000, 420), new Color(0, 0, 0, .8f), soft); Text(S.Summary ? new Rect(W / 2 - 860, 150, 1720, 780) : new Rect(W / 2 - 800, H * .2f, 1600, 260), S.Card, card, Cream); }
            if (S.Paused) { Box(full, new Color(0, 0, 0, .88f)); string a(string p, string q) => Pad.N(p, q); Who(W, H, 130); Text(new Rect(W / 2 - 800, 200, 1600, 560), $"{a("Left stick", "W A S D")}   walk, climb, swim\n{a("Right trigger", "Shift")}   run\n{a("Left trigger or B", "Ctrl")}   lie flat and still\n{a("A", "Space")}   jump\n{a("X", "E")}   catch, bite\n{a("Right bumper", "R")}   taste the air for insects\n \nYour claws hold on any bark. The hunters in the water cannot climb.\nIf one catches you, you lose your tail and get away. Without a tail it hurts.\nThe griffinfly does not see you under ferns, and flies over you when you lie flat.", mid, Cream); Text(new Rect(W / 2 - 700, 850, 1400, 60), S.Aim(), mid, new Color(1, .88f, .6f)); Text(new Rect(W / 2 - 800, 780, 1600, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and go to the chapters        {Pad.N("Y", "Q")}   read about the animals", mid, new Color(.8f, .78f, .7f)); }
        }
    }
}
