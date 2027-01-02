using UnityEngine;

namespace Prehistoric
{
    // What both chapters' screens draw with: text with an outline, bars, round marks and arrows to things out of sight. All drawn, no picture files.
    public abstract class Paint : MonoBehaviour
    {
        /// <summary>No text or bars at all: for photographs.</summary>
        public static bool Off;
        public Texture2D[] icons; protected Texture2D w, vig, disc, soft, arrow; protected GUIStyle big, mid, small, card; protected static Camera View;
        protected static readonly Color Cream = new Color(.96f, .92f, .82f);
        protected virtual void Awake()
        {
            PerMetre = 10; w = Texture2D.whiteTexture; vig = new Texture2D(128, 128, TextureFormat.RGBA32, false); disc = new Texture2D(64, 64, TextureFormat.RGBA32, false); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64f; vig.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (d - .45f) / .8f))); } vig.Apply(); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31 - new Vector2(x - 31.5f, y - 31.5f).magnitude))); disc.Apply();
            soft = Draw((x, y) => { float d = x * x + y * y; return d > 1 ? 0 : (1 - d) * (1 - d); }); arrow = Draw((x, y) => x > -.7f && Mathf.Abs(y) < (.8f - x) * .55f ? 1 : 0);
        }
        protected static Texture2D Draw(System.Func<float, float, float> f) { var t = new Texture2D(96, 96, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++) { float a = 0; for (int q = 0; q < 4; q++) a += Mathf.Clamp01(f((x + .25f + q % 2 * .5f) / 48 - 1, (y + .25f + q / 2 * .5f) / 48 - 1)); t.SetPixel(x, y, new Color(1, 1, 1, a / 4)); } t.Apply(); return t; }
        /// <summary>Everything is laid out on a screen 1080 high.</summary>
        protected float Begin() { float k = Screen.height / 1080f; if (small == null) { var f = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "DejaVu Serif", "Arial" }, 32); GUIStyle M(int z, TextAnchor a) => new GUIStyle { font = f, fontSize = z, alignment = a, wordWrap = true }; big = M(40, TextAnchor.MiddleCenter); mid = M(30, TextAnchor.MiddleCenter); small = M(24, TextAnchor.MiddleLeft); card = M(36, TextAnchor.MiddleCenter); } if (Vr.On) { GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / Vr.Wide, k, 1)); return Vr.Wide; } GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); return Screen.width / k; }
        protected static bool Spot(Vector3 at, float W, float H, out Vector2 p, out float ang)
        {
            var c = Vr.On ? Vr.Lens : View; Vector3 q = c.transform.InverseTransformPoint(at); float t = Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad), x = q.x / (t * c.aspect), y = q.y / t; float z = Mathf.Max(Mathf.Abs(q.z), .01f); bool seen = q.z > .1f && Mathf.Abs(x / z) < .9f && y / z < .84f && y / z > -.42f; Vector2 d = new Vector2(x, y) / z;
            if (!seen) { if (q.z < 0) d.y = Mathf.Min(d.y, -.2f) - .4f; float m = Mathf.Max(Mathf.Abs(d.x) / .9f, Mathf.Abs(d.y) / (d.y < 0 ? .40f : .84f)); d /= Mathf.Max(m, 1e-4f); } p = new Vector2((d.x + 1) * .5f * W, (1 - d.y) * .5f * H); ang = Mathf.Atan2(-d.y * H, d.x * W) * Mathf.Rad2Deg; return seen;
        }
        protected void Point(Vector2 p, float ang, float far, float size, Color c) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, ang), Vector3.one); Box(new Rect(far, -size / 2, size, size), c, arrow); GUI.matrix = m; }
        protected void Mark(Vector2 p, float an, bool vis, float r, Color hc, float al, Texture2D icon, float dh)
        {
            hc.a = al; Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), new Color(0, 0, 0, .62f * al), disc); Box(new Rect(p.x - r * .68f, p.y - r * .68f, r * 1.36f, r * 1.36f), hc, icon); if (!vis) Point(p, an, r + 3, 30, hc); small.alignment = TextAnchor.MiddleCenter; bool below = !vis && an > 25 && an < 155; Text(new Rect(p.x - 60, below ? p.y - r - 28 : p.y + r - 1, 120, 28), Metres(dh), small, hc); small.alignment = TextAnchor.MiddleLeft;
        }
        /// <summary>How many units are one metre: 10, except where big animals live in a smaller measure.</summary>
        protected static float PerMetre = 10; protected static string Metres(float units) => PerMetre > 100 ? $"{units / PerMetre * 100:0} cm" : units < 100 && PerMetre == 10 ? $"{units / 10:0.0} m" : $"{units / PerMetre:0} m";
        /// <summary>The news at the top: the newest large, one that was not read yet below it, and how to close them. Once there was time to read it, a message gets smaller and waits a while longer.</summary>
        protected void News(float x)
        {
            float y = 84; int n = 0; var L = Words.Log; for (int i = L.Count - 1; i >= 0 && n < 3; i--)
            {
                var l = L[i]; if (l.shut || l.Age > l.stay || n > 0 && l.Age > l.read * 1.5f) continue; bool large = n == 0 && l.Age < l.read; float a = Mathf.Clamp01(l.Age * 5) * Mathf.Clamp01(l.stay - l.Age) * (large ? 1 : .92f); int sz = small.fontSize; if (Vr.On) small.fontSize = 28; var g = large ? mid : small; g.alignment = TextAnchor.UpperCenter; float wd = large ? 1240 : 1060, h = g.CalcHeight(new GUIContent(l.s), wd), tw = Mathf.Min(wd, g.CalcSize(new GUIContent(l.s)).x);
                Box(new Rect(x - tw / 2 - 130, y - 30, tw + 260, h + 64), new Color(0, 0, 0, .62f * a), soft); Box(new Rect(x - tw / 2 - 60, y - 14, tw + 120, h + 28), new Color(0, 0, 0, .35f * a), soft); Text(new Rect(x - wd / 2, y, wd, h + 4), l.s, g, new Color(Cream.r, Cream.g, Cream.b, a)); small.fontSize = sz; y += h + 14; n++;
            }
            mid.alignment = TextAnchor.MiddleCenter; if (n > 0) { small.alignment = TextAnchor.UpperCenter; int z = small.fontSize; small.fontSize = Vr.On ? 26 : 20; if (Vr.On) { y += 8; Box(new Rect(x - 260, y - 22, 520, 66), new Color(0, 0, 0, .6f), soft); } Text(new Rect(x - 300, y - 4, 600, 32), $"{Pad.N("Press the right stick", "Tab")}: close", small, new Color(1, .84f, .52f, .95f)); small.fontSize = z; } small.alignment = TextAnchor.MiddleLeft;
        }
        (string animal, string name, string when, string head) who;
        /// <summary>The top of the pause screen: which animal you are, when it lived, the name of the chapter; in the corner the version of the game.</summary>
        protected void Who(float W, float H, float y)
        {
            { var c = small.alignment; small.alignment = TextAnchor.MiddleRight; Text(new Rect(W - 540, 56, 500, 32), $"{Pad.N("X", "E")}: read the messages again", small, new Color(1, .84f, .52f)); small.alignment = c; } if (Vr.On) { var l = Vr.Lines(); for (int i = 0; i < l.Length; i++) Text(new Rect(40, 22 + i * 34, 620, 32), l[i], small, new Color(1, .84f, .52f)); }
            if (who.animal == null) who = Title.Who(Chapters.AsCat ? "Cat" : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); if (who.animal == null) { Text(new Rect(W / 2 - 500, y, 1000, 60), "PRIMAL LEGACY", big, Cream); return; }
            var a = mid.alignment; mid.alignment = TextAnchor.MiddleCenter; Text(new Rect(W / 2 - 700, y - 96, 1400, 60), "You are " + (who.animal == "A single cell" ? "a single cell" : who.animal == "Woolly mammoth" ? "a woolly mammoth" : who.animal == "Cave lion" ? "a cave lion" : who.animal), big, Cream); Text(new Rect(W / 2 - 700, y - 34, 1400, 40), $"{who.name}, {who.when}", mid, new Color(1, .84f, .52f)); Text(new Rect(W / 2 - 700, y + 6, 1400, 36), "Chapter: " + who.head, mid, new Color(.80f, .77f, .70f)); mid.alignment = a;
            var b = small.alignment; small.alignment = TextAnchor.MiddleRight; Text(new Rect(W - 440, 22, 400, 32), "Primal Legacy " + GameVersion.Version, small, new Color(.7f, .68f, .62f)); small.alignment = b;
        }
        protected void Box(Rect r, Color c, Texture2D t = null) { if (t && t == vig && !Edge(ref c, ref t)) return; if (Vr.On && !t && Vr.Takes(r, c)) return; if (Vr.On && t && t == soft && c.maxColorComponent < .05f) c.a = Mathf.Min(.95f, c.a * 1.6f); /* light words must stand out from snow and sky in the headset too */ GUI.color = c; GUI.DrawTexture(r, t ? t : w); GUI.color = Color.white; }
        /// <summary>Dan does not want the sides of the picture darkened. Only a wound, hunger and fire still colour them on the screen; in the headset a wound or fire tints everything lightly, nothing ever closes in.</summary>
        static bool Edge(ref Color c, ref Texture2D t) { if (c.maxColorComponent < .3f) return false; if (!Vr.On) return true; if (c.maxColorComponent < .5f) return false; c.a *= .3f; t = null; return c.a > .01f; }
        protected void Text(Rect r, string s, GUIStyle g, Color c) { if (Vr.On && g.wordWrap && (r.x < 40 || r.xMax > Vr.Wide - 40) && Mathf.Abs(r.center.x - Vr.Wide / 2) < 4) { r.x = 50; r.width = Vr.Wide - 100; } /* the sheet in the headset is narrower than a screen: more lines instead of cut ends */ if (g == card) { float ch = g.CalcHeight(new GUIContent(s), r.width); if (ch > r.height) { r.y -= (ch - r.height) / 2; r.height = ch; } Words.Seen(s); if (Words.Waits(s)) { var m = mid.alignment; mid.alignment = TextAnchor.MiddleCenter; Text(new Rect(r.x, r.yMax + 8, r.width, 44), $"{Pad.N("A", "Space")}   carry on", mid, new Color(1, .84f, .52f)); mid.alignment = m; } } g.normal.textColor = new Color(0, 0, 0, c.a * .3f); for (int i = 0; i < 8; i++) { var o = r; float a = i * .7854f, w = i % 2 == 0 ? 1.6f : 2.6f; o.x += Mathf.Cos(a) * w; o.y += Mathf.Sin(a) * w + .6f; GUI.Label(o, s, g); } g.normal.textColor = c; GUI.Label(r, s, g); }
        protected void Bar(float x, float y, float wd, float v, Color c, string n) { Box(new Rect(x, y, wd, 16), new Color(0, 0, 0, .45f)); Box(new Rect(x + 2, y + 2, (wd - 4) * Mathf.Clamp01(v), 12), c); Text(new Rect(x, y - 27, 200, 26), n, small, new Color(.96f, .92f, .82f, .9f)); }
        /// <summary>What to do now, bottom right, readable on bright ground too.</summary>
        protected void GoalLine(string s, float right, float y, Color? c = null)
        {
            if (string.IsNullOrEmpty(s)) return; float n = small.CalcSize(new GUIContent(s)).x; Box(new Rect(right - n - 60, y - 22, n + 120, 78), new Color(0, 0, 0, .62f), soft); Box(new Rect(right - n - 40, y - 8, n + 80, 50), new Color(0, 0, 0, .5f), soft); var was = small.alignment; small.alignment = TextAnchor.MiddleRight; Text(new Rect(right - n - 40, y, n + 40, 34), s, small, c ?? new Color(1, .90f, .66f)); small.alignment = was;
        }
        /// <summary>Cards side by side, one of them chosen.</summary>
        protected void Cards(string head, (string name, string what)[] t, int at, float W, float H)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .6f)); Text(new Rect(W / 2 - 700, 210, 1400, 60), head, big, Cream); int n = t.Length; float cw = 440, gap = 36, x = W / 2 - (n * cw + (n - 1) * gap) / 2;
            for (int i = 0; i < n; i++) { bool on = i == at; var r = new Rect(x + i * (cw + gap), on ? 370 : 385, cw, 270); if (on) Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(1, .84f, .45f, .95f)); Box(r, on ? new Color(.17f, .13f, .08f, 1) : new Color(.08f, .07f, .05f, .92f)); Text(new Rect(r.x + 20, r.y + 34, cw - 40, 60), t[i].name, big, on ? new Color(1, .88f, .55f) : Cream); Text(new Rect(r.x + 34, r.y + 110, cw - 68, 130), t[i].what, mid, Cream); }
            Text(new Rect(W / 2 - 700, 720, 1400, 50), $"{Pad.N("Left stick or D-pad", "Left and right arrow")}   choose        {Pad.N("A", "Space")}   take it", mid, Cream);
        }
    }
}
