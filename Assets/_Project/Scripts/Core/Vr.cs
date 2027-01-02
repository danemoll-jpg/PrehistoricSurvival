using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Prehistoric
{
    // The headset. The chapters know nothing of it: they move their own camera as always, but it no longer draws; the eyes here sit where it is and the head turns them.
    // Where you look is given to the game as if it came from the right stick (Pad.Look), so the animal turns after your head; the horizon always stays level and nothing shakes.
    // All texts are drawn on a sheet in front of you; what covers the whole screen (black, the dark behind menus, red sides) goes round you instead.
    //  -vr  starts in the headset      -vrFlat  the same on the screen with a pretend head, for tests      -vrSwing  that head looks about
    [DefaultExecutionOrder(-500)]
    public sealed class Vr : MonoBehaviour
    {
        public static bool On { get; private set; } public static Vr I { get; private set; } public static string Trouble { get; private set; }
        /// <summary>Turning with the right stick: in steps (kinder to the stomach) or smoothly. Ring: the sides darken while you move. Dan wants both off until somebody switches them on.</summary>
        public static bool Steps { get => PlayerPrefs.GetInt("vrTurnSteps", 0) == 1; set => PlayerPrefs.SetInt("vrTurnSteps", value ? 1 : 0); } public static bool Ring { get => PlayerPrefs.GetInt("vrDarkRing", 0) == 1; set => PlayerPrefs.SetInt("vrDarkRing", value ? 1 : 0); }
        static bool flat;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init() { On = false; flat = GameArgs.Has("-vrFlat"); if (flat || GameArgs.Has("-vr")) Begin(); if (GameArgs.Value("-vrTwice") != null) { var g = new GameObject("Twice"); DontDestroyOnLoad(g); g.AddComponent<Vr.Twice>().dir = GameArgs.Value("-vrTwice"); } }
        /// <summary>From the first page: into the headset or back to the screen.</summary>
        public static void Toggle() { if (On) End(); else Begin(); }
        /// <summary>false: no headset was found (Trouble says so in words for the player).</summary>
        public static bool Begin()
        {
            if (On) return true; Trouble = null;
            if (!flat)
            {
                var m = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null; try { if (m) { if (!m.isInitializationComplete) m.InitializeLoaderSync(); if (m.activeLoader) m.StartSubsystems(); } } catch (System.Exception e) { Debug.LogWarning("[Vr] " + e); }
                var ds = new List<XRDisplaySubsystem>(); SubsystemManager.GetSubsystems(ds); if (!m || !m.activeLoader || ds.Count == 0) { if (m && m.isInitializationComplete) m.DeinitializeLoader(); Trouble = "No VR headset was found. Connect it to the PC first, then try again."; Debug.Log("[Vr] no headset"); return false; }
            }
            On = true; var g = new GameObject("Headset"); DontDestroyOnLoad(g); g.AddComponent<Vr>(); return true;
        }
        public static void End()
        {
            if (!On) return; On = false; if (I) { I.GiveBack(); Destroy(I.gameObject); I = null; } var m = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null; if (!flat && m && m.isInitializationComplete) { m.StopSubsystems(); m.DeinitializeLoader(); }
        }

        /// <summary>For the tests: from the screen into the headset, back, and in again, then a chapter.</summary>
        sealed class Twice : MonoBehaviour
        {
            public string dir; System.Collections.IEnumerator Start()
            {
                System.IO.Directory.CreateDirectory(dir); var rep = ""; System.Collections.IEnumerator Shot(string n, bool both) { yield return new WaitForEndOfFrame(); var t = both ? ScreenCapture.CaptureScreenshotAsTexture(ScreenCapture.StereoScreenCaptureMode.BothEyes) : ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes($"{dir}/{n}.jpg", t.EncodeToJPG(90)); Destroy(t); }
                yield return new WaitForSecondsRealtime(4); yield return Shot("1_screen", false); rep += "begin " + Begin() + " " + Trouble + "\n"; yield return new WaitForSecondsRealtime(4); yield return Shot("2_headset", On); End(); yield return new WaitForSecondsRealtime(3); yield return Shot("3_screen", false); rep += "again " + Begin() + "\n"; yield return new WaitForSecondsRealtime(3); Chapters.Open("Forest"); yield return new WaitForSecondsRealtime(12); yield return Shot("4_forest", On); End(); yield return new WaitForSecondsRealtime(2); yield return Shot("5_forest_screen", false); System.IO.File.WriteAllText(dir + "/report.txt", rep + "done\n"); Application.Quit();
            }
        }

        // ---- set up
        Camera eye, game; Transform rig; Material panel, cover; MeshRenderer sheet; RenderTexture page; Camera lens; UniversalRenderPipelineAsset was; VolumeProfile quiet; GameObject vol; Gamepad touch;
        /// <summary>The camera the marks on the sheet are worked out with: it sees exactly what the sheet covers.</summary>
        public static Camera Lens => I.lens; public static Camera Eye => I ? I.eye : null; /* smaller while you play, so that the gauges are not at the edge of what you can see */ static float High => Still ? 54 : 48; static bool Still => Time.timeScale == 0 || Menu || Guide.Up; const float Far = 1.7f;
        void Awake()
        {
            I = this; rig = new GameObject("Rig").transform; rig.SetParent(transform, false); var e = new GameObject("Eye"); e.transform.SetParent(rig, false); eye = e.AddComponent<Camera>(); e.tag = "MainCamera"; eye.stereoTargetEye = StereoTargetEyeMask.Both; eye.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            lens = new GameObject("Lens").AddComponent<Camera>(); lens.transform.SetParent(rig, false); lens.enabled = false; lens.fieldOfView = High;
            panel = new Material(Resources.Load<Shader>("Vr/VrPanel")); cover = new Material(Resources.Load<Shader>("Vr/VrCover")); sheet = Quad("Sheet", lens.transform, panel); var c = Quad("Round", e.transform, cover); c.GetComponent<MeshFilter>().sharedMesh = Shell();
            Application.onBeforeRender += Late; SceneManager.sceneLoaded += Loaded; gameObject.AddComponent<VrPageStart>(); gameObject.AddComponent<VrPageEnd>(); Lighter(); if (GameArgs.Value("-vrTurn") != null) StartCoroutine(Turns(GameArgs.Value("-vrTurn"))); else if (GameArgs.Value("-vrEyes") != null) StartCoroutine(Eyes(GameArgs.Value("-vrEyes"))); touch = flat ? null : InputSystem.AddDevice<Gamepad>("Touch"); if (!flat) QualitySettings.vSyncCount = 0; ran = Application.runInBackground; behind = InputSystem.settings.backgroundBehavior; Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; /* the window on the PC need not be the front one */
            var q = new GameObject("Calm picture"); q.transform.SetParent(transform, false); vol = q; var v = q.AddComponent<Volume>(); v.isGlobal = true; v.priority = 1000; quiet = ScriptableObject.CreateInstance<VolumeProfile>(); quiet.Add<MotionBlur>(true).intensity.Override(0); quiet.Add<DepthOfField>(true).mode.Override(DepthOfFieldMode.Off); quiet.Add<Vignette>(true).intensity.Override(0); quiet.Add<FilmGrain>(true).intensity.Override(0); quiet.Add<ChromaticAberration>(true).intensity.Override(0); quiet.Add<LensDistortion>(true).intensity.Override(0); v.sharedProfile = quiet;
        }
        static MeshRenderer Quad(string n, Transform up, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = n; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(up, false); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; return r; }
        /// <summary>A bowl in front of the eyes, wide enough for any headset.</summary>
        static Mesh Shell() { const int A = 32, B = 12; var v = new List<Vector3> { Vector3.forward }; var t = new List<int>(); for (int b = 1; b <= B; b++) for (int a = 0; a < A; a++) { float p = b * 84f / B * Mathf.Deg2Rad, q = a * Mathf.PI * 2 / A; v.Add(new Vector3(Mathf.Sin(p) * Mathf.Cos(q), Mathf.Sin(p) * Mathf.Sin(q), Mathf.Cos(p))); } for (int a = 0; a < A; a++) { int n = (a + 1) % A; t.AddRange(new[] { 0, 1 + a, 1 + n }); for (int b = 0; b < B - 1; b++) { int o = 1 + b * A; t.AddRange(new[] { o + a, o + A + a, o + n, o + n, o + A + a, o + A + n }); } } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); return m; }
        /// <summary>Two pictures at a high rate: the lighter one, with a sharpness that can be set (-vrScale).</summary>
        void Lighter()
        {
            was = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; now = Instantiate(was); now.renderScale = .8f; now.upscalingFilter = UpscalingFilterSelection.Linear; now.shadowDistance = Num("-vrShadow", 110); now.mainLightShadowmapResolution = 2048; now.shadowCascadeCount = 2; lod = QualitySettings.lodBias; QualitySettings.lodBias = Num("-vrLod", .9f); QualitySettings.renderPipeline = now; Contact(GameArgs.Has("-vrContact"));
        }
        static float Num(string arg, float or) => float.TryParse(GameArgs.Value(arg), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : or; UniversalRenderPipelineAsset now; int sized;
        /// <summary>Headsets ask for very different sizes: what is really drawn stays at about what a middle graphics card can do twice for every picture (1.75 million points for each eye).</summary>
        void Sharp() { int w = XRSettings.eyeTextureWidth, h = XRSettings.eyeTextureHeight; if (flat || w < 64 || sized != 0) return; float full = w * (float)h / (now.renderScale * now.renderScale); sized = w; now.renderScale = Num("-vrScale", Mathf.Clamp(Mathf.Sqrt(1.75e6f / full), .45f, 1)); Debug.Log($"[Vr] the headset asks for {Mathf.Sqrt(full * w / h):0}x{Mathf.Sqrt(full * h / w):0} for each eye, drawn at {now.renderScale:0.00}"); }
        /// <summary>The soft shade where things touch draws the whole world once more for each eye: too dear here.</summary>
        static void Contact(bool on) { foreach (var d in UniversalRenderPipeline.asset.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f && f.name == "Contact shade") f.SetActive(on); } float lod;
        void OnDestroy() { Application.onBeforeRender -= Late; SceneManager.sceneLoaded -= Loaded; Contact(true); if (was) QualitySettings.renderPipeline = was; Destroy(now); QualitySettings.lodBias = lod; QualitySettings.vSyncCount = 1; Application.runInBackground = ran; InputSystem.settings.backgroundBehavior = behind; if (touch != null) InputSystem.RemoveDevice(touch); if (page) page.Release(); Destroy(quiet); }
        bool ran; InputSettings.BackgroundBehavior behind;
        void GiveBack() { if (game) { game.enabled = true; game.tag = "MainCamera"; } game = null; }
        void Loaded(Scene s, LoadSceneMode m) { game = null; blink = 1; }
        /// <summary>How many units of the world are one metre of your own movement. Tiny animals see a huge world; big ones see it life-size.</summary>
        static float Size(string scene, float near) => scene switch { "Rex" => 3.33f, "Title" => 1, _ => near < .09f ? 1.5f : near < .11f ? 3 : near < .2f ? 8 : 10 };
        void Find()
        {
            foreach (var c in Camera.allCameras) if (c != eye && c.CompareTag("MainCamera")) game = c; if (!game && SceneManager.GetActiveScene().name == "Title") foreach (var c in Camera.allCameras) if (c != eye) game = c; /* its camera has no tag */ if (!game) return; string n = SceneManager.GetActiveScene().name; Scale = Size(n, game.nearClipPlane); Menu = n == "Title";
            game.enabled = false; game.tag = "Untagged"; eye.nearClipPlane = game.nearClipPlane; eye.farClipPlane = game.farClipPlane; eye.allowHDR = game.allowHDR; rig.localScale = Vector3.one * Scale; fresh = true; was3 = game.transform.position; yawWas = Yaw(game.transform);
            var d = game.GetUniversalAdditionalCameraData(); var k = eye.GetUniversalAdditionalCameraData(); k.volumeLayerMask = d.volumeLayerMask; k.renderShadows = d.renderShadows; k.requiresColorOption = d.requiresColorOption; k.requiresDepthOption = d.requiresDepthOption; k.dithering = d.dithering; k.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }
        public static float Scale { get; private set; } = 1; /// <summary>The first page: no animal, the sheet stands still.</summary>
        public static bool Menu { get; private set; }

        /// <summary>For the tests: what both eyes see, every few seconds.</summary>
        System.Collections.IEnumerator Eyes(string dir) { System.IO.Directory.CreateDirectory(dir); for (int n = 1; n < 400; n++) { yield return new WaitForSecondsRealtime(3); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(ScreenCapture.StereoScreenCaptureMode.BothEyes); System.IO.File.WriteAllBytes($"{dir}/{n:000}.jpg", t.EncodeToJPG(88)); if (n == 1) Debug.Log($"[Vr] eyes {t.width}x{t.height}, each {XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight}, {XRSettings.loadedDeviceName}, {XRSettings.stereoRenderingMode}"); Destroy(t); } }

        /// <summary>For the tests: in every chapter (or those after -vrIn, with commas) the head turns aside, up and down, and the animal must follow it; then the pause page.</summary>
        System.Collections.IEnumerator Turns(string dir)
        {
            System.IO.Directory.CreateDirectory(dir); var rep = new System.Text.StringBuilder(); int bad = 0; var all = (GameArgs.Value("-vrIn") ?? "Title,Cell,Dawn,River,Swamp,Gorgon,Burrow,Glide,Forest,Rex,Canopy,Owl,Stream,Estuary,Sea,Giant,Mega,Valley,Cat,Ape,Lake,Ice,Mammoth,Lion").Split(',');
            System.Collections.IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(flat ? ScreenCapture.StereoScreenCaptureMode.LeftEye : ScreenCapture.StereoScreenCaptureMode.BothEyes); System.IO.File.WriteAllBytes($"{dir}/{n}.jpg", t.EncodeToJPG(90)); Destroy(t); }
            foreach (var s in all)
            {
                Pad.Scripted = false; FakeLook = Vector2.zero; Chapters.Open(s == "Title" ? null : s); yield return new WaitForSecondsRealtime(s == "Title" ? 5 : 15); yield return Shot(s + "_1"); if (s != "Title") { Pad.Scripted = Words.Patient = true; for (int q = 0; q < 3; q++) { Words.SPress = true; yield return new WaitForSecondsRealtime(.8f); } Words.SPress = Words.Patient = Pad.Scripted = false; yield return new WaitForSecondsRealtime(4); /* the opening card waits for a button and holds the animal still until then */ } if (s == "Title") { Pad.Scripted = true; Pad.SUse = true; yield return new WaitForSecondsRealtime(1.5f); yield return Shot("Title_2"); Pad.SBack = true; yield return new WaitForSecondsRealtime(.5f); continue; } if (!game) { rep.AppendLine($"FAIL  {s}: no camera"); bad++; continue; }
                string line = ""; bool ok = true; foreach (var k in new[] { new Vector2(50, 12), new Vector2(-50, -12), new Vector2(0, 0) })
                {
                    float off = yawOff; FakeLook = k; float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; yield return new WaitForSecondsRealtime(1.5f); float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - t0); var head = Quaternion.Euler(0, yawOff, 0) * hr * Vector3.forward; var body = game.transform.forward; float a = Mathf.DeltaAngle(Mathf.Atan2(head.x, head.z) * Mathf.Rad2Deg, Mathf.Atan2(body.x, body.z) * Mathf.Rad2Deg), b = (Mathf.Asin(body.y) - Mathf.Asin(head.y)) * Mathf.Rad2Deg, roll = Mathf.Abs(Mathf.DeltaAngle(0, eye.transform.eulerAngles.z)), far = (eye.transform.position - game.transform.position).magnitude / Scale, own = Mathf.Abs(Mathf.DeltaAngle(off, yawOff));
                    bool good = Mathf.Abs(a) < 5 && Mathf.Abs(b) < 8 && roll < .5f && far < .35f && own < 1; ok &= good; line += $" | look {k.x:0},{k.y:0}: body off {a:0.0} {b:0.0}, roll {roll:0.0}, eyes {far * 100:0} cm away, world turned {own:0.0}, {fps:0} fps"; if (k.x == 50) yield return Shot(s + "_2");
                }
                if (!ok) bad++; rep.AppendLine($"{(ok ? "ok   " : "FAIL ")} {s}{line}"); Pad.Scripted = true; Pad.SPause = true; yield return null; Pad.SPause = false; yield return new WaitForSecondsRealtime(.6f); yield return Shot(s + "_3"); System.IO.File.WriteAllText(dir + "/report.txt", rep.ToString());
            }
            rep.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); System.IO.File.WriteAllText(dir + "/report.txt", rep.ToString()); Application.Quit();
        }

        // ---- the head
        Vector3 hp, rest; Quaternion hr = Quaternion.identity; float yawOff, blink, yawWas, turnArm, lost, tunnel; Vector3 was3; bool fresh; static int lookAt = -9; static Vector2 steer;
        /// <summary>Head of the tests: where it looks (degrees to the right, up) and leans, in metres.</summary>
        public static Vector2 FakeLook; public static Vector3 FakeLean;
        [System.Runtime.InteropServices.DllImport("mock_api", EntryPoint = "MockRuntime_SetReferenceSpace")] static extern void MockSpace(int space, Vector3 at, Quaternion q, uint flags); [System.Runtime.InteropServices.DllImport("mock_api", EntryPoint = "MockRuntime_SetView")] static extern void MockView(int kind, int eye, Vector3 at, Quaternion q, Vector4 fov);
        void Head()
        {
            if (!flat && GameArgs.Has("-vrMock"))
            {   // the pretend headset: the same head as above, with two eyes 64 mm apart
                if (GameArgs.Has("-vrSwing")) FakeLook = new Vector2(Mathf.Sin(Time.unscaledTime * .9f) * 35, Mathf.Sin(Time.unscaledTime * .6f) * 15); var q = Quaternion.Euler(-FakeLook.y, FakeLook.x, 0); var at = new Vector3(0, 1.2f, 0) + FakeLean; MockSpace(1, at, q, 15); for (int i = 0; i < 2; i++) MockView(2, i, at + q * new Vector3(i == 0 ? -.032f : .032f, 0, 0), q, i == 0 ? new Vector4(-.94f, .70f, .84f, -.96f) : new Vector4(-.70f, .94f, .84f, -.96f));
            }
            if (flat) { if (GameArgs.Has("-vrSwing")) FakeLook = new Vector2(Mathf.Sin(Time.unscaledTime * .9f) * 35, Mathf.Sin(Time.unscaledTime * .6f) * 15); hr = Quaternion.Euler(-FakeLook.y, FakeLook.x, 0); hp = new Vector3(0, 1.2f, 0) + FakeLean; return; }
            var d = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye); if (d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out var p)) hp = p; if (d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out var r) && r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w > .5f) hr = r;
        }
        static float Yaw(Transform t) => Yaw(t.rotation); static float Yaw(Quaternion q) { var f = q * Vector3.forward; if (f.y * f.y > .9f) f = q * (f.y > 0 ? Vector3.down : Vector3.up); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        /// <summary>What the game gets instead of the right stick, in degrees this frame: towards where you look.</summary>
        public static Vector2 Steer() { lookAt = Time.frameCount; return steer; }
        void Update()
        {
            if (!game) Find(); if (!game) return; Head(); Sharp(); if (touch != null) Touch(); Choices(); if (page == null || page.width != Screen.width || page.height != Screen.height) { if (page) { page.Release(); Destroy(page); } /* texts are always laid out for the whole window: a smaller sheet showed only its top left part (a 4K screen: no gauges, half a menu) */ page = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, anisoLevel = 8 }; panel.mainTexture = page; } lens.aspect = Wide / 1080;
            if (!Menu && Time.timeScale > 0 && !Pad.Scripted)
            {
                float x = Pad.Turning; if (Steps) { if (Mathf.Abs(x) < .35f) turnArm = 0; else if (Mathf.Abs(x) > .7f && turnArm == 0) { turnArm = 1; yawOff += 30 * Mathf.Sign(x); blink = Mathf.Max(blink, .55f); } } else yawOff += x * Mathf.Abs(x) * 110 * Time.deltaTime;
            }
            var l = Quaternion.Inverse(game.transform.rotation) * (Quaternion.Euler(0, yawOff, 0) * hr * Vector3.forward); float h = new Vector2(l.x, l.z).magnitude, k = 1 - Mathf.Exp(-Time.deltaTime * 32); steer = new Vector2(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg * Mathf.Clamp01(h * 2.5f), Mathf.Asin(Mathf.Clamp(l.y, -1, 1)) * Mathf.Rad2Deg) * k;
        }
        /// <summary>After everything has moved: the eyes go to where the game's camera is.</summary>
        void Place(bool again)
        {
            if (!game) return; if (again) Head(); var g = game.transform; float yaw = Yaw(g), dt = Time.unscaledDeltaTime;
            if (!again)
            {
                float turned = Mathf.Abs(Mathf.DeltaAngle(yawWas, yaw)), gone = (g.position - was3).magnitude; bool self = Time.frameCount - lookAt < 3 && !Pad.Scripted && !Menu; bool jump = gone > Mathf.Max(25, Scale * 6) || turned > 60;
                if (fresh || jump) { yawOff = yaw - Yaw(hr); rest = hp; fresh = false; blink = 1; low = g.position.y; } else if (Pad.Scripted && !GameArgs.Has("-vrFree")) yawOff += Mathf.DeltaAngle(yawWas, yaw);
                else if (!self && Time.timeScale > 0) { lost = Mathf.Abs(Mathf.DeltaAngle(Yaw(Quaternion.Euler(0, yawOff, 0) * hr), yaw)) > 50 ? lost + dt : 0; if (lost > .5f) { yawOff = yaw - Yaw(hr); blink = 1; lost = 0; } } // a scene that shows something: a cut, never a turn that you did not make
                float fast = Mathf.Clamp01((gone / Mathf.Max(Time.deltaTime, .001f) / Scale - 1.5f) / 5); if (Time.timeScale == 0 || jump) fast = 0; tunnel = Mathf.MoveTowards(tunnel, Ring ? fast : 0, dt * 2.5f); yawWas = yaw; was3 = g.position; blink = Mathf.MoveTowards(blink, 0, dt * 3.2f);
                low = Mathf.Lerp(low, g.position.y, 1 - Mathf.Exp(-dt * 9)); low = Mathf.Clamp(low, g.position.y - .06f * Scale, g.position.y + .06f * Scale); // the nodding of each step
            }
            Vector3 lean = hp - rest; const float Most = .3f; if (lean.magnitude > Most) { rest += lean - lean.normalized * Most; lean = hp - rest; } var turn = Quaternion.Euler(0, yawOff, 0); rig.SetPositionAndRotation(new Vector3(g.position.x, low, g.position.z) - turn * (rest * Scale), turn); eye.transform.localPosition = hp; eye.transform.localRotation = hr;
        }
        float low, hold; Quaternion sheetAt = Quaternion.identity; bool placed;
        void Late()
        {
            if (!game || !On) return; bool first = done != Time.frameCount; done = Time.frameCount; Place(!first); if (!first) return; eye.clearFlags = game.clearFlags; eye.backgroundColor = Menu ? new Color(.012f, .016f, .013f) : game.backgroundColor; if (Menu) { eye.clearFlags = CameraClearFlags.SolidColor; eye.cullingMask = 1; } else eye.cullingMask = game.cullingMask; if (flat) eye.fieldOfView = 80;
            // the sheet follows the head softly; while a menu or a card is up it stands still, unless you turn well away from it
            var e = hr.eulerAngles; var want = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -60, 60) * .8f, e.y, 0); float off = Quaternion.Angle(sheetAt, want), dt = Time.unscaledDeltaTime; bool still = Time.timeScale == 0 || Menu || Guide.Up; if (!placed || blink == 1) { sheetAt = want; placed = true; } else if (still) { if (off > 38) hold = 1; if (hold > 0) { sheetAt = Quaternion.Slerp(sheetAt, want, 1 - Mathf.Exp(-dt * 4)); if (off < 4) hold = 0; } } else if (off > 2) sheetAt = Quaternion.Slerp(sheetAt, want, (1 - Mathf.Exp(-dt * 7)) * Mathf.Clamp01((off - 2) / 8));
            lens.fieldOfView = High; lens.transform.localPosition = hp; lens.transform.localRotation = sheetAt; lens.nearClipPlane = eye.nearClipPlane; float d = Far, h = 2 * d * Mathf.Tan(High * .5f * Mathf.Deg2Rad); sheet.transform.localPosition = new Vector3(0, 0, d); sheet.transform.localScale = new Vector3(h * lens.aspect, h, 1);
            var c = covers; if (blink > 0) c = Over(c, new Color(0, 0, 0, Mathf.SmoothStep(0, 1, blink))); cover.SetColor("_Cover", c); cover.SetColor("_Edge", Color.clear); cover.SetFloat("_Tunnel", tunnel);
        }
        int done = -1;

        // ---- the sheet
        Color covers, covers1; static Color Over(Color under, Color c) { float a = c.a + under.a * (1 - c.a); if (a < .001f) return Color.clear; var r = (c * c.a + under * (under.a * (1 - c.a))) / a; r.a = a; return r; }
        /// <summary>true: this box over the whole screen goes round the player instead of on the sheet.</summary>
        public static bool Takes(Rect r, Color c) { if (!On || !I || Menu || Guide.Up || r.x > 1 || r.y > 1 || r.height < 1078 || r.width < Wide - 2) return false; if (Event.current.type == EventType.Repaint) { { I.covers1 = Over(I.covers1, c); if (c.a > .5f && c.maxColorComponent < .2f && I.page && RenderTexture.active == I.page) GL.Clear(false, true, Color.clear); /* what lay under it is gone, as on the screen */ } } return true; }
        /// <summary>How wide the sheet is, 1080 high: narrower while you play, so that nothing sits at the edge of what you can see.</summary>
        public static float Wide => Menu || Guide.Up ? 1920 : Still ? 1620 : 1440;
        internal void PageStart() { if (!page) return; covers1 = Color.clear; before = RenderTexture.active; RenderTexture.active = page; GL.Clear(true, true, Color.clear); } RenderTexture before;
        internal void PageEnd() { if (!page) return; RenderTexture.active = before; page.GenerateMips(); covers = covers1; if (flat || GameArgs.Has("-vrPage")) return; }

        // ---- the two controllers, as one gamepad: A B X Y, sticks and triggers as on a gamepad; either grip = the shoulder buttons; the right stick up or down = the next or last thing you carry
        void Touch()
        {
            var L = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); var R = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); if (!L.isValid && !R.isValid) return; bool B(UnityEngine.XR.InputDevice d, InputFeatureUsage<bool> u) => d.TryGetFeatureValue(u, out var v) && v; float F(UnityEngine.XR.InputDevice d, InputFeatureUsage<float> u) => d.TryGetFeatureValue(u, out var v) ? v : 0; Vector2 S(UnityEngine.XR.InputDevice d) => d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var v) ? v : Vector2.zero;
            var s = new GamepadState { leftStick = S(L), rightStick = S(R), leftTrigger = F(L, UnityEngine.XR.CommonUsages.trigger), rightTrigger = F(R, UnityEngine.XR.CommonUsages.trigger) }; float up = s.rightStick.y; bool page = Time.timeScale == 0 || Menu;
            s = s.WithButton(GamepadButton.South, B(R, UnityEngine.XR.CommonUsages.primaryButton)).WithButton(GamepadButton.East, B(R, UnityEngine.XR.CommonUsages.secondaryButton)).WithButton(GamepadButton.West, B(L, UnityEngine.XR.CommonUsages.primaryButton)).WithButton(GamepadButton.North, B(L, UnityEngine.XR.CommonUsages.secondaryButton)).WithButton(GamepadButton.LeftStick, B(L, UnityEngine.XR.CommonUsages.primary2DAxisClick)).WithButton(GamepadButton.RightStick, B(R, UnityEngine.XR.CommonUsages.primary2DAxisClick))
                .WithButton(GamepadButton.LeftShoulder, F(L, UnityEngine.XR.CommonUsages.grip) > .6f).WithButton(GamepadButton.RightShoulder, F(R, UnityEngine.XR.CommonUsages.grip) > .6f).WithButton(GamepadButton.Start, B(L, UnityEngine.XR.CommonUsages.menuButton)).WithButton(GamepadButton.Select, page && B(R, UnityEngine.XR.CommonUsages.primary2DAxisClick)).WithButton(page ? GamepadButton.DpadUp : GamepadButton.DpadRight, up > .7f).WithButton(page ? GamepadButton.DpadDown : GamepadButton.DpadLeft, up < -.7f);
            if (!Same(s, sent)) { sent = s; InputSystem.QueueStateEvent(touch, s); }
        }
        /// <summary>The headset's own controllers are in use: their buttons have other names.</summary>
        public static bool Hands => On && I && I.touch != null && (Gamepad.current == I.touch || Gamepad.all.Count == 1);
        public static string Name(string pad) => pad switch { "Right bumper" => "Either grip", "LB  RB" => "Grips", "Start" => "Menu button", "View" => "Press the right stick", "D-pad" or "D-pad left and right" or "Left on the cross" => "Right stick", "Left stick or D-pad" or "Stick or D-pad" => "Left stick", _ => pad };
        /// <summary>The pause page: how you turn, the ring, and looking straight ahead again.</summary>
        void Choices()
        {
            if (Time.timeScale != 0 || Menu || Guide.Up || Pad.Scripted || Gamepad.current == null) { var k = Keyboard.current; if (k == null || Time.timeScale != 0 || Menu || Guide.Up || Pad.Scripted) return; if (k.tKey.wasPressedThisFrame) Flip(0); if (k.rKey.wasPressedThisFrame) Flip(1); if (k.cKey.wasPressedThisFrame) Flip(2); return; }
            var g = Gamepad.current; if (g.leftStickButton.wasPressedThisFrame) Flip(0); if (g.leftShoulder.wasPressedThisFrame) Flip(1); if (g.rightShoulder.wasPressedThisFrame) Flip(2);
        }
        static void Flip(int w) { if (w == 0) Steps = !Steps; else if (w == 1) Ring = !Ring; else Centre(); if (w < 2) PlayerPrefs.Save(); Sfx.Play("pickup", .3f); }
        public static string[] Lines() => new[] { $"{(Hands ? "Press the left stick" : Pad.N("Press the left stick", "T"))}: you turn {(Steps ? "in steps" : "smoothly")}", $"{(Hands ? "Left grip" : Pad.N("Left bumper", "R"))}: the dark ring while you move is {(Ring ? "on" : "off")}", $"{(Hands ? "Right grip" : Pad.N("Right bumper", "C"))}: make this direction straight ahead" };
        GamepadState sent; static bool Same(GamepadState a, GamepadState b) => a.buttons == b.buttons && a.leftStick == b.leftStick && a.rightStick == b.rightStick && a.leftTrigger == b.leftTrigger && a.rightTrigger == b.rightTrigger;
        public static void Buzz(float low, float high) { if (!On || flat) return; float a = Mathf.Clamp01(Mathf.Max(low, high * .8f)); foreach (var n in new[] { XRNode.LeftHand, XRNode.RightHand }) { var d = InputDevices.GetDeviceAtXRNode(n); if (!d.isValid) continue; if (a < .01f) d.StopHaptics(); else d.SendHapticImpulse(0, a, .2f); } }
        /// <summary>Puts "ahead" where you are looking now.</summary>
        public static void Centre() { if (I) { I.fresh = true; I.placed = false; } }
    }
}
