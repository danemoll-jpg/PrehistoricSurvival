using System.IO;
using UnityEngine;

namespace Prehistoric
{
    // The launcher starts the game with -racerLauncherReady <file> -racerLauncherNonce <text>: writing the text into the file says "I am running".
    public static class LauncherBridge
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ready()
        {
            var f = GameArgs.Value("-racerLauncherReady"); var n = GameArgs.Value("-racerLauncherNonce"); if (f == null || n == null) return;
            try { Directory.CreateDirectory(Path.GetDirectoryName(f)); var t = f + ".tmp"; File.WriteAllText(t, n); if (File.Exists(f)) File.Delete(f); File.Move(t, f); Debug.Log("[Launcher] ready"); } catch (IOException e) { Debug.LogWarning("launcher: " + e.Message); }
        }
    }
}
