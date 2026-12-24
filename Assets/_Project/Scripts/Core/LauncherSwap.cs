using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace Prehistoric
{
    // As in Dan's 7: The Observer: started by the launcher, the game puts a newer launcher and the newest Steam pictures into the main folder, while the old
    // launcher waits for it. The new launcher is taken only if its hash is in the signed list the launcher recorded. Off the main thread; whatever goes wrong is only logged.
    public static class LauncherSwap
    {
        const string Exe = "PrimalLegacyLauncher.exe", Before = "PrehistoricSurvivalLauncher.exe";   // the name up to 0.3.1: Steam still points at it, so it is renewed under that name too
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (GameArgs.Value("-racerLauncherReady") == null) return; string dir = Path.GetDirectoryName(Application.dataPath); if (!int.TryParse(GameArgs.Value("-psLauncherBuild") ?? "1", out int running)) running = 1;
            new Thread(() => { try { Swap(dir, running); } catch (System.Exception e) { Debug.LogWarning("[Launcher] " + e.Message); } }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }
        static void Swap(string dir, int running)
        {
            var ver = Directory.GetParent(dir); var root = ver?.Parent?.FullName; if (root == null || ver.Name != "versions" || !File.Exists(Path.Combine(root, "state.json"))) return;
            string src = Path.Combine(dir, "Launcher", Exe), info = Path.Combine(dir, "Launcher", "launcher.json"); bool was = File.Exists(Path.Combine(root, Before)); int n = 0;
            if (File.Exists(src) && File.Exists(info))
            {
                var m = Regex.Match(File.ReadAllText(info), "\"build\"\\s*:\\s*(\\d+)"); int shipped = m.Success ? int.Parse(m.Groups[1].Value) : 0; string have = Sha(src); bool signed = false;
                foreach (Match e in Regex.Matches(File.ReadAllText(Path.Combine(root, "state.json")), "\"path\"\\s*:\\s*\"Launcher/PrimalLegacyLauncher\\.exe\"\\s*,\\s*\"sha256\"\\s*:\\s*\"([0-9a-fA-F]{64})\"")) if (e.Groups[1].Value.ToLowerInvariant() == have) signed = true;
                if (shipped > running && signed) foreach (var name in new[] { Exe, Before })
                {
                    string to = Path.Combine(root, name), old = to + ".old", tmp = to + ".new"; bool there = File.Exists(to); if (there ? Sha(to) == have : name == Before) continue;
                    File.Copy(src, tmp, true); if (Sha(tmp) != have) { File.Delete(tmp); continue; } if (there) { if (File.Exists(old)) File.Delete(old); File.Move(to, old); } try { File.Move(tmp, to); n++; } catch { if (there) File.Move(old, to); throw; }
                    try { File.AppendAllText(Path.Combine(root, "recovery.log"), $"{System.Environment.TickCount} The game put launcher build {shipped} in place as {name} (was {running}); it runs from the next start\n"); } catch (IOException) { }
                }
                else if (shipped > running) Debug.LogWarning("[Launcher] the new launcher is not in the signed list; left alone");
            }
            int k = 0; string art = Path.Combine(dir, "Artwork"); if (Directory.Exists(art)) foreach (var f in Directory.GetFiles(art)) { var to = Path.Combine(root, Path.GetFileName(f)); if (File.Exists(to) && Sha(f) == Sha(to)) continue; File.Copy(f, to, true); k++; }
            Debug.Log($"[Launcher] renewed {n} launcher(s), {k} picture(s){(was ? ", an install from before the new name" : "")}");
        }
        static string Sha(string p) { using var h = System.Security.Cryptography.SHA256.Create(); using var s = File.OpenRead(p); return System.BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
    }
}
