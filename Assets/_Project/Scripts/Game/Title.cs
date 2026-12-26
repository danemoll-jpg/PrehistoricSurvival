using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The first page: Dan's poster, and on it the animal to be. The light falls on the chosen one. In the order the animals lived; a save is picked up where it was left.
    public sealed class Title : Paint
    {
        public Texture2D poster, stream, mouth, sea, valley, cat; int at; float t; string go; bool first;
        [System.Serializable] sealed class Peek { public int day, night, eaten; public bool done; public int strength; public bool ended; }
        readonly Peek[] pk = new Peek[N]; const int N = 10; static readonly string[] Scene = { "Cell", "River", "Burrow", "Forest", "Canopy", "Stream", "Estuary", "Sea", "Valley", "Cat" }; static Peek Look(string f) { try { f = Path.Combine(Chapters.Folder, f); return File.Exists(f) ? JsonUtility.FromJson<Peek>(File.ReadAllText(f)) : null; } catch { return null; } }
        void Start()
        {
            Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; var c = GameArgs.Value("-chapter"); if (!asked && (c != null || GameArgs.Has("-psCheck") && !GameArgs.Has("-title"))) { asked = true; Chapters.Open(c == "cell" ? "Cell" : c == "river" ? "River" : c == "burrow" ? "Burrow" : c == "canopy" ? "Canopy" : c == "stream" ? "Stream" : c == "estuary" ? "Estuary" : c == "sea" ? "Sea" : c == "valley" ? "Valley" : c == "cat" ? "Cat" : c == "ape" ? "Ape" : "Forest"); return; } asked = true;
            pk[0] = Look("cell.json"); pk[1] = Look("river.json"); pk[2] = Look("burrow.json"); pk[3] = Look("save.json"); pk[4] = Look("canopy.json"); pk[5] = Look("stream.json"); pk[6] = Look("estuary.json"); pk[7] = Look("sea.json"); pk[8] = Look("valley.json"); pk[9] = Look("cat.json"); at = System.Array.IndexOf(Scene, Chapters.Last); if (at < 0) at = pk[3] != null && !Chapters.RiverDone && pk[1] == null ? 3 : Chapters.RiverDone ? 2 : Chapters.CellDone ? 1 : 0; if (GameArgs.Has("-title") && GameArgs.Has("-psCheck")) StartCoroutine(Test());
        }
        static bool asked;
        System.Collections.IEnumerator Test() { Pad.Scripted = true; yield return new WaitForSeconds(2); int was = at; for (int i = 1; i <= N; i++) { yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Chapters.Folder, $"{i:00}_title.jpg"), x.EncodeToJPG(92)); if (i < N) { int old = at; Pad.SPick = 1; yield return null; yield return null; was = at == old ? -9 : was; yield return new WaitForSeconds(1.2f); } } bool ok = was >= 0; File.WriteAllText(Path.Combine(Chapters.Folder, "report.txt"), (ok ? "ok    " : "FAIL  ") + "choose a chapter\n" + (ok ? "ALL OK" : "1 FAILED")); Application.Quit(); }
        void Update()
        {
            t += Time.unscaledDeltaTime; if (go != null) { if (t > .25f) { var g = go; go = null; Chapters.Open(g); } return; } int d = Pad.Pick + Pad.Flick; if (d != 0) { at = (at + (d > 0 ? 1 : N - 1)) % N; Sfx.Play("pickup", .4f); }
            if (t > .4f && (Pad.Jump || Pad.Use)) { go = Scene[at]; t = 0; Sfx.Play("grown", .6f); } if (Pad.Quit) Application.Quit();
        }
        // Where the animals are on the poster (1672 x 941), how far the light around each reaches, and where its name goes.
        // The single cell is not on the poster: it is drawn into the water beside the fish, far larger than life.
        // The stream is not on it either, until its animal has its own picture: a round look into the chapter's own forest.
        static readonly Vector2 Drop1 = Ball(0), Pond = Ball(1), Bay = Ball(2), Open = Ball(3), Plain = Ball(4), Rocks = Ball(5); static Vector2 Ball(int i) => new Vector2(640 + 128 * i, 838); Texture2D glass;
        protected override void Awake()
        {
            base.Awake(); glass = new Texture2D(192, 192, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; Vector2 K(float a, float r) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; for (int y = 0; y < 192; y++) for (int x = 0; x < 192; x++)
            {
                var p = new Vector2(x - 95.5f, y - 95.5f) / 92f; float ang = Mathf.Atan2(p.y, p.x), m = p.magnitude / (1 - .035f * (1 + Mathf.Sin(ang * 3 + 1))); if (m > 1.03f) { glass.SetPixel(x, y, Color.clear); continue; } float rim = Mathf.Pow(Mathf.Clamp01(m), 7); Color c = Color.Lerp(new Color(.30f, .52f, .40f, .42f), new Color(.86f, 1, .84f, .92f), rim); void In(Vector2 at, float r, Color k) { float d = (p - at).magnitude / r; if (d < 1) c = Color.Lerp(c, Color.Lerp(k * 1.25f, k * .6f, d) + new Color(0, 0, 0, 1), Mathf.Clamp01((1 - d) * 5) * .9f); }
                In(new Vector2(-.12f, .02f), .36f, new Color(.50f, .36f, .62f)); In(K(.4f, .62f), .15f, new Color(1, .45f, .18f)); In(K(2.5f, .64f), .13f, new Color(1, .45f, .18f)); In(K(4.6f, .60f), .15f, new Color(1, .45f, .18f)); In(K(5.5f, .52f), .12f, new Color(.62f, .78f, .30f)); In(K(1.5f, .62f), .11f, new Color(.62f, .78f, .30f)); float sp = Mathf.Clamp01(1 - (p - new Vector2(-.42f, .50f)).magnitude / .16f); c = Color.Lerp(c, new Color(1, 1, .95f, 1), sp * .8f); c.a *= Mathf.Clamp01((1.03f - m) * 30); glass.SetPixel(x, y, c);
            }
            glass.Apply();
        }
        static readonly (Vector2 at, Vector2 r, Vector2 name)[] On = { (Drop1, new Vector2(100, 94), new Vector2(640, 758)), (new Vector2(335, 765), new Vector2(350, 165), new Vector2(330, 622)), (new Vector2(1385, 762), new Vector2(255, 165), new Vector2(1385, 622)), (new Vector2(765, 440), new Vector2(320, 200), new Vector2(700, 612)), (new Vector2(1480, 390), new Vector2(230, 190), new Vector2(1450, 548)), (Pond, new Vector2(100, 94), new Vector2(768, 758)), (Bay, new Vector2(100, 94), new Vector2(896, 758)), (Open, new Vector2(100, 94), new Vector2(1024, 758)), (Plain, new Vector2(100, 94), new Vector2(1152, 758)), (Rocks, new Vector2(100, 94), new Vector2(1270, 758)) }; readonly Texture2D[] shade = new Texture2D[N]; readonly float[] near = new float[N]; bool lit;
        Texture2D Shade(int i)
        {
            if (shade[i]) return shade[i]; const int w = 209, h = 118; var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float X = x * 8 + 4, Y = 941 - (y * 8 + 4), d = new Vector2((X - On[i].at.x) / On[i].r.x, (Y - On[i].at.y) / On[i].r.y).magnitude, v = Mathf.SmoothStep(0, 1, (d - .8f) / .75f) * Mathf.SmoothStep(.12f, 1, (Y - 190) / 150); px[x + y * w] = new Color32(6, 7, 5, (byte)(v * 178)); }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(); return shade[i] = t;
        }
        readonly System.Collections.Generic.Dictionary<Texture2D, Texture2D> rounds = new System.Collections.Generic.Dictionary<Texture2D, Texture2D>(); Texture2D plain; Texture2D Round(Texture2D from)
        {
            if (from ? rounds.ContainsKey(from) : plain) return from ? rounds[from] : plain; const int n = 256; var o = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var rt = RenderTexture.GetTemporary(n, n, 0); if (from) { float a = from.height / (float)from.width; Graphics.Blit(from, rt, new Vector2(a, 1), new Vector2((1 - a) / 2, 0)); var was = RenderTexture.active; RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, n, n), 0, 0); RenderTexture.active = was; } RenderTexture.ReleaseTemporary(rt);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { Color c = from ? o.GetPixel(x, y) : Color.white; c.a = Mathf.Clamp01(127 - new Vector2(x - 127.5f, y - 127.5f).magnitude); o.SetPixel(x, y, c); } o.Apply(); if (from) rounds[from] = o; else plain = o; return o;
        }
        /// <summary>The family tree above the plate: one line to the first mammals, then the way into the trees and the way back to the sea.</summary>
        void Tree(float x, float y, float w)
        {
            Box(new Rect(x - 5, y, w + 10, 138), new Color(.05f, .05f, .035f, .86f)); var g = new Color(.89f, .72f, .41f, .85f); Vector2 At(int i) => i < 4 ? new Vector2(x + 40 + i * 78, y + 70) : i == 8 ? new Vector2(x + 427, y + 30) : i == 9 ? new Vector2(x + 365, y + 68) : new Vector2(x + 365 + Mathf.Max(0, i - 5) * 62, y + (i == 4 ? 30 : 106)); void Line(Vector2 a, Vector2 b) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg), Vector3.one); Box(new Rect(0, -1.5f, (b - a).magnitude, 3), g); GUI.matrix = m; }
            for (int i = 0; i < 3; i++) Line(At(i), At(i + 1)); Line(At(3), At(4)); Line(At(3), At(5)); for (int i = 5; i < 7; i++) Line(At(i), At(i + 1)); Line(At(4), At(8)); Line(At(3), At(9)); for (int i = 0; i < N; i++) { var p = At(i); float r = i == at ? 15 : 9; Box(new Rect(p.x - r - 3, p.y - r - 3, r * 2 + 6, r * 2 + 6), g, disc); Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), i == at ? new Color(1, .86f, .5f) : new Color(.16f, .14f, .09f), disc); }
            var dim = new Color(.75f, .72f, .64f); small.alignment = TextAnchor.MiddleLeft; Text(new Rect(x + 457, y + 12, 270, 36), "Into the trees and down", small, at is 4 or 8 ? new Color(1, .86f, .5f) : dim); Text(new Rect(x + 395, y + 50, 300, 36), "Hunters on land", small, at == 9 ? new Color(1, .86f, .5f) : dim); Text(new Rect(At(7).x + 30, y + 88, 200, 36), "Back to the sea", small, at is >= 5 and < 8 ? new Color(1, .86f, .5f) : dim);
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; float W = Begin(), H = 1080, k = Mathf.Max(W / 1672, H / 941), ox = (W - 1672 * k) / 2, oy = (H - 941 * k) / 2; var full = new Rect(ox, oy, 1672 * k, 941 * k); Vector2 P(Vector2 q) => new Vector2(ox + q.x * k, oy + q.y * k);
            for (int i = 0; i < N; i++) near[i] = !lit ? i == at ? 1 : 0 : Mathf.MoveTowards(near[i], i == at ? 1 : 0, Time.unscaledDeltaTime * 4); lit = true; if (poster) GUI.DrawTexture(full, poster); else Box(new Rect(0, 0, W, H), Color.black); { var q = P(Drop1); float z = 60 * k * (1 + .02f * Mathf.Sin(t * 1.4f)); Box(new Rect(q.x - z, q.y - z, z * 2, z * 2), Color.white, glass); foreach (var (pic, at0) in new[] { (stream, Pond), (mouth, Bay), (sea, Open), (valley, Plain), (cat, Rocks) }) if (pic) { q = P(at0); z = 62 * k; Box(new Rect(q.x - z - 4, q.y - z - 4, z * 2 + 8, z * 2 + 8), new Color(.89f, .72f, .41f, .9f), Round(null)); Box(new Rect(q.x - z, q.y - z, z * 2, z * 2), Color.white, Round(pic)); } } for (int i = 0; i < N; i++) if (near[i] > 0) Box(full, new Color(1, 1, 1, near[i]), Shade(i));
            string[] nm = { "A single cell", "Tiktaalik", "Thrinaxodon", "Cimolodon", "Teilhardina", "Indohyus", "Ambulocetus", "Dorudon", "Australopithecus", "Dinofelis" }, head = { "BEFORE THE ANIMALS", "OUT OF THE WATER", "AFTER THE GREAT DYING", "UNDER THE GIANTS", "THROUGH THE TREETOPS", "BACK TO THE WATER", "THE WALKING WHALE", "NO WAY BACK TO THE LAND", "ON TWO FEET", "THE CAT IN THE GRASS" }, when = { "Almost 2 billion years ago", "375 million years ago", "251 million years ago", "66 million years ago", "56 million years ago", "48 million years ago", "48 million years ago", "37 million years ago", "3.2 million years ago", "3.2 million years ago" }, what = { "You are one cell, and you are hungry.\nSwallow, split, and learn to hold on.", "You are a fish that can do push-ups.\nThe river is drying up. Hunt, grow strong, and walk.", "Almost everything has died. No rain falls.\nDig, grow fat, and sleep through the drought.", "You are small enough to fit in a hand.\nFill the store, raise your young, last the winter.", "You are a primate no bigger than a mouse.\nLeap through the night to where it is still green.", "The size of a cat, and the first step to a whale.\nWhen the eagle comes, go under water.", "Three metres long, only the eyes above the water.\nLie still, lunge, and hold on.", "A true whale in the open sea, with your family.\nDrive the fish, leap, and beware of the giant.", "An ape that walks upright, slow and small.\nStay with the group. Something is in the grass.", "The same valley, seen by the cat.\nYour cubs are hungry, and the apes throw stones." };
            for (int i = 0; i < N; i++) { if (i != at && i is 0 or >= 5) continue; var q = P(On[i].name); q.x = Mathf.Clamp(q.x, 170, W - 170); Text(new Rect(q.x - 200, q.y - 25, 400, 50), nm[i], i == at && i > 0 && i < 5 ? big : mid, i == at ? new Color(1, .86f, .5f) : new Color(.75f, .72f, .64f)); }
            // the plate stands on the side where it does not cover the chosen animal
            float bw = 730, bx = at is 2 or >= 4 ? 55 : W - bw - 55, by = 735; for (int i = 0; i < 3; i++) Box(new Rect(bx - 5 + i * 2, by - 5 + i * 2, bw + 10 - i * 4, 300 - i * 4), i == 0 ? new Color(.89f, .72f, .41f, .8f) : new Color(.05f, .05f, .035f, i == 1 ? 1 : .0f)); var k0 = pk[at]; string how = k0 == null ? "Not started" : k0.done && at != 3 || at == 3 && Chapters.ForestDone ? "Finished" : at == 0 ? "Begun" : at == 4 ? $"Night {k0.night}" : $"Day {k0.day}";
            Tree(bx, by - 150, bw);
            Text(new Rect(bx, by + 14, bw, 50), head[at], big, new Color(1, .88f, .55f)); Text(new Rect(bx, by + 68, bw, 36), when[at] + "   ·   " + how, mid, new Color(.8f, .77f, .68f)); Text(new Rect(bx + 20, by + 112, bw - 40, 90), what[at], mid, Cream);
            Text(new Rect(bx, by + 228, bw, 40), go != null ? "One moment" : $"{Pad.N("Left stick", "Arrows")}  choose      {Pad.N("A", "Space")}  play      {Pad.N("View", "F10")}  quit", mid, new Color(.8f, .77f, .68f)); if (go != null) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, Mathf.Clamp01(t * 3)));
        }
    }
}
