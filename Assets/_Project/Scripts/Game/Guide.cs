using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prehistoric
{
    // The animal guide, over the chapter page or over a pause screen. What is known, what scientists think and what the game made up always stand apart.
    // The text is Resources/guide.json (researched, with sources); new text or pictures: Tools/make_guide.py.
    public sealed class Guide : Paint
    {
        [System.Serializable] public sealed class Source { public string title, url; }
        [System.Serializable] public sealed class Entry { public string id, name, kind, when, where, size; public string[] known, guessed, madeUp; public Source[] sources; }
        [System.Serializable] sealed class Book { public Entry[] animals; }
        // the animal you play in each chapter, in the order of the guide; the others of a chapter follow it
        static readonly Dictionary<string, string> Own = new Dictionary<string, string> { { "Cell", "first-cell" }, { "River", "tiktaalik" }, { "Swamp", "hylonomus" }, { "Burrow", "thrinaxodon" }, { "Forest", "cimolodon" }, { "Rex", "tyrannosaurus" }, { "Canopy", "teilhardina" }, { "Owl", "primoptynx" }, { "Stream", "indohyus" }, { "Estuary", "ambulocetus" }, { "Sea", "dorudon" }, { "Giant", "basilosaurus" }, { "Mega", "megalodon" }, { "Glide", "maiopatagium" }, { "Ape", "ekembo" }, { "Valley", "australopithecus" }, { "Cat", "dinofelis" }, { "Lake", "homo-erectus" }, { "Ice", "homo-sapiens" }, { "Mammoth", "woolly-mammoth" }, { "Lion", "cave-lion" }, { "Gorgon", "inostrancevia" }, { "Dawn", "haikouichthys" } };
        static Guide me; static int shut = -1; public static Entry[] All { get; private set; } public static bool Up => me != null || shut == Time.frameCount || Messages.Up; public static int At => me ? me.at : -1;
        readonly List<(string text, int i)> rows = new List<(string, int)>(); readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); int at; float top, held, wheel; bool stick; Rect list;

        /// <summary>For the chapters: true as long as the guide is open. Y on the pause screen opens it.</summary>
        public static bool Over(bool paused) { if (Up) return true; Words.Tick(paused); if (paused && Pad.Use) { Messages.Open(); return true; } if (!paused || !Pad.Eat) return false; Open(Chapters.AsCat ? "Cat" : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); return true; }
        public static void Open(string scene) { if (me) return; me = new GameObject("Guide").AddComponent<Guide>(); me.at = Mathf.Max(0, System.Array.FindIndex(All, e => Own.TryGetValue(scene, out var id) && e.id == id)); me.top = -1; Sfx.Play("pickup", .4f); }
        static void Close() { if (!me) return; shut = Time.frameCount; var g = me; me = null; Destroy(g.gameObject); }
        protected override void Awake()
        {
            float per = PerMetre; base.Awake(); PerMetre = per; if (All == null) All = JsonUtility.FromJson<Book>(Resources.Load<TextAsset>("guide").text).animals;
            for (int i = 0; i < All.Length; i++) { foreach (var o in Own) if (o.Value == All[i].id && o.Key != "Cat") rows.Add((Title.Who(o.Key).name, -1)); rows.Add((All[i].name, i)); }
        }
        void OnDestroy() { foreach (var t in new[] { vig, disc, soft, arrow }) Destroy(t); if (me == this) me = null; }
        void Go(int d) { int n = Mathf.Clamp(at + d, 0, All.Length - 1); if (n != at) { at = n; Sfx.Play("pickup", .3f); } }
        int Chapter(int from, int d) { for (int i = from + d; i >= 0 && i < All.Length; i += d) if (Own.ContainsValue(All[i].id)) return i; return from; }
        void Update()
        {
            int x = Pad.Pick, y = Pad.Level; var mv = Pad.Move; if (mv.magnitude < .4f) { stick = false; held = 0; } else if (mv.magnitude > .6f) { held += Time.unscaledDeltaTime; if (!stick || held > .4f) { if (stick) held -= .11f; stick = true; if (Mathf.Abs(mv.x) > Mathf.Abs(mv.y)) x = (int)Mathf.Sign(mv.x); else y = (int)Mathf.Sign(mv.y); } }
            if (y != 0) Go(-y); else if (x != 0) Go(Chapter(at, x) - at);
            if (!Pad.Scripted && Mouse.current != null && Cursor.visible) { float k = Screen.height / 1080f; var m = Mouse.current.position.ReadValue() / k; m.y = 1080 - m.y; float s = Mouse.current.scroll.ReadValue().y; if (s != 0) Go(s > 0 ? -1 : 1); if (Mouse.current.leftButton.wasPressedThisFrame && list.Contains(m)) { int r = Mathf.FloorToInt((m.y - list.y) / Row + top); if (r >= 0 && r < rows.Count && rows[r].i >= 0) Go(rows[r].i - at); } }
            if (Pad.Back || Pad.Eat || Pad.Pause) Close();
        }
        const float Row = 33; static readonly Color Know = new Color(.60f, .86f, .52f), Think = new Color(1, .80f, .42f), Made = new Color(.96f, .58f, .50f), Soft = new Color(.76f, .73f, .66f);
        void Line(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft) { int z = small.fontSize; small.fontSize = size; small.alignment = a; small.normal.textColor = c; GUI.Label(r, s, small); small.fontSize = z; small.alignment = TextAnchor.MiddleLeft; }
        float Wide(string s, int size) { int z = small.fontSize; small.fontSize = size; float w = small.CalcSize(new GUIContent(s)).x; small.fontSize = z; return w; }
        float Tall(string s, int size, float wide) { int z = small.fontSize; small.fontSize = size; float h = small.CalcHeight(new GUIContent(s), wide - 6); small.fontSize = z; return h; }
        void OnGUI()
        {
            GUI.depth = -100; /* on every event, or the pause screen is drawn over it */ if (Event.current.type != EventType.Repaint) return; float W = Begin(), H = 1080; var e = All[at]; Box(new Rect(0, 0, W, H), new Color(.035f, .045f, .04f)); float L = Mathf.Min(330, W * .21f), mx = 44;
            // the list, the chosen one kept in the middle
            list = new Rect(mx, 96, L, 27 * Row); int row = rows.FindIndex(q => q.i == at), show = 27; top = Mathf.Clamp(row - show / 2, 0, Mathf.Max(0, rows.Count - show)); Line(new Rect(mx, 34, L + 60, 46), "Animal guide", 34, new Color(1, .88f, .55f));
            for (int j = 0; j < show && (int)top + j < rows.Count; j++) { var (s, i) = rows[(int)top + j]; var r = new Rect(mx, list.y + j * Row, L, Row); if (i == at) Box(new Rect(r.x - 10, r.y, r.width + 10, r.height), new Color(.34f, .26f, .11f)); int z = i < 0 ? 20 : 23; while (z > 17 && Wide(s, z) > L - 26) z--; Line(new Rect(r.x + (i < 0 ? 0 : 22), r.y, L, Row), s, z, i < 0 ? new Color(.62f, .74f, .58f) : i == at ? Color.white : Cream * .88f, TextAnchor.MiddleLeft); }
            if (top > 0) Point(new Vector2(mx + L - 14, list.y + 16), -90, -11, 22, Soft); if (top + show < rows.Count) Point(new Vector2(mx + L - 14, list.yMax - 16), 90, -11, 22, Soft); Box(new Rect(mx + L + 18, 40, 2, H - 120), new Color(1, 1, 1, .12f));
            // the animal
            float x0 = mx + L + 48, wide = W - x0 - 48, pw = Mathf.Min(434, wide * .36f), ph = pw / 1.4f; if (!pics.TryGetValue(e.id, out var pic)) pics[e.id] = pic = Resources.Load<Texture2D>("Guide/" + e.id); if (pic) GUI.DrawTexture(new Rect(x0, 40, pw, ph), pic, ScaleMode.StretchToFill);
            float tx = x0 + pw + 34, tw = W - 48 - tx, ty = 36; Line(new Rect(tx, ty, tw, 60), e.name, 42, Cream); ty += Tall(e.name, 42, tw) + 2; Line(new Rect(tx, ty, tw, 60), e.kind, 26, new Color(1, .84f, .52f)); ty += Tall(e.kind, 26, tw) + 14;
            foreach (var (n, v) in new[] { ("When", e.when), ("Where", e.where), ("Size", e.size) }) { Line(new Rect(tx, ty, 90, 40), n, 23, Soft); Line(new Rect(tx + 90, ty, tw - 90, 120), v, 23, Cream); ty += Tall(v, 23, tw - 90) + 8; }
            // three columns that are never mixed
            var col = new[] { ("What we know", "From bones, tracks and measurements", e.known, Know), ("What scientists think", "Good guesses. They may turn out wrong", e.guessed, Think), ("What the game made up", "To make a good story. Not science", e.madeUp, Made) };
            float y0 = Mathf.Max(40 + ph, ty) + 26, cw = (wide - 48) / 3, src = 66 + 30 * Mathf.Ceil(e.sources.Length / 2f), room = H - 56 - src - (y0 + 92); int fs = 24; while (fs > 18 && col.Max(c => c.Item3.Sum(s => Tall(s, fs, cw - 56) + 13)) > room) fs--; Fits = col.Max(c => c.Item3.Sum(s => Tall(s, fs, cw - 56) + 13)) <= room; Small = fs;
            for (int c = 0; c < 3; c++)
            {
                var (head, sub, items, hue) = col[c]; float cx = x0 + c * (cw + 24); Box(new Rect(cx, y0, cw, 92 + room), new Color(hue.r, hue.g, hue.b, .07f)); Box(new Rect(cx, y0, cw, 4), hue); Line(new Rect(cx + 18, y0 + 14, cw - 30, 40), head, 28, hue); Line(new Rect(cx + 18, y0 + 50, cw - 30, 30), sub, 19, Soft); float iy = y0 + 92;
                foreach (var s in items) { Box(new Rect(cx + 18, iy + fs * .45f, 10, 10), hue, disc); float h = Tall(s, fs, cw - 56); Line(new Rect(cx + 40, iy, cw - 56, h + 4), s, fs, Cream); iy += h + 13; }
            }
            // where it comes from
            float sy = y0 + 92 + room + 14; Line(new Rect(x0, sy, 400, 28), "Where this comes from", 20, Soft); for (int i = 0; i < e.sources.Length; i++) Line(new Rect(x0 + i % 2 * (wide / 2), sy + 28 + i / 2 * 30, wide / 2 - 16, 28), Short(e.sources[i], wide / 2 - 16), 19, new Color(.70f, .78f, .86f));
            Line(new Rect(mx, H - 50, W - 2 * mx, 34), $"{Pad.N("Up, down", "Up, down")}: another animal     {Pad.N("Left, right", "Left, right")}: another chapter     {Pad.N("B", "Esc")}: back", 22, Soft, TextAnchor.MiddleRight);
        }
        public static bool Fits; public static int Small;
        string Short(Source s, float wide) { string site = new System.Uri(s.url).Host; if (site.StartsWith("www.")) site = site.Substring(4); string t = s.title; int z = small.fontSize; small.fontSize = 19; while (t.Length > 8 && small.CalcSize(new GUIContent(t + ", " + site)).x > wide) t = t.TrimEnd('.').Substring(0, t.TrimEnd('.').Length - 1) + "..."; small.fontSize = z; return t + ", " + site; }
    }
}
