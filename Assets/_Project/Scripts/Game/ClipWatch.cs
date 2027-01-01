using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Prehistoric
{
    // Only in tests (-clip): notes every animal whose body goes through something solid, in any chapter, and writes clip.txt.
    public sealed class ClipWatch : MonoBehaviour
    {
        sealed class Note { public int seen, bad, run, most; public string what = ""; } readonly Dictionary<string, Note> all = new Dictionary<string, Note>(); float t, save; /* with -pausepic: a picture of the pause screen, soon after the start */ System.Collections.IEnumerator Start() { if (!GameArgs.Has("-pausepic")) yield break; yield return new WaitForSecondsRealtime(2.5f); Pad.SPause = true; yield return null; Pad.SPause = false; yield return new WaitForSecondsRealtime(.4f); yield return new WaitForEndOfFrame(); var p = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(GameArgs.Value("-psCheck"), "00_pause.jpg"), p.EncodeToJPG(92)); Destroy(p); Pad.SEat = true; yield return new WaitForSecondsRealtime(.3f); bool up = Guide.At >= 0; yield return new WaitForEndOfFrame(); p = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(GameArgs.Value("-psCheck"), "00_guide.jpg"), p.EncodeToJPG(92)); Destroy(p); string who = up ? Guide.All[Guide.At].name : "-"; Pad.SBack = true; yield return new WaitForSecondsRealtime(.3f); File.WriteAllText(Path.Combine(GameArgs.Value("-psCheck"), "guide.txt"), $"{(up && !Guide.Up && Time.timeScale == 0 ? "ok" : "FAIL")}    the guide opens from the pause screen and goes back to it  {who}\n"); Pad.SPause = true; yield return null; Pad.SPause = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Make() { if (GameArgs.Has("-clip") && GameArgs.Value("-psCheck") != null) DontDestroyOnLoad(new GameObject("ClipWatch").AddComponent<ClipWatch>().gameObject); }
        /// <summary>What stands between the hips and the head, or null. From both ends: bark is only felt from outside.</summary>
        public static string Through(Animal a) { var h = a.Bone("head"); var p = a.Bone("hips"); if (!h || !p) return null; return One(p.position, h.position) ?? One(h.position, p.position); string One(Vector3 x, Vector3 y) => Physics.Linecast(x, y, out var q, ~(1 << 2), QueryTriggerInteraction.Ignore) && q.normal.y < .65f && !q.collider.transform.IsChildOf(a.transform) ? q.collider.name : null; }
        void LateUpdate()
        {
            if (Time.time < t) return; t = Time.time + .1f; foreach (var a in FindObjectsByType<Animal>()) { if (a.own || !a.Bone("hips")) continue; var r = a.GetComponentInChildren<SkinnedMeshRenderer>(); if (!r || !r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue; if (!all.TryGetValue(a.name, out var n)) all[a.name] = n = new Note(); n.seen++; var w = Through(a); if (w == null) { n.run = 0; continue; } n.bad++; if (++n.run > n.most) { n.most = n.run; n.what = $"{w} at {a.transform.position:0} after {Time.time:0} s"; } }
            if (Time.time > save) { save = Time.time + 3; File.WriteAllLines(Path.Combine(GameArgs.Value("-psCheck"), "clip.txt"), all.OrderByDescending(k => k.Value.bad).Select(k => $"{k.Key}: {k.Value.bad * .1f:0.0} of {k.Value.seen * .1f:0} s, longest {k.Value.most * .1f:0.0} s {k.Value.what}")); }
        }
    }
}
