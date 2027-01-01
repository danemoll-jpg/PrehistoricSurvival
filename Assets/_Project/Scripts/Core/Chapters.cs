using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prehistoric
{
    // Which chapter is played, and what one chapter hands on to the later ones. Each chapter has its own save; what is handed on is in legacy.json beside them.
    //  -chapter cell|river|burrow|forest|canopy|stream|estuary|sea|valley|cat|ape|lake|ice|rex|swamp   goes straight to a chapter;  a check (-psCheck) without it goes to the forest, as before
    public static class Chapters
    {
        [System.Serializable] sealed class Data { public int kept; public bool riverDone; public string last; public int river, burrow; public bool burrowDone, forestDone, canopyDone, cellDone, streamDone; public int sea; public bool mouthDone; public int sea2; public bool seaDone; public int valley; public bool valleyDone, catDone; public int ape; public bool apeDone; public int lake; public bool lakeDone, iceDone, rexDone, swampDone, owlDone, giantDone, mammothDone, lionDone, gorgonDone, glideDone, megaDone, dawnDone; }
        static Data d; public static string Folder => GameArgs.Value("-psCheck") ?? GameArgs.Value("-racerTestSave") ?? Home; static string FileName => Path.Combine(Folder, "legacy.json");
        /// <summary>Saves made while the game was still called Prehistoric Survival are copied over once; the old ones are never touched. (-psOld: a test's stand-in for the old folder.)</summary>
        static string home; static string Home => home ??= Bring(Path.Combine(Application.persistentDataPath, "..", "..", "Prehistoric Survival", "Prehistoric Survival"), Application.persistentDataPath);
        static string Bring(string from, string to)
        {
            try { if (Directory.Exists(from)) foreach (var n in new[] { "save.json", "river.json", "burrow.json", "canopy.json", "cell.json", "stream.json", "estuary.json", "sea.json", "valley.json", "cat.json", "legacy.json" }) if (File.Exists(Path.Combine(from, n)) && !File.Exists(Path.Combine(to, n))) { Directory.CreateDirectory(to); File.Copy(Path.Combine(from, n), Path.Combine(to, n)); Debug.Log("[Save] brought over " + n); } } catch (System.Exception e) { Debug.LogWarning("old saves: " + e.Message); } return to;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Old() { d = null; var o = GameArgs.Value("-psOld"); if (o != null && GameArgs.Has("-psCheck")) Bring(o, Folder); else if (Folder == Home) { } }
        static Data D { get { if (d == null) { try { d = File.Exists(FileName) ? JsonUtility.FromJson<Data>(File.ReadAllText(FileName)) : null; } catch { } d ??= new Data(); if (d.riverDone && d.river == 0) d.river = d.kept; } return d; } }
        /// <summary>Traits (bits, by Trait) earned in earlier chapters: every later animal has them.</summary>
        public static int Kept => D.river | D.burrow; public static int FromRiver => D.river; public static bool RiverDone => D.riverDone; public static bool BurrowDone => D.burrowDone; public static bool ForestDone => D.forestDone; public static bool CanopyDone => D.canopyDone; public static bool CellDone => D.cellDone; public static string Last => D.last;
        /// <summary>One gift from each chapter; playing it again changes only that one.</summary>
        public static void Keep(string chapter, Trait t) { if (chapter == "River") { D.river = 1 << (int)t; D.riverDone = true; } else { D.burrow = 1 << (int)t; D.burrowDone = true; } D.kept = D.river | D.burrow; Save(); }
        /// <summary>What the path back to the sea hands on to its later animals: 0 heavy bones, 1 long breath, 2 ears for the water; -1 nothing yet.</summary>
        public static int SeaGift => D.sea - 1; public static bool StreamDone => D.streamDone; public static void KeepSea(int gift) { D.sea = gift + 1; D.streamDone = true; Save(); }
        /// <summary>From Ambulocetus: 0 a strong tail, 1 a deep breath, 2 ears for the open sea; -1 nothing yet.</summary>
        public static int MouthGift => D.sea2 - 1; public static bool MouthDone => D.mouthDone; public static bool SeaDone => D.seaDone; public static void KeepMouth(int gift) { D.sea2 = gift + 1; D.mouthDone = true; Save(); }
        /// <summary>From Australopithecus: 0 a longer stride, 1 skilled hands, 2 a close group; -1 nothing yet.</summary>
        public static int ApeGift => GameArgs.Value("-apeGift") is string g ? int.Parse(g) : D.ape - 1; /* the argument is for tests */ public static bool ApeDone => D.apeDone; public static void KeepApe(int gift) { D.ape = gift + 1; D.apeDone = true; Save(); } public static int ValleyGift => GameArgs.Value("-valleyGift") is string v ? int.Parse(v) : D.valley - 1; /// <summary>From Homo erectus: 0 keepers of the fire, 1 sharp tools, 2 tireless legs; -1 nothing yet.</summary>
        public static int LakeGift => GameArgs.Value("-lakeGift") is string k ? int.Parse(k) : D.lake - 1; public static bool IceDone => D.iceDone; public static bool RexDone => D.rexDone; public static bool SwampDone => D.swampDone; public static bool OwlDone => D.owlDone; public static bool GiantDone => D.giantDone; public static bool MammothDone => D.mammothDone; public static bool LionDone => D.lionDone; public static bool GorgonDone => D.gorgonDone; public static bool DawnDone => D.dawnDone; public static bool MegaDone => D.megaDone; public static bool GlideDone => D.glideDone; public static bool LakeDone => D.lakeDone; public static void KeepLake(int gift) { D.lake = gift + 1; D.lakeDone = true; Save(); } public static bool ValleyDone => D.valleyDone; public static bool CatDone => D.catDone; public static void KeepValley(int gift) { D.valley = gift + 1; D.valleyDone = true; Save(); }
        /// <summary>The valley is one place with two sides: which of them is played.</summary>
        public static bool AsCat { get; private set; }
        /// <summary>These chapters end without a gift.</summary>
        public static void Done(string chapter) { if (chapter == "Forest") D.forestDone = true; else if (chapter == "Sea") D.seaDone = true; else if (chapter == "Cat") D.catDone = true; else if (chapter == "Ice") D.iceDone = true; else if (chapter == "Rex") D.rexDone = true; else if (chapter == "Swamp") D.swampDone = true; else if (chapter == "Owl") D.owlDone = true; else if (chapter == "Giant") D.giantDone = true; else if (chapter == "Mammoth") D.mammothDone = true; else if (chapter == "Lion") D.lionDone = true; else if (chapter == "Gorgon") D.gorgonDone = true; else if (chapter == "Dawn") D.dawnDone = true; else if (chapter == "Mega") D.megaDone = true; else if (chapter == "Glide") D.glideDone = true; else if (chapter == "Cell") D.cellDone = true; else D.canopyDone = true; Save(); }
        static void Save() { try { Directory.CreateDirectory(Folder); File.WriteAllText(FileName, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("legacy: " + e.Message); } }
        /// <summary>null: the page with the chapters.</summary>
        public static void Open(string scene)
        {
            Time.timeScale = 1; AudioListener.pause = false; Pad.Rumble(0, 0); Daylight.LeafLoss = Daylight.Char = 0; Shader.SetGlobalFloat("_PsClear", 0); Shader.SetGlobalVectorArray("_PsRings", new Vector4[10]); foreach (var n in new[] { "_PsSeason", "_PsSeason2", "_PsWater", "_PsSea", "_PsMurk", "_PsDry", "_PsGrown", "_PsWet", "_PsEye", "_PsSnow" }) Shader.SetGlobalVector(n, Vector4.zero);
            if (scene != null) { D.last = scene; Save(); } AsCat = scene == "Cat"; if (AsCat) scene = "Valley"; scene ??= "Title"; if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene); else Application.Quit();
        }
    }
}
