using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prehistoric
{
    // The first page: Dan's poster, and under it the way of life as one path of pictures. The first four are the same for everybody, then it splits: on top the way to people, below it the way back to the sea,
    // and the cat, which lives in the same valley as the upright ape. The card on the right never moves; it tells about the chosen chapter. Works the same with controller, keyboard and mouse.
    public sealed class Title : Paint
    {
        public Texture2D poster, stream, mouth, sea, valley, cat, ape, lake, ice, swamp, owl, giant, mammoth; int at; float t; string go;
        [System.Serializable] sealed class Peek { public int day, night, stage; public bool done, ended; }
        sealed class Page { public string scene, file, name, head, animal, when, what; public float col; public int row; /* 0 before the split, -1 above, 1 below, 2 beside the way: the coal swamp, the T. rex, 3 over it: the owl, 4 over the painter: the mammoth */ public int from = -1; public Peek save; public bool done; }
        const int N = 18; static Page C(string scene, string file, float col, int row, int from, string name, string head, string animal, string when, string what) => new Page { scene = scene, file = file, col = col, row = row, from = from, name = name, head = head, animal = animal, when = when, what = what };
        readonly Page[] pg = Pages(); static Page[] Pages() => new[]
        {
            C("Cell", "cell.json", 0, 0, -1, "First cell", "BEFORE THE ANIMALS", "A single cell", "almost 2 billion years ago", "You are one cell, and you are hungry.\nSwallow, split, and learn to hold on."),
            C("River", "river.json", 1, 0, 0, "Walking fish", "OUT OF THE WATER", "Tiktaalik", "375 million years ago", "You are a fish that can do push-ups. The river is drying up. Hunt, grow strong, and walk."),
            C("Burrow", "burrow.json", 2, 0, 1, "Burrow digger", "AFTER THE GREAT DYING", "Thrinaxodon", "251 million years ago", "Almost everything has died. No rain falls.\nDig, grow fat, and sleep through the drought."),
            C("Forest", "save.json", 3, 0, 2, "Forest mammal", "UNDER THE GIANTS", "Cimolodon", "66 million years ago", "You are small enough to fit in a hand. Fill the store, raise your young, last the winter."),
            C("Canopy", "canopy.json", 4, -1, 3, "Tree leaper", "THROUGH THE TREETOPS", "Teilhardina", "56 million years ago", "You are a primate no bigger than a mouse. Leap through the night to where it is still green."),
            C("Stream", "stream.json", 4, 1, 3, "Stream diver", "BACK TO THE WATER", "Indohyus", "48 million years ago", "The size of a cat, and the first step to a whale. When the eagle comes, go under water."),
            C("Estuary", "estuary.json", 5, 1, 5, "Walking whale", "THE WALKING WHALE", "Ambulocetus", "48 million years ago", "Three to four metres long, only its eyes show.\nLie still, lunge, and hold on."),
            C("Sea", "sea.json", 6, 1, 6, "Whale", "NO WAY BACK TO THE LAND", "Dorudon", "37 million years ago", "A true whale in the open sea, with your family.\nDrive the fish, leap, and beware of the giant."),
            C("Valley", "valley.json", 6, -1, 10, "Upright ape", "ON TWO FEET", "Australopithecus", "3.2 million years ago", "An ape that walks upright, slow and small.\nStay with the group. Something is in the grass."),
            C("Cat", "cat.json", 8, 1, 8, "Sabre-tooth cat", "THE CAT IN THE GRASS", "Dinofelis", "3.2 million years ago", "The same valley, seen by the cat.\nYour cubs are hungry, and the apes throw stones."),
            C("Ape", "ape.json", 5, -1, 4, "Early ape", "HAND OVER HAND", "Ekembo", "18 million years ago", "You are an early ape with strong hands.\nThin branches bend, and a volcano smokes."),
            C("Lake", "lake.json", 7, -1, 8, "Fire keeper", "KEEPERS OF THE FIRE", "Homo erectus", "1 million years ago", "You are tall, and you can run all day.\nMake a hand axe, and bring the fire home."),
            C("Ice", "ice.json", 8, -1, 11, "Cave painter", "THE PAINTED CAVE", "Homo sapiens", "36,000 years ago", "People like us, in the cold of the Ice Age.\nHunt, make fire, and leave your hand on a wall."),
            C("Rex", "rex.json", 2.5f, 2, 3, "T. rex", "THE BIGGEST BITE", "Tyrannosaurus rex", "66 million years ago", "The same forest, seen from far above.\nHunt with your half-grown young one."),
            C("Swamp", "swamp.json", 1.5f, 2, 1, "First reptile", "THE COAL SWAMP", "Hylonomus", "318 million years ago", "You are a small reptile among giants with many legs.\nFind a dry hollow for your eggs."),
            C("Owl", "owl.json", 3, 3, 4, "Early owl", "WINGS IN THE DARK", "Primoptynx", "55 million years ago", "You are an owl with the feet of a hawk.\nListen, glide without a sound, and feed your young."),
            C("Giant", "giant.json", 7, 1, 7, "Giant whale", "THE HUNTER OF WHALES", "Basilosaurus", "37 million years ago", "The same sea, seen by the giant.\nYou are sixteen metres long, and your calf is hungry."),
            C("Mammoth", "mammoth.json", 8, 4, 12, "Mammoth", "THE OLD MOTHER", "Woolly mammoth", "36,000 years ago", "The painted valley, seen by the mammoth.\nLead your herd, and guard the calf."),
        };
        /// <summary>Who you are in a chapter, for its pause screen.</summary>
        public static (string animal, string name, string when, string head) Who(string scene) { foreach (var p in Pages()) if (p.scene == scene) return (p.animal, p.name, p.when, p.head); return default; }
        /// <summary>To the right, always the next one: along the top to people, then the way back to the sea, then the cat.</summary>
        static readonly int[] Line = { 0, 1, 14, 2, 3, 13, 4, 15, 10, 8, 11, 12, 17, 5, 6, 7, 16, 9 }; int last = -1; /* the one the Continue button opens */ bool lastNew;
        bool Going(int i) => pg[i].save != null && !pg[i].save.done && !pg[i].save.ended;
        string How(int i) { var p = pg[i]; if (!Going(i)) return p.done ? "Finished" : "Not started"; return i == 0 || i is 13 or 14 or 16 or 17 ? "Begun" : i == 15 ? $"Night {Mathf.Max(1, p.save.day)}" : i == 4 ? $"Night {Mathf.Max(1, p.save.night)}" : $"Day {Mathf.Max(1, p.save.day)}"; }
        string Press(int i) => Going(i) ? "Continue" : pg[i].done ? "Play again" : "Play";
        static bool asked;
        void Start()
        {
            var c = GameArgs.Value("-chapter"); bool test = GameArgs.Has("-psCheck"); Cursor.lockState = CursorLockMode.None; if (!test) Cursor.visible = false; if (!asked && (c != null || test && !GameArgs.Has("-title"))) { asked = true; Chapters.Open(pg.Select(p => p.scene).FirstOrDefault(s => s.ToLowerInvariant() == c) ?? "Forest"); return; } asked = true;
            if (test && GameArgs.Has("-saves")) { void Put(string f, string s) => File.WriteAllText(Path.Combine(Chapters.Folder, f), s); Put("legacy.json", "{\"last\":\"Estuary\",\"cellDone\":true,\"riverDone\":true,\"burrowDone\":true,\"forestDone\":true,\"streamDone\":true}"); Put("cell.json", "{\"done\":true}"); Put("river.json", "{\"done\":true,\"day\":5}"); Put("save.json", "{\"day\":3}"); Put("estuary.json", "{\"day\":3}"); Put("canopy.json", "{\"night\":2}"); } // a player in the middle of it, for the pictures
            foreach (var p in pg) { try { string f = Path.Combine(Chapters.Folder, p.file); p.save = File.Exists(f) ? JsonUtility.FromJson<Peek>(File.ReadAllText(f)) : null; } catch { p.save = null; } }
            bool[] d = { Chapters.CellDone, Chapters.RiverDone, Chapters.BurrowDone, Chapters.ForestDone, Chapters.CanopyDone, Chapters.StreamDone, Chapters.MouthDone, Chapters.SeaDone, Chapters.ValleyDone, Chapters.CatDone, Chapters.ApeDone, Chapters.LakeDone, Chapters.IceDone, Chapters.RexDone, Chapters.SwampDone, Chapters.OwlDone, Chapters.GiantDone, Chapters.MammothDone }; for (int i = 0; i < N; i++) pg[i].done = d[i] || pg[i].save != null && pg[i].save.done;
            int was = System.Array.FindIndex(pg, p => p.scene == Chapters.Last); if (was < 0) was = System.Array.FindIndex(pg, p => p.save != null && !p.save.done && !p.save.ended); if (was >= 0) { last = was; if (!Going(was) && pg[was].done) { int k = System.Array.IndexOf(Line, was); for (int i = 1; i < N; i++) { int j = Line[(k + i) % N]; if (!pg[j].done) { last = j; lastNew = !Going(j); break; } } } } at = last < 0 ? 0 : last;
            if (test) StartCoroutine(Test());
        }
        // ---- choosing
        float held, hush; bool stick; Vector2 mouseWas; bool mouse;
        void Choose(int i) { if (i < 0 || i == at) return; at = i; Sfx.Play("pickup", .4f); }
        int Side(int d) { int k = System.Array.IndexOf(Line, at); if (d > 0) return k + 1 < N ? Line[k + 1] : -1; return pg[at].from == 8 && at == 9 ? 16 : pg[at].from; }
        int Over(int d)
        {   // up and down: to the other row, the one nearest in the picture
            var p = pg[at]; if (p.row == 3) return d > 0 ? -1 : 4; if (p.row == 4) return d > 0 ? -1 : 12; if (at == 12 && d > 0) return 17; if (at == 4 && d > 0) return 15; if (p.row == 2) return d > 0 ? p.from : -1; if (p.row == 0) return d > 0 ? 4 : at < 2 ? 14 : 13; int want = d > 0 ? -1 : 1; if (p.row == want) return -1; int b = -1; for (int i = 0; i < N; i++) if (pg[i].row == want && (b < 0 || Mathf.Abs(pg[i].col - p.col) < Mathf.Abs(pg[b].col - p.col))) b = i; return b;
        }
        void Play(int i) { if (go != null) return; at = i; go = pg[i].scene; t = 0; Sfx.Play("grown", .6f); }
        void Update()
        {
            t += Time.unscaledDeltaTime; hush -= Time.unscaledDeltaTime; if (go != null) { if (t > .25f) { var g = go; go = null; Cursor.visible = true; Chapters.Open(g); } return; }
            if (Guide.Up) return; int x = Pad.Pick, y = Pad.Level; var mv = Pad.Move; bool push = mv.magnitude > .6f; if (!push) { if (mv.magnitude < .4f) { stick = false; held = 0; } } else { held += Time.unscaledDeltaTime; if (!stick || held > .45f) { if (stick) held -= .17f; stick = true; if (Mathf.Abs(mv.x) >= Mathf.Abs(mv.y)) x = (int)Mathf.Sign(mv.x); else y = (int)Mathf.Sign(mv.y); } }
            if (x != 0) Choose(Side(x)); else if (y != 0) Choose(Over(y)); if (x != 0 || y != 0) { hush = 0; mouse = false; }
            float k = Screen.height / 1080f, W = Screen.width / k; if (Mouse.current != null && !Pad.Scripted) { Vector2 m = Mouse.current.position.ReadValue(); m = new Vector2(m.x / k, 1080 - m.y / k); if ((m - mouseWas).magnitude > 2) { if (t > .3f) { hush = 4; mouse = true; } mouseWas = m; } Cursor.visible = hush > 0; if (Mouse.current.leftButton.wasPressedThisFrame && t > .3f) { hush = 4; mouse = true; Click(m, W); } }
            if (t > .4f && Pad.Eat && last >= 0) Play(last); else if (t > .4f && Pad.Use) Guide.Open(pg[at].scene); else if (t > .4f && Pad.Jump) Play(at); if (Pad.Quit) Application.Quit();
        }
        /// <summary>A click on a picture chooses it, a second one plays it; the buttons do what they say.</summary>
        void Click(Vector2 m, float W) { if (Button(W).Contains(m)) { Play(at); return; } var pl = Plate(W); if (m.y > pl.yMax - 46 && pl.Contains(m)) { Guide.Open(pg[at].scene); return; } if (last >= 0 && last != at && Again.Contains(m)) { Play(last); return; } int i = Under(m, W); if (i == at) Play(at); else Choose(i); }
        int Under(Vector2 m, float W) { for (int i = 0; i < N; i++) if ((At(i, W) - m).magnitude < 62) return i; return -1; }
        // ---- where everything is, on a screen 1080 high
        static float CardW(float W) => Mathf.Clamp(W * .285f, 440, 560); static Rect Plate(float W) => new Rect(W - CardW(W) - 45, 500, CardW(W), 540); static Rect Button(float W) { var p = Plate(W); return new Rect(p.x + 40, p.yMax - 108, p.width - 80, 58); } static readonly Rect Again = new Rect(45, 560, 560, 56);
        Vector2 At(int i, float W) { float step = (Plate(W).x - 40 - 110 - 62) / 8; return new Vector2(110 + pg[i].col * step, pg[i].row == 0 ? 816 : pg[i].row < 0 ? 724 : pg[i].row == 2 ? 984 : pg[i].row == 3 ? 672 : pg[i].row == 4 ? 560 : 908); }
        // ---- pictures
        Texture2D glass, plain, tick, fade; readonly Texture2D[] round = new Texture2D[N]; readonly float[] near = new float[N]; bool lit; static readonly Color Gold = new Color(.89f, .72f, .41f), Bright = new Color(1, .86f, .5f), Dim = new Color(.80f, .77f, .68f), Dark = new Color(.05f, .05f, .035f), Leaf = new Color(.45f, .72f, .32f);
        /// <summary>Which part of which picture shows the animal: the middle and half the width, in pixels of the picture.</summary>
        (Texture2D pic, Vector2 mid, float r) Part(int i) => i switch { 1 => (poster, new Vector2(500, 715), 110), 2 => (poster, new Vector2(1290, 715), 110), 3 => (poster, new Vector2(870, 345), 130), 4 => (poster, new Vector2(1475, 395), 110), 5 => (stream, new Vector2(330, 260), 250), 6 => (mouth, new Vector2(370, 265), 260), 7 => (sea, new Vector2(320, 300), 300), 8 => (valley, new Vector2(230, 175), 172), 9 => (cat, new Vector2(300, 260), 230), 10 => (ape, new Vector2(330, 300), 270), 11 => (lake, new Vector2(370, 250), 225), 12 => (ice, new Vector2(370, 200), 190), 13 => (poster, new Vector2(480, 296), 104), 14 => (swamp, new Vector2(850, 370), 230), 15 => (owl, new Vector2(640, 360), 300), 16 => (giant, new Vector2(430, 400), 270), 17 => (mammoth, new Vector2(770, 275), 250), _ => (null, Vector2.zero, 1) };
        /// <summary>The height of the eyes in the wide picture on the card.</summary>
        static readonly float[] Eyes = { 0, 690, 690, 340, 385, 265, 265, 290, 125, 235, 245, 225, 195, 268, 345, 360, 395, 225 };
        protected override void Awake()
        {
            base.Awake(); glass = new Texture2D(192, 192, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; Vector2 K(float a, float r) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; for (int y = 0; y < 192; y++) for (int x = 0; x < 192; x++)
            {
                var p = new Vector2(x - 95.5f, y - 95.5f) / 92f; float ang = Mathf.Atan2(p.y, p.x), m = p.magnitude / (1 - .035f * (1 + Mathf.Sin(ang * 3 + 1))); if (m > 1.03f) { glass.SetPixel(x, y, Color.clear); continue; } float rim = Mathf.Pow(Mathf.Clamp01(m), 7); Color c = Color.Lerp(new Color(.30f, .52f, .40f, .42f), new Color(.86f, 1, .84f, .92f), rim); void In(Vector2 at, float r, Color k) { float d = (p - at).magnitude / r; if (d < 1) c = Color.Lerp(c, Color.Lerp(k * 1.25f, k * .6f, d) + new Color(0, 0, 0, 1), Mathf.Clamp01((1 - d) * 5) * .9f); }
                In(new Vector2(-.12f, .02f), .36f, new Color(.50f, .36f, .62f)); In(K(.4f, .62f), .15f, new Color(1, .45f, .18f)); In(K(2.5f, .64f), .13f, new Color(1, .45f, .18f)); In(K(4.6f, .60f), .15f, new Color(1, .45f, .18f)); In(K(5.5f, .52f), .12f, new Color(.62f, .78f, .30f)); In(K(1.5f, .62f), .11f, new Color(.62f, .78f, .30f)); float sp = Mathf.Clamp01(1 - (p - new Vector2(-.42f, .50f)).magnitude / .16f); c = Color.Lerp(c, new Color(1, 1, .95f, 1), sp * .8f); c.a *= Mathf.Clamp01((1.03f - m) * 30); glass.SetPixel(x, y, c);
            }
            glass.Apply(); tick = Draw((x, y) => { float L(Vector2 a, Vector2 b) { var p = new Vector2(x, y); float u = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return (p - a - (b - a) * u).magnitude; } return Mathf.Min(L(new Vector2(-.5f, .0f), new Vector2(-.12f, -.38f)), L(new Vector2(-.12f, -.38f), new Vector2(.52f, .42f))) < .13f ? 1 : 0; });
            fade = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) fade.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (1 - y / 63f) * 1.9f))); fade.Apply();
        }
        Texture2D Round(int i)
        {   // i < 0: just a white disc
            if (i < 0 ? plain : round[i]) return i < 0 ? plain : round[i]; const int n = 256; var o = new Texture2D(n, n, TextureFormat.RGBA32, false, true /* else the page draws it one brightness curve too dark */) { wrapMode = TextureWrapMode.Clamp }; var (pic, c0, r) = i < 0 ? (null, Vector2.zero, 1) : Part(i); if (pic) { var rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(pic, rt, new Vector2(2 * r / pic.width, 2 * r / pic.height), new Vector2((c0.x - r) / pic.width, 1 - (c0.y + r) / pic.height)); var was = RenderTexture.active; RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, n, n), 0, 0); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { Color c = pic ? o.GetPixel(x, y) : Color.white; c.a = Mathf.Clamp01(127 - new Vector2(x - 127.5f, y - 127.5f).magnitude); o.SetPixel(x, y, c); } o.Apply(); if (i < 0) plain = o; else round[i] = o; return o;
        }
        void Stroke(Vector2 a, Vector2 b, float w, Color c) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg), Vector3.one); Box(new Rect(0, -w / 2, (b - a).magnitude, w), c); GUI.matrix = m; }
        void Disc(Vector2 p, float r, Color c, Texture2D pic = null) => Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), c, pic ? pic : Round(-1));
        void Frame(Rect r, Color edge, Color fill) { Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), edge); Box(r, fill); }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Guide.Up) return; float W = Begin(), H = 1080, k = Mathf.Max(W / 1672, H / 941); Box(new Rect(0, 0, W, H), Color.black); if (poster) GUI.DrawTexture(new Rect((W - 1672 * k) / 2, (H - 941 * k) / 2, 1672 * k, 941 * k), poster); Box(new Rect(0, 430, W, H - 430), new Color(.03f, .035f, .025f, .88f), fade); for (int i = 0; i < N; i++) near[i] = !lit ? i == at ? 1 : 0 : Mathf.MoveTowards(near[i], i == at ? 1 : 0, Time.unscaledDeltaTime * 6); lit = true;
            int over = mouse && hush > 0 ? Under(mouseWas, W) : -1; bool overPlay = mouse && hush > 0 && Button(W).Contains(mouseWas), overLast = mouse && hush > 0 && Again.Contains(mouseWas);
            // the path: bright as far as it leads to the chosen one
            var way = new HashSet<int>(); for (int i = at; i >= 0; i = pg[i].from) way.Add(i); foreach (bool on in new[] { false, true }) for (int i = 1; i < N; i++) if (way.Contains(i) == on) { Stroke(At(pg[i].from, W), At(i, W), on ? 7 : 5, on ? Bright : new Color(.55f, .46f, .28f)); }
            for (int i = 0; i < N; i++)
            {
                var p = At(i, W); float s = Mathf.SmoothStep(0, 1, near[i]), r = Mathf.Lerp(44, 54, s) + (i == over ? 3 : 0); if (s > 0) Box(new Rect(p.x - r * 1.9f, p.y - r * 1.9f, r * 3.8f, r * 3.8f), new Color(1, .82f, .45f, .55f * s), soft); Disc(p, r + 4 + s * 2, Color.Lerp(i == over ? Gold : new Color(.55f, .46f, .28f), Bright, s)); Disc(p, r, new Color(.10f, .16f, .12f)); float b = Mathf.Lerp(i == over ? 1 : .90f, 1, s); Disc(p, i == 0 ? r * .94f : r, new Color(b, b, b), i == 0 ? glass : Round(i));
                if (pg[i].done) { var q = p + new Vector2(r * .72f, -r * .72f); Disc(q, 16, Dark); Disc(q, 13.5f, Leaf); Box(new Rect(q.x - 11, q.y - 11, 22, 22), Color.white, tick); } else if (Going(i)) { var q = p + new Vector2(r * .72f, -r * .72f); Disc(q, 14, Dark); Disc(q, 11, Bright); }
                small.alignment = TextAnchor.UpperCenter; float nw = At(1, W).x - At(0, W).x - 10; Text(new Rect(p.x - nw / 2, p.y + r + 5, nw, 62), pg[i].name, small, Color.Lerp(i == over ? Cream : Dim, Bright, s));
            }
            small.alignment = TextAnchor.MiddleLeft; float sx = At(4, W).x - 40; Text(new Rect(sx, 634, 400, 34), "The way to people", small, way.Contains(4) && at != 9 ? Bright : Dim); Text(new Rect(sx, 1034, 400, 34), "The way back to the sea", small, way.Contains(5) ? Bright : Dim); small.alignment = TextAnchor.MiddleCenter; Text(new Rect(At(9, W).x - 130, 1034, 260, 34), "In the ape's valley", small, at == 9 ? Bright : Dim);
            if (last >= 0 && last != at) { Frame(Again, overLast ? Bright : Gold, overLast ? new Color(.20f, .16f, .08f) : Dark); mid.alignment = TextAnchor.MiddleCenter; Text(Again, $"{Pad.N("Y", "Q")}   {(lastNew ? "Next" : "Continue")}: {pg[last].name}{(Going(last) ? ", " + How(last) : "")}", mid, overLast ? Bright : Cream); }
            // the card
            { var c = Plate(W); var a = pg[at]; Frame(c, Gold, Dark); float ph = 190; var pr = new Rect(c.x, c.y, c.width, ph); var (pic, m, r) = Part(at); if (pic) { float hw = pic == poster ? r * 1.6f : pic.width / 2f, cx = Mathf.Clamp(m.x, hw, pic.width - hw), hh = hw * ph / c.width, cy = Mathf.Clamp(Eyes[at], hh, pic.height - hh); GUI.DrawTextureWithTexCoords(pr, pic, new Rect((cx - hw) / pic.width, 1 - (cy + hh) / pic.height, 2 * hw / pic.width, 2 * hh / pic.height)); } else { Box(pr, new Color(.10f, .22f, .17f)); Box(new Rect(pr.center.x - 260, pr.y, 520, ph), new Color(.35f, .60f, .45f, .5f), soft); Box(new Rect(pr.center.x - 68, pr.center.y - 68, 136, 136), Color.white, glass); } Box(new Rect(c.x, c.y + ph, c.width, 3), Gold);
                big.fontSize = c.width < 520 ? 32 : 36; Text(new Rect(c.x, c.y + ph + 10, c.width, 46), a.head, big, new Color(1, .88f, .55f)); big.fontSize = 40; small.alignment = TextAnchor.MiddleCenter; Text(new Rect(c.x, c.y + ph + 56, c.width, 32), a.animal + ", " + a.when, small, Dim); int z = mid.fontSize; mid.fontSize = 26; Text(new Rect(c.x + 22, c.y + ph + 92, c.width - 44, 96), a.what, mid, Cream); mid.fontSize = z;
                string how = How(at); Text(new Rect(c.x, c.y + ph + 192, c.width, 32), Going(at) && a.done ? how + ", finished before" : how, small, Going(at) ? Bright : a.done ? new Color(.66f, .88f, .52f) : Dim); var b = Button(W); Frame(b, overPlay ? Bright : Gold, overPlay ? new Color(.42f, .32f, .14f) : new Color(.30f, .23f, .10f)); Text(b, go != null ? "One moment" : $"{Pad.N("A", "Space")}   {Press(at)}", mid, Cream);
                Text(new Rect(c.x, c.yMax - 42, c.width, 34), $"{Pad.N("X", "E")}: read about the animals", small, Bright); Text(new Rect(c.x, c.yMax + 4, c.width, 30), $"{Pad.N("Stick or D-pad", "Arrows or mouse")}: choose     {Pad.N("View", "F10")}: quit", small, Dim); small.alignment = TextAnchor.MiddleLeft; }
            if (go != null) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, Mathf.Clamp01(t * 3)));
        }
        // ---- the test: right through all of them, back to the left, up and down, and clicks
        System.Collections.IEnumerator Test()
        {
            Pad.Scripted = true; var rep = new System.Text.StringBuilder(); int bad = 0, shot = 0; void Ok(string n, bool ok, string more = "") { if (!ok) bad++; rep.AppendLine((ok ? "ok    " : "FAIL  ") + n + "  " + more); } System.Collections.IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(Chapters.Folder, $"{++shot:00}_{n}.jpg"), x.EncodeToJPG(92)); Destroy(x); }
            System.Collections.IEnumerator Go(int x, int y) { Pad.SPick = x; Pad.SLevel = y; yield return null; yield return null; } float W = Screen.width / (Screen.height / 1080f); yield return new WaitForSeconds(1.5f); yield return Pic("start"); Ok("opens on the last game", last < 0 ? at == 0 : at == last, pg[at].name + ", " + How(at)); at = 0; var seen = new List<int> { 0 };
            for (int i = 1; i < N; i++) { yield return Go(1, 0); seen.Add(at); yield return new WaitForSeconds(.5f); yield return Pic("title"); } Ok("right goes through all of them in order", seen.SequenceEqual(Line), string.Join(" ", seen)); yield return Go(1, 0); Ok("and stops at the last", at == 9); for (int i = 0; i < 9; i++) yield return Go(-1, 0); Ok("left leads back along the way", at == 0, "at " + pg[at].name); at = 3; yield return Go(0, 1); Ok("up at the fork: to people", at == 4); yield return Go(0, 1); Ok("up from the treetops: the owl", at == 15); yield return Go(0, -1); Ok("and down again", at == 4); at = 3; yield return Go(0, -1); Ok("down from the forest: the T. rex", at == 13); yield return Go(0, 1); Ok("and up again", at == 3); at = 1; yield return Go(0, -1); Ok("down from the fish: the coal swamp", at == 14); yield return Go(0, 1); Ok("and up to the fish", at == 1); at = 7; yield return Go(1, 0); Ok("right of the whale: the giant", at == 16); yield return Go(-1, 0); Ok("and back", at == 7); at = 4; yield return Go(0, -1); Ok("down: to the sea", at == 5); at = 8; yield return Go(0, -1); Ok("down from the ape", at == 7); yield return Go(0, 1); Ok("and up again", at == 8); at = 12; yield return Go(0, 1); Ok("up from the painter: the mammoth", at == 17); yield return Go(0, -1); Ok("and down again", at == 12);
            Pad.SMove = Vector2.right; yield return new WaitForSeconds(1.0f); Pad.SMove = Vector2.zero; Ok("holding the stick walks on", at != 8 && at != 11, pg[at].name); yield return null; yield return null; Click(At(6, W), W); Ok("a click chooses", at == 6 && go == null); bool apart = true; for (int i = 0; i < N; i++) for (int j = 0; j < i; j++) apart &= (At(i, W) - At(j, W)).magnitude > 110; Ok("no two pictures touch", apart); Ok("nothing under the card", At(12, W).x + 60 < Plate(W).x && At(9, W).x + 60 < Plate(W).x); Click(Button(W).center, W); Ok("a click on the button plays", go == "Estuary"); go = null; t = 1;
            // the guide: from a chapter to its animal, then through all of them
            at = 5; Pad.SUse = true; yield return null; yield return null; yield return null; Ok("the guide opens on your animal", Guide.At >= 0 && Guide.All[Guide.At].id == "indohyus"); for (int i = 0; i < 99 && Guide.At > 0; i++) yield return Go(0, 1); string tight = "", bare = "", tiny = ""; int turned = 0; while (Guide.At >= 0) { int was = Guide.At; yield return null; yield return new WaitForEndOfFrame(); var g = Guide.All[was]; if (!Guide.Fits) tight += g.id + " "; if (Guide.Small < 21) tiny += g.id + " " + Guide.Small + " "; if (!Resources.Load<Texture2D>("Guide/" + g.id)) bare += g.id + " "; if (GameArgs.Has("-guide") || g.id == "indohyus" || g.id == "tyrannosaurus") yield return Pic("guide_" + g.id); yield return Go(0, -1); if (Guide.At == was) break; turned++; }
            Ok("every animal has its page", turned == Guide.All.Length - 1, turned + 1 + ""); Ok("every text fits", tight == "", tight); Ok("and is large enough to read", tiny == "", tiny); Ok("every animal has a picture", bare == "", bare); int from = Guide.At; yield return Go(-1, 0); Ok("left goes a chapter back", Guide.At < from, Guide.All[Guide.At].name); Pad.SBack = true; yield return null; yield return null; yield return null; Ok("and back to the chapters", !Guide.Up && go == null && at == 5); yield return Pic("back");
            rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); File.WriteAllText(Path.Combine(Chapters.Folder, "report.txt"), rep.ToString()); Application.Quit();
        }
    }
}
