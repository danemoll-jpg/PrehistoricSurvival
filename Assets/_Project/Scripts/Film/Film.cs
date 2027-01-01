using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prehistoric
{
    // -film <dir> -shot <name> -chapter <chapter>: films one shot of the promo with a free camera, frame by frame, and quits. Does nothing otherwise.
    // Every frame is a picture in <dir>; what would be heard is written to sounds.csv (the game itself stays silent). -stills <file>: single pictures from given places, to look for a good spot.
    [DefaultExecutionOrder(30000)]
    public sealed partial class Film : MonoBehaviour
    {
        public static bool On => GameArgs.Value("-film") != null; const int Fps = 30;
        string dir; int n; bool rolling; float t0; Camera c; System.Action<float> frame; readonly List<string> heard = new List<string>(); DepthOfField dof; AudioSource[] all = new AudioSource[0];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Make() { if (On) DontDestroyOnLoad(new GameObject("Film").AddComponent<Film>().gameObject); }
        static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        void Awake() { dir = GameArgs.Value("-film"); Directory.CreateDirectory(dir); Pad.Scripted = true; Paint.Off = true; Sfx.Heard = (clip, vol, pitch, at, range) => { if (rolling) heard.Add($"{F(Time.time - t0)},{clip},{F(vol * Near(at, range))},{F(pitch)},{F(Side(at))}"); }; StartCoroutine(Go()); }
        float Near(Vector3? at, float range) => at.HasValue && c ? Mathf.Clamp01(1 - ((at.Value - c.transform.position).magnitude - range * .06f) / (range * .94f)) : 1; float Side(Vector3? at) => at.HasValue && c ? Vector3.Dot((at.Value - c.transform.position).normalized, c.transform.right) : 0;
        IEnumerator Go()
        {
            var ch = GameArgs.Value("-chapter"); if (ch == "cat") ch = "valley"; while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant() != ch || !Camera.main) yield return null; yield return null; c = Camera.main; Time.captureFramerate = Fps; QualitySettings.vSyncCount = 0;
            var v = new GameObject("Film look").AddComponent<Volume>(); v.priority = 90; v.profile = ScriptableObject.CreateInstance<VolumeProfile>(); dof = v.profile.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Off); ca = v.profile.Add<ColorAdjustments>(false); if (GameArgs.Has("-watch")) { yield return Watch(); yield break; } yield return W(3);
            Paint.Off = true; var f = GameArgs.Value("-stills"); if (f != null) yield return Stills(f); else foreach (var s in GameArgs.Value("-shot").Split(',')) { var m = GetType().GetMethod("S_" + s, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); if (m == null) { Debug.LogError("no such shot: " + s); continue; } n = 0; heard.Clear(); Grade(0); dof.mode.Override(DepthOfFieldMode.Off); yield return (IEnumerator)m.Invoke(this, null); }
            Application.Quit();
        }
        /// <summary>Films while the chapter's own check plays (-psCheck ... -part ...): through the animal's own eyes, without any text. -on <sound>: keeps the four seconds before and two after each time that sound is heard, -takes n times.</summary>
        IEnumerator Watch()
        {
            string on = GameArgs.Value("-on"); int takes = int.Parse(GameArgs.Value("-takes") ?? "2"), take = 0, seen = 0, left = 0; var ring = new Queue<byte[]>(); string d = null; n = 0; rolling = true; t0 = Time.time; float limit = float.Parse(GameArgs.Value("-secs") ?? "500", CultureInfo.InvariantCulture);
            while (Time.time - t0 < limit)
            {
                yield return new WaitForEndOfFrame(); Paint.Off = true; var x = ScreenCapture.CaptureScreenshotAsTexture(); var j = x.EncodeToJPG(97); Destroy(x); bool rang = false; for (; seen < heard.Count; seen++) if (heard[seen].Split(',')[1].StartsWith(on)) rang = true;
                if (left == 0 && rang) { d = Path.Combine(dir, $"{GameArgs.Value("-chapter")}_{++take}"); Directory.CreateDirectory(d); n = 0; foreach (var q in ring) File.WriteAllBytes(Path.Combine(d, $"{n++:0000}.jpg"), q); left = 75; float t1 = Time.time - t0 - ring.Count / (float)Fps; File.WriteAllText(Path.Combine(d, "start.txt"), F(t1)); }
                if (left > 0) { File.WriteAllBytes(Path.Combine(d, $"{n++:0000}.jpg"), j); if (--left == 0) { float t1 = float.Parse(File.ReadAllText(Path.Combine(d, "start.txt")), CultureInfo.InvariantCulture); File.WriteAllLines(Path.Combine(d, "sounds.csv"), heard.Select(q => q.Split(',')).Where(q => float.Parse(q[0], CultureInfo.InvariantCulture) >= t1).Select(q => { q[0] = F(float.Parse(q[0], CultureInfo.InvariantCulture) - t1); return string.Join(",", q); })); Debug.Log($"[Film] take {take}: {n} pictures"); ring.Clear(); if (take >= takes) break; } }
                else { ring.Enqueue(j); if (ring.Count > 120) ring.Dequeue(); } yield return null;
            }
            Application.Quit();
        }
        ColorAdjustments ca; /// <summary>Brighter or darker by so many stops, harder or softer.</summary>
        void Grade(float ev, float contrast = 0, float sat = 0, float warm = 0) { ca.colorFilter.Override(new Color(1 + warm, 1 - warm, 1 + warm * 1.3f)); ca.postExposure.Override(ev); ca.contrast.Override(contrast); ca.saturation.Override(sat); }
        /// <summary>The soft shade where things touch, for the whole picture.</summary>
        static void Contact(bool on) { var l = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(UniversalRenderPipeline.asset); foreach (var d in l) foreach (var q in d.rendererFeatures) if (q && q.name == "Contact shade") { q.SetActive(on); Debug.Log("[Film] contact shade " + on); } }
        static IEnumerator W(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
        void LateUpdate() { if (frame != null && c) { frame(rolling ? Time.time - t0 : -1); } }
        /// <summary>Where the camera is, what it looks at, how wide.</summary>
        void See(Vector3 p, Vector3 at, float fov = 40, float roll = 0) { c.transform.position = p; c.transform.rotation = Quaternion.LookRotation(at - p) * Quaternion.Euler(0, 0, roll); c.fieldOfView = fov; }
        /// <summary>Sharp at this distance (in units), soft elsewhere. unit: how many units are one metre of a lens.</summary>
        void Focus(float d, float stop = 2.8f, float mm = 85) { dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(Mathf.Max(.1f, d)); dof.aperture.Override(stop); dof.focalLength.Override(mm); }
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t)); /* a hand that is not quite still */ static Vector3 Hand(float t, float k) => new Vector3(Mathf.PerlinNoise(t * .5f, 3) - .5f, Mathf.PerlinNoise(t * .6f, 9) - .5f, Mathf.PerlinNoise(t * .4f, 17) - .5f) * k;
        /// <summary>Films so many seconds; `f` is called every frame with the time in the shot, after everything else has moved.</summary>
        IEnumerator Roll(string name, float secs, System.Action<float> f)
        {
            var d = Path.Combine(dir, name); Directory.CreateDirectory(d); frame = f; rolling = false; yield return W(1.2f); t0 = Time.time; rolling = true; heard.Clear(); n = 0; int want = Mathf.RoundToInt(secs * Fps);
            while (n < want)
            {
                yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(d, $"{n++:0000}.jpg"), x.EncodeToJPG(97)); Destroy(x); if (n % 6 == 1) all = FindObjectsByType<AudioSource>(); if (n % 3 == 1) foreach (var a in all) if (a && a.loop && a.isPlaying && a.clip && a.gameObject.name.StartsWith("Loop")) heard.Add($"{F(Time.time - t0)},~{a.clip.name},{F(a.volume * (a.spatialBlend > 0 ? Near(a.transform.position, a.maxDistance) : 1))},{F(a.pitch)},0,{a.GetHashCode()}"); yield return null;
            }
            rolling = false; frame = null; File.WriteAllLines(Path.Combine(d, "sounds.csv"), heard); Debug.Log($"[Film] {name}: {n} pictures");
        }
        /// <summary>A file with lines: name x y z  tx ty tz  fov hour</summary>
        IEnumerator Stills(string file)
        {
            foreach (var m in FindObjectsByType<MonoBehaviour>()) if (m.GetType().Name is "Climber" or "Flier" or "Tyrant" or "Prowler" or "Matriarch" or "Fluke" or "Strider" or "Swimmer" or "Floater") m.enabled = false;
            foreach (var l in File.ReadAllLines(file)) { var q = l.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); if (q.Length < 9) continue; float N(int i) => float.Parse(q[i], CultureInfo.InvariantCulture); Vector3 p = new Vector3(N(1), N(2), N(3)), a = new Vector3(N(4), N(5), N(6)); float fov = N(7); Daylight.I.running = false; Daylight.I.hour = N(8); frame = _ => See(p, a, fov); yield return W(.7f); yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, q[0] + ".jpg"), x.EncodeToJPG(90)); Destroy(x); yield return null; }
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z); static Vector3 Ground(Vector3 p, float up = 6) => Physics.Raycast(p + Vector3.up * up, Vector3.down, out var h, 400, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.point : p;
        static void Hide(Component x) { if (x) foreach (var r in x.GetComponentsInChildren<Renderer>(true)) r.enabled = false; }
        /// <summary>Two amber dots, always facing the camera; they can blink.</summary>
        sealed class Eyes { public Transform a, b; public float size = 1, apart = 1, open = 1; public void At(Vector3 p, Camera c) { Vector3 r = Vector3.ProjectOnPlane(c.transform.right, Vector3.up).normalized; foreach (var (x, s) in new[] { (a, -1f), (b, 1f) }) { x.position = p + r * (apart * .5f * s); x.rotation = c.transform.rotation; x.localScale = new Vector3(size, size * Mathf.Max(.02f, open), size); } } public void Show(bool s) { a.gameObject.SetActive(s); b.gameObject.SetActive(s); } }
        static Eyes MakeEyes(float size, float apart) { var m = Resources.Load<Material>("Film/Eyes"); Transform Q() { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "Amber eye"; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return g.transform; } return new Eyes { a = Q(), b = Q(), size = size, apart = apart }; }
        /// <summary>Open, a slow blink now and then.</summary>
        static float Blink(float t, params float[] at) { float o = 1; foreach (float b in at) o = Mathf.Min(o, Mathf.Clamp01(Mathf.Abs(t - b - .11f) / .11f)); return o; }
    }
}
