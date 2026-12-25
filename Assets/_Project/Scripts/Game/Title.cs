using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The first page: Dan's poster, and on it the animal to be. The light falls on the chosen one. In the order the animals lived; a save is picked up where it was left.
    public sealed class Title : Paint
    {
        public Texture2D poster; int at; float t; string go; bool first;
        [System.Serializable] sealed class Peek { public int day, night; public bool done; public int strength; public bool ended; }
        readonly Peek[] pk = new Peek[N]; const int N = 4; static readonly string[] Scene = { "River", "Burrow", "Forest", "Canopy" }; static Peek Look(string f) { try { f = Path.Combine(Chapters.Folder, f); return File.Exists(f) ? JsonUtility.FromJson<Peek>(File.ReadAllText(f)) : null; } catch { return null; } }
        void Start()
        {
            Cursor.lockState = GameArgs.Has("-psCheck") ? CursorLockMode.None : CursorLockMode.Locked; var c = GameArgs.Value("-chapter"); if (!asked && (c != null || GameArgs.Has("-psCheck") && !GameArgs.Has("-title"))) { asked = true; Chapters.Open(c == "river" ? "River" : c == "burrow" ? "Burrow" : c == "canopy" ? "Canopy" : "Forest"); return; } asked = true;
            pk[0] = Look("river.json"); pk[1] = Look("burrow.json"); pk[2] = Look("save.json"); pk[3] = Look("canopy.json"); at = System.Array.IndexOf(Scene, Chapters.Last); if (at < 0) at = pk[2] != null && !Chapters.RiverDone && pk[0] == null ? 2 : Chapters.RiverDone ? 1 : 0; if (GameArgs.Has("-title") && GameArgs.Has("-psCheck")) StartCoroutine(Test());
        }
        static bool asked;
        System.Collections.IEnumerator Test() { Pad.Scripted = true; yield return new WaitForSeconds(2); int was = at; for (int i = 1; i <= N; i++) { yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Chapters.Folder, $"0{i}_title.jpg"), x.EncodeToJPG(92)); if (i < N) { int old = at; Pad.SPick = 1; yield return null; yield return null; was = at == old ? -9 : was; yield return new WaitForSeconds(1.2f); } } bool ok = was >= 0; File.WriteAllText(Path.Combine(Chapters.Folder, "report.txt"), (ok ? "ok    " : "FAIL  ") + "choose a chapter\n" + (ok ? "ALL OK" : "1 FAILED")); Application.Quit(); }
        void Update()
        {
            t += Time.unscaledDeltaTime; if (go != null) { if (t > .25f) { var g = go; go = null; Chapters.Open(g); } return; } int d = Pad.Pick + Pad.Flick; if (d != 0) { at = (at + (d > 0 ? 1 : N - 1)) % N; Sfx.Play("pickup", .4f); }
            if (t > .4f && (Pad.Jump || Pad.Use)) { go = Scene[at]; t = 0; Sfx.Play("grown", .6f); } if (Pad.Quit) Application.Quit();
        }
        // Where the animals are on the poster (1672 x 941), how far the light around each reaches, and where its name goes.
        static readonly (Vector2 at, Vector2 r, Vector2 name)[] On = { (new Vector2(335, 765), new Vector2(350, 165), new Vector2(330, 622)), (new Vector2(1385, 762), new Vector2(255, 165), new Vector2(1385, 622)), (new Vector2(765, 440), new Vector2(320, 200), new Vector2(700, 612)), (new Vector2(1480, 390), new Vector2(230, 190), new Vector2(1450, 548)) }; readonly Texture2D[] shade = new Texture2D[N]; readonly float[] near = new float[N]; bool lit;
        Texture2D Shade(int i)
        {
            if (shade[i]) return shade[i]; const int w = 209, h = 118; var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float X = x * 8 + 4, Y = 941 - (y * 8 + 4), d = new Vector2((X - On[i].at.x) / On[i].r.x, (Y - On[i].at.y) / On[i].r.y).magnitude, v = Mathf.SmoothStep(0, 1, (d - .8f) / .75f) * Mathf.SmoothStep(.12f, 1, (Y - 190) / 150); px[x + y * w] = new Color32(6, 7, 5, (byte)(v * 178)); }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(); return shade[i] = t;
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; float W = Begin(), H = 1080, k = Mathf.Max(W / 1672, H / 941), ox = (W - 1672 * k) / 2, oy = (H - 941 * k) / 2; var full = new Rect(ox, oy, 1672 * k, 941 * k); Vector2 P(Vector2 q) => new Vector2(ox + q.x * k, oy + q.y * k);
            for (int i = 0; i < N; i++) near[i] = !lit ? i == at ? 1 : 0 : Mathf.MoveTowards(near[i], i == at ? 1 : 0, Time.unscaledDeltaTime * 4); lit = true; if (poster) GUI.DrawTexture(full, poster); else Box(new Rect(0, 0, W, H), Color.black); for (int i = 0; i < N; i++) if (near[i] > 0) Box(full, new Color(1, 1, 1, near[i]), Shade(i));
            string[] nm = { "Tiktaalik", "Thrinaxodon", "Cimolodon", "Teilhardina" }, head = { "OUT OF THE WATER", "AFTER THE GREAT DYING", "UNDER THE GIANTS", "THROUGH THE TREETOPS" }, when = { "375 million years ago", "251 million years ago", "66 million years ago", "56 million years ago" }, what = { "You are a fish that can do push-ups.\nThe river is drying up. Hunt, grow strong, and walk.", "Almost everything has died. No rain falls.\nDig, grow fat, and sleep through the drought.", "You are small enough to fit in a hand.\nFill the store, raise your young, last the winter.", "You are a primate no bigger than a mouse.\nLeap through the night to where it is still green." };
            for (int i = 0; i < N; i++) { var q = P(On[i].name); q.x = Mathf.Clamp(q.x, 170, W - 170); Text(new Rect(q.x - 200, q.y - 25, 400, 50), nm[i], i == at ? big : mid, i == at ? new Color(1, .86f, .5f) : new Color(.75f, .72f, .64f)); }
            // the plate stands on the side where it does not cover the chosen animal
            float bw = 730, bx = at is 1 or 3 ? 55 : W - bw - 55, by = 735; for (int i = 0; i < 3; i++) Box(new Rect(bx - 5 + i * 2, by - 5 + i * 2, bw + 10 - i * 4, 300 - i * 4), i == 0 ? new Color(.89f, .72f, .41f, .8f) : new Color(.05f, .05f, .035f, i == 1 ? 1 : .0f)); var k0 = pk[at]; string how = k0 == null ? "Not started" : k0.done && at != 2 || at == 2 && Chapters.ForestDone ? "Finished" : at == 3 ? $"Night {k0.night}" : $"Day {k0.day}";
            Text(new Rect(bx, by + 14, bw, 50), head[at], big, new Color(1, .88f, .55f)); Text(new Rect(bx, by + 68, bw, 36), when[at] + "   ·   " + how, mid, new Color(.8f, .77f, .68f)); Text(new Rect(bx + 20, by + 112, bw - 40, 90), what[at], mid, Cream);
            Text(new Rect(bx, by + 228, bw, 40), go != null ? "One moment" : $"{Pad.N("Left stick", "Arrows")}  choose      {Pad.N("A", "Space")}  play      {Pad.N("View", "F10")}  quit", mid, new Color(.8f, .77f, .68f)); if (go != null) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, Mathf.Clamp01(t * 3)));
        }
    }
}
