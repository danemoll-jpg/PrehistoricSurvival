using UnityEngine;

namespace Prehistoric
{
    // Quiet screen: food and wounds bottom left, what is in the cheeks, one prompt, one line of news. Nothing else over the picture.
    public sealed class Hud : MonoBehaviour
    {
        public Texture2D[] icons; Texture2D w, vig, disc; GUIStyle big, mid, small, card; float show = 1;
        void Awake()
        { w = Texture2D.whiteTexture; vig = new Texture2D(128, 128, TextureFormat.RGBA32, false); disc = new Texture2D(64, 64, TextureFormat.RGBA32, false); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64f; vig.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (d - .45f) / .8f))); } vig.Apply(); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31 - new Vector2(x - 31.5f, y - 31.5f).magnitude))); disc.Apply(); }
        void Box(Rect r, Color c, Texture2D t = null) { GUI.color = c; GUI.DrawTexture(r, t ? t : w); GUI.color = Color.white; }
        void Text(Rect r, string s, GUIStyle g, Color c) { var o = r; o.x += 1.5f; o.y += 1.5f; g.normal.textColor = new Color(0, 0, 0, c.a * .75f); GUI.Label(o, s, g); g.normal.textColor = c; GUI.Label(r, s, g); }
        void OnGUI()
        {
            var S = Survival.I; if (!S || Event.current.type != EventType.Repaint) return; float k = Screen.height / 1080f; if (small == null) { var f = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "DejaVu Serif", "Arial" }, 32); GUIStyle M(int z, TextAnchor a) => new GUIStyle { font = f, fontSize = z, alignment = a, wordWrap = true }; big = M(40, TextAnchor.MiddleCenter); mid = M(30, TextAnchor.MiddleCenter); small = M(24, TextAnchor.MiddleLeft); card = M(36, TextAnchor.MiddleCenter); }
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 1080; Color cream = new Color(.96f, .92f, .82f);
            if (S.HurtT > 0) Box(new Rect(0, 0, W, H), new Color(.55f, .02f, 0, S.HurtT * .75f), vig); float low = Mathf.Clamp01(1 - S.D.health / .4f); if (low > 0) Box(new Rect(0, 0, W, H), new Color(.35f, 0, 0, low * (.35f + .12f * Mathf.Sin(Time.time * 5))), vig); var rp = S.raptor; if (rp && rp.Alert > .25f) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, rp.Alert * .55f), vig); if (Climber.I.Frozen) Box(new Rect(0, 0, W, H), new Color(0, .02f, 0, .45f), vig);
            if (S.Black > 0) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, S.Black));
            if (S.Black < .5f)
            {
                Bar(46, H - 66, 270, S.D.food, S.Hungry ? new Color(.95f, .45f, .2f) : new Color(.86f, .68f, .30f), "Food"); Bar(46, H - 112, 270, S.D.health, new Color(.72f, .20f, .16f), "Life"); if (Climber.I.Stamina < .98f) { Box(new Rect(46, H - 40, 270, 5), new Color(0, 0, 0, .4f)); Box(new Rect(46, H - 40, 270 * Climber.I.Stamina, 5), new Color(.75f, .85f, .7f, .85f)); }
                for (int i = 0; i < Survival.Cheeks; i++) { var r = new Rect(350 + i * 62, H - 96, 54, 54); Box(r, i < S.Mouth.Count ? new Color(.80f, .74f, .60f, .55f) : new Color(0, 0, 0, .34f), disc); if (i < S.Mouth.Count && icons != null && icons[(int)S.Mouth[i]]) { r = new Rect(r.x + 5, r.y + 5, 44, 44); GUI.DrawTexture(r, icons[(int)S.Mouth[i]]); } }
                float hr = Daylight.I.hour; string tm = hr < 5.6f || hr > 19.9f ? "Night" : hr < 9 ? "Morning" : hr < 15 ? "Day" : hr < 18 ? "Afternoon" : "Dusk"; var rs = new Rect(W - 420, H - 118, 374, 34); small.alignment = TextAnchor.MiddleRight; Text(rs, $"Day {S.D.day}   {tm}", small, cream); rs.y += 38; Text(rs, $"Store {S.D.stored} of {S.Need}", small, S.D.stored >= S.Need ? new Color(.75f, .9f, .6f) : cream); small.alignment = TextAnchor.MiddleLeft;
                if (S.Prompt != null) Text(new Rect(W / 2 - 500, H - 230, 1000, 44), S.Prompt, mid, cream); if (S.NoteT > 0) Text(new Rect(W / 2 - 600, 96, 1200, 50), S.Note, mid, new Color(cream.r, cream.g, cream.b, Mathf.Clamp01(S.NoteT)));
            }
            if (S.Card != null) Text(new Rect(W / 2 - 700, H * .26f, 1400, 240), S.Card, card, cream);
            if (S.Paused) { Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .72f)); string a(string p, string q) => Pad.N(p, q); Text(new Rect(W / 2 - 500, 190, 1000, 60), "PREHISTORIC SURVIVAL", big, cream); Text(new Rect(W / 2 - 600, 300, 1200, 430), $"{a("Left stick", "W A S D")}   walk and climb any bark\n{a("Right trigger", "Shift")}   run\n{a("A", "Space")}   jump, far when you run\n{a("Left trigger or B", "Ctrl")}   freeze: very hard to notice\n{a("X", "E")}   take, store, sleep\n{a("Y", "Q")}   eat", mid, cream); Text(new Rect(W / 2 - 600, 770, 1200, 60), $"{a("Start", "Esc")}   carry on        {a("View", "F10")}   save and quit", mid, new Color(.8f, .78f, .7f)); }
        }
        void Bar(float x, float y, float wd, float v, Color c, string n) { Box(new Rect(x, y, wd, 16), new Color(0, 0, 0, .45f)); Box(new Rect(x + 2, y + 2, (wd - 4) * Mathf.Clamp01(v), 12), c); Text(new Rect(x, y - 27, 200, 26), n, small, new Color(.96f, .92f, .82f, .9f)); }
    }
}
