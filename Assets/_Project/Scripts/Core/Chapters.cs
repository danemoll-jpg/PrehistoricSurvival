using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prehistoric
{
    // Which chapter is played, and what one chapter hands on to the later ones. Each chapter has its own save; what is handed on is in legacy.json beside them.
    //  -chapter river|forest   goes straight to a chapter;  a check (-psCheck) without it goes to the forest, as before
    public static class Chapters
    {
        [System.Serializable] sealed class Data { public int kept; public bool riverDone; public string last; }
        static Data d; public static string Folder => GameArgs.Value("-psCheck") ?? GameArgs.Value("-racerTestSave") ?? Home; static string FileName => Path.Combine(Folder, "legacy.json");
        /// <summary>Saves made while the game was still called Prehistoric Survival are copied over once; the old ones are never touched. (-psOld: a test's stand-in for the old folder.)</summary>
        static string home; static string Home => home ??= Bring(Path.Combine(Application.persistentDataPath, "..", "..", "Prehistoric Survival", "Prehistoric Survival"), Application.persistentDataPath);
        static string Bring(string from, string to)
        {
            try { if (Directory.Exists(from)) foreach (var n in new[] { "save.json", "river.json", "legacy.json" }) if (File.Exists(Path.Combine(from, n)) && !File.Exists(Path.Combine(to, n))) { Directory.CreateDirectory(to); File.Copy(Path.Combine(from, n), Path.Combine(to, n)); Debug.Log("[Save] brought over " + n); } } catch (System.Exception e) { Debug.LogWarning("old saves: " + e.Message); } return to;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Old() { d = null; var o = GameArgs.Value("-psOld"); if (o != null && GameArgs.Has("-psCheck")) Bring(o, Folder); else if (Folder == Home) { } }
        static Data D { get { if (d == null) { try { d = File.Exists(FileName) ? JsonUtility.FromJson<Data>(File.ReadAllText(FileName)) : null; } catch { } d ??= new Data(); } return d; } }
        /// <summary>Traits (bits, by Trait) earned in earlier chapters: every later animal has them.</summary>
        public static int Kept => D.kept; public static bool RiverDone => D.riverDone; public static string Last => D.last;
        public static void Keep(Trait t) { D.kept = 1 << (int)t; D.riverDone = true; Save(); }
        static void Save() { try { Directory.CreateDirectory(Folder); File.WriteAllText(FileName, JsonUtility.ToJson(D)); } catch (IOException e) { Debug.LogWarning("legacy: " + e.Message); } }
        /// <summary>null: the page with the chapters.</summary>
        public static void Open(string scene)
        {
            Time.timeScale = 1; AudioListener.pause = false; Pad.Rumble(0, 0); Daylight.LeafLoss = Daylight.Char = 0; foreach (var n in new[] { "_PsSeason", "_PsSeason2", "_PsWater", "_PsMurk", "_PsDry" }) Shader.SetGlobalVector(n, Vector4.zero);
            if (scene != null) { D.last = scene; Save(); } scene ??= "Title"; if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene); else Application.Quit();
        }
    }
}
