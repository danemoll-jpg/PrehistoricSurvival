using System.Collections; using System.IO; using System.Text; using UnityEngine; using UnityEngine.SceneManagement;
namespace Prehistoric
{
    /// <summary>Only for tests (-words folder, -wordsIn Ape,Rex…): in every chapter the first card must wait for a button, messages must stay until they can be read, close with a button, and be on the pause page afterwards.</summary>
    public sealed class WordsCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Make() { if (GameArgs.Value("-words") == null || FindAnyObjectByType<WordsCheck>()) return; var g = new GameObject("WordsCheck"); DontDestroyOnLoad(g); g.AddComponent<WordsCheck>(); }
        readonly StringBuilder rep = new StringBuilder(); string dir; int bad, errors; bool ok; string line;
        void Is(string n, bool b, string x = "") { if (!b) { ok = false; line += $" | NO {n} {x}"; } else line += $" | {n} {x}"; }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(Vr.On ? ScreenCapture.StereoScreenCaptureMode.BothEyes : ScreenCapture.StereoScreenCaptureMode.LeftEye); File.WriteAllBytes($"{dir}/{n}.jpg", t.EncodeToJPG(88)); Destroy(t); }
        static WaitForSecondsRealtime S(float s) => new WaitForSecondsRealtime(s);
        IEnumerator Start()
        {
            dir = GameArgs.Value("-words"); Directory.CreateDirectory(dir); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception) { errors++; rep.AppendLine("ERROR " + m + st); } }; Pad.Scripted = true; Words.Patient = true; yield return S(3);
            foreach (var s in (GameArgs.Value("-wordsIn") ?? "Cell,Dawn,River,Swamp,Gorgon,Burrow,Glide,Forest,Rex,Canopy,Owl,Stream,Estuary,Sea,Giant,Mega,Valley,Cat,Ape,Lake,Ice,Mammoth,Lion").Split(','))
            {
                ok = true; line = ""; Chapters.Open(s); yield return S(9); bool card = Words.Waiting; if (card) { yield return S(5); Is("the card waits", Words.Waiting); if (s == "Ape" || s == "Rex") yield return Shot(s + "_card"); for (int i = 0; i < 6 && Words.Waiting; i++) { Words.SPress = true; yield return S(2.5f); } Words.SPress = false; Is("a button closes it", !Words.Waiting); } else line += " | no card";
                int n0 = Words.Log.Count; Words.Say("This is a message for the test, as long as the ones that tell you what to do next in a chapter.", 6); yield return S(.5f); Words.Say("And this one comes half a second later. The first one must still be there.", 3); yield return S(4); Is("both stay", Words.Showing && Words.Log.FindAll(l => !l.shut && l.Age < l.read).Count >= 2); yield return Shot(s + "_say"); Words.SShut = true; yield return S(.4f); Is("closed", Words.Log.FindAll(l => !l.shut && l.Age < l.stay && l.s.Contains("half a second")).Count == 0);
                Pad.SPause = true; yield return null; Pad.SPause = false; yield return S(.7f); yield return Shot(s + "_pause"); Pad.SUse = true; yield return S(.7f); Is("read again", Messages.Up, $"{Words.Log.Count} lines"); yield return Shot(s + "_again"); Pad.SBack = true; yield return S(.5f); Is("back", !Messages.Up && Time.timeScale == 0); Pad.SPause = true; yield return null; Pad.SPause = false; yield return S(.4f); Is("plays on", Time.timeScale > 0);
                if (!ok) bad++; rep.AppendLine($"{(ok ? "ok   " : "FAIL ")} {s}{line}"); File.WriteAllText(dir + "/report.txt", rep.ToString());
            }
            rep.AppendLine(bad + errors == 0 ? "ALL OK" : $"{bad} FAILED, {errors} errors"); File.WriteAllText(dir + "/report.txt", rep.ToString()); Application.Quit();
        }
    }
}
