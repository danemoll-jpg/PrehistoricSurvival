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
        /// <summary>Turning with the right stick: in steps (kinder to the stomach) or smoothly. Ring: the sides darken while you move.</summary>
        public static bool Steps { get => PlayerPrefs.GetInt("vrSteps", 1) == 1; set => PlayerPrefs.SetInt("vrSteps", value ? 1 : 0); } public static bool Ring { get => PlayerPrefs.GetInt("vrRing", 1) == 1; set => PlayerPrefs.SetInt("vrRing", value ? 1 : 0); } public static bool Wanted { get => PlayerPrefs.GetInt("vrOn", 0) == 1; set { PlayerPrefs.SetInt("vrOn", value ? 1 : 0); PlayerPrefs.Save(); } }
        static bool flat;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init() { On = false; flat = GameArgs.Has("-vrFlat"); if (flat || GameArgs.Has("-vr") || (Wanted && GameArgs.Value("-psCheck") == null)) Begin(); }
        /// <summary>false: no headset was found (Trouble says so in words for the player).</summary>
        public static bool Begin()
        {
            if (On) return true; Trouble = null;
            if (!flat)
            {
                var m = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null; try { if (m) { if (!m.isInitializationComplete) m.InitializeLoaderSync(); if (m.activeLoader) m.StartSubsystems(); } } catch (System.Exception e) { Debug.LogWarning("[Vr] " + e); }
                var ds = new List<XRDisplaySubsystem>(); SubsystemManager.GetSubsystems(ds); if (!m || !m.activeLoader || ds.Count == 0) { if (m && m.isInitializationComplete) m.DeinitializeLoader(); Trouble = "No headset was found. Connect it to the PC first, then try again."; Debug.Log("[Vr] no headset"); return false; }
            }
            On = true; var g = new GameObject("Headset"); DontDestroyOnLoad(g); g.AddComponent<Vr>(); return true;
        }
        public static void End()
        {
            if (!On) return; On = false; if (I) { I.GiveBack(); Destroy(I.gameObject); I = null; } var m = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null; if (!flat && m && m.isInitializationComplete) { m.StopSubsystems(); m.DeinitializeLoader(); }
        }

        // ---- set up
        Camera eye, game; Transform rig; Material panel, cover; MeshRenderer sheet; RenderTexture page; Camera lens; UniversalRenderPipelineAsset was; VolumeProfile quiet; GameObject vol; Gamepad touch;
        /// <summary>The camera the marks on the sheet are worked out with: it sees exactly what the sheet covers.</summary>
        public static Camera Lens => I.lens; public static Camera Eye => I ? I.eye : null; const float High = 46, Far = 1.7f;
        void Awake()
        {
            I = this; rig = new GameObject("Rig").transform; rig.SetParent(transform, false); var e = new GameObject("Eye"); e.transform.SetParent(rig, false); eye = e.AddComponent<Camera>(); e.tag = "MainCamera"; eye.stereoTargetEye = StereoTargetEyeMask.Both; eye.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            lens = new GameObject("Lens").AddComponent<Camera>(); lens.transform.SetParent(rig, false); lens.enabled = false; lens.fieldOfView = High;
            panel = new Material(Resources.Load<Shader>("Vr/VrPanel")); cover = new Material(Resources.Load<Shader>("Vr/VrCover")); sheet = Quad("Sheet", lens.transform, panel); var c = Quad("Round", e.transform, cover); c.GetComponent<MeshFilter>().sharedMesh = Shell();
            Application.onBeforeRender += Late; SceneManager.sceneLoaded += Loaded; gameObject.AddComponent<VrPageStart>(); gameObject.AddComponent<VrPageEnd>(); Lighter(); touch = flat ? null : InputSystem.AddDevice<Gamepad>("Touch"); if (!flat) QualitySettings.vSyncCount = 0;
            var q = new GameObject("Calm picture"); q.transform.SetParent(transform, false); vol = q; var v = q.AddComponent<Volume>(); v.isGlobal = true; v.priority = 1000; quiet = ScriptableObject.CreateInstance<VolumeProfile>(); quiet.Add<MotionBlur>(true).intensity.Override(0); quiet.Add<DepthOfField>(true).mode.Override(DepthOfFieldMode.Off); quiet.Add<Vignette>(true).intensity.Override(0); quiet.Add<FilmGrain>(true).intensity.Override(0); quiet.Add<ChromaticAberration>(true).intensity.Override(0); quiet.Add<LensDistortion>(true).intensity.Override(0); v.sharedProfile = quiet;
        }
        static MeshRenderer Quad(string n, Transform up, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = n; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(up, false); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; return r; }
        /// <summary>A bowl in front of the eyes, wide enough for any headset.</summary>
        static Mesh Shell() { const int A = 32, B = 12; var v = new List<Vector3> { Vector3.forward }; var t = new List<int>(); for (int b = 1; b <= B; b++) for (int a = 0; a < A; a++) { float p = b * 84f / B * Mathf.Deg2Rad, q = a * Mathf.PI * 2 / A; v.Add(new Vector3(Mathf.Sin(p) * Mathf.Cos(q), Mathf.Sin(p) * Mathf.Sin(q), Mathf.Cos(p))); } for (int a = 0; a < A; a++) { int n = (a + 1) % A; t.AddRange(new[] { 0, 1 + a, 1 + n }); for (int b = 0; b < B - 1; b++) { int o = 1 + b * A; t.AddRange(new[] { o + a, o + A + a, o + n, o + n, o + A + a, o + A + n }); } } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); return m; }
        /// <summary>Two pictures at a high rate: the lighter one, with a sharpness that can be set (-vrScale).</summary>
        void Lighter() { was = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline; var u = Instantiate(was); u.renderScale = float.TryParse(GameArgs.Value("-vrScale"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : .8f; u.upscalingFilter = UpscalingFilterSelection.Linear; u.shadowDistance = 140; u.mainLightShadowmapResolution = 2048; u.shadowCascadeCount = 2; lod = QualitySettings.lodBias; QualitySettings.lodBias = 1.1f; QualitySettings.renderPipeline = u; } float lod;
        void OnDestroy() { Application.onBeforeRender -= Late; SceneManager.sceneLoaded -= Loaded; if (was) QualitySettings.renderPipeline = was; QualitySettings.lodBias = lod; QualitySettings.vSyncCount = 1; if (touch != null) InputSystem.RemoveDevice(touch); if (page) page.Release(); Destroy(quiet); }
        void GiveBack() { if (game) { game.enabled = true; game.tag = "MainCamera"; } game = null; }
        void Loaded(Scene s, LoadSceneMode m) { game = null; blink = 1; }
        /// <summary>How many units of the world are one metre of your own movement. Tiny animals see a huge world; big ones see it life-size.</summary>
        static float Size(string scene, float near) => scene switch { "Rex" => 3.33f, "Title" => 1, _ => near < .09f ? 1.5f : near < .11f ? 3 : near < .2f ? 8 : 10 };
        void Find()
        {
            foreach (var c in Camera.allCameras) if (c != eye && c.CompareTag("MainCamera")) game = c; if (!game) return; string n = SceneManager.GetActiveScene().name; Scale = Size(n, game.nearClipPlane); Menu = n == "Title";
            game.enabled = false; game.tag = "Untagged"; eye.nearClipPlane = game.nearClipPlane; eye.farClipPlane = game.farClipPlane; eye.allowHDR = game.allowHDR; rig.localScale = Vector3.one * Scale; fresh = true; was3 = game.transform.position; yawWas = Yaw(game.transform);
            var d = game.GetUniversalAdditionalCameraData(); var k = eye.GetUniversalAdditionalCameraData(); k.volumeLayerMask = d.volumeLayerMask; k.renderShadows = d.renderShadows; k.requiresColorOption = d.requiresColorOption; k.requiresDepthOption = d.requiresDepthOption; k.dithering = d.dithering; k.antialiasing = AntialiasingMode.None;
        }
        public static float Scale { get; private set; } = 1; /// <summary>The first page: no animal, the sheet stands still.</summary>
        public static bool Menu { get; private set; }

        // ---- the head
        Vector3 hp, rest; Quaternion hr = Quaternion.identity; float yawOff, blink, yawWas, turnArm, lost, tunnel; Vector3 was3; bool fresh; static int lookAt = -9; static Vector2 steer;
        /// <summary>Head of the tests: where it looks (degrees to the right, up) and leans, in metres.</summary>
        public static Vector2 FakeLook; public static Vector3 FakeLean;
        void Head()
        {
            if (flat) { if (GameArgs.Has("-vrSwing")) FakeLook = new Vector2(Mathf.Sin(Time.unscaledTime * .9f) * 35, Mathf.Sin(Time.unscaledTime * .6f) * 15); hr = Quaternion.Euler(-FakeLook.y, FakeLook.x, 0); hp = new Vector3(0, 1.2f, 0) + FakeLean; return; }
            var d = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye); if (d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out var p)) hp = p; if (d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out var r) && r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w > .5f) hr = r;
        }
        static float Yaw(Transform t) => Yaw(t.rotation); static float Yaw(Quaternion q) { var f = q * Vector3.forward; if (f.y * f.y > .9f) f = q * (f.y > 0 ? Vector3.down : Vector3.up); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        /// <summary>What the game gets instead of the right stick, in degrees this frame: towards where you look.</summary>
        public static Vector2 Steer() { lookAt = Time.frameCount; return steer; }
        void Update()
        {
            if (!game) Find(); if (!game) return; Head(); if (touch != null) Touch(); if (page == null || page.width != Mathf.Max(64, Screen.width * 1080 / Screen.height)) { if (page) page.Release(); page = new RenderTexture(Mathf.Max(64, Screen.width * 1080 / Screen.height), 1080, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, anisoLevel = 8 }; panel.mainTexture = page; lens.aspect = page.width / (float)page.height; }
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
            lens.transform.localPosition = hp; lens.transform.localRotation = sheetAt; lens.nearClipPlane = eye.nearClipPlane; float d = Far, h = 2 * d * Mathf.Tan(High * .5f * Mathf.Deg2Rad); sheet.transform.localPosition = new Vector3(0, 0, d); sheet.transform.localScale = new Vector3(h * lens.aspect, h, 1);
            var c = covers; if (blink > 0) c = Over(c, new Color(0, 0, 0, Mathf.SmoothStep(0, 1, blink))); cover.SetColor("_Cover", c); cover.SetColor("_Edge", edges); cover.SetFloat("_Tunnel", tunnel);
        }
        int done = -1;

        // ---- the sheet
        Color covers, edges, covers1, edges1; static Color Over(Color under, Color c) { float a = c.a + under.a * (1 - c.a); if (a < .001f) return Color.clear; var r = (c * c.a + under * (under.a * (1 - c.a))) / a; r.a = a; return r; }
        /// <summary>true: this box over the whole screen goes round the player instead of on the sheet.</summary>
        public static bool Takes(Rect r, Color c, bool sides) { if (!On || !I || Menu || Guide.Up || r.x > 1 || r.y > 1 || r.height < 1078 || r.width < 1080f * Screen.width / Screen.height - 2) return false; if (Event.current.type == EventType.Repaint) { if (sides) I.edges1 = Over(I.edges1, c); else I.covers1 = Over(I.covers1, c); } return true; }
        internal void PageStart() { if (!page) return; covers1 = edges1 = Color.clear; before = RenderTexture.active; RenderTexture.active = page; GL.Clear(true, true, Color.clear); } RenderTexture before;
        internal void PageEnd() { if (!page) return; RenderTexture.active = before; page.GenerateMips(); covers = covers1; edges = edges1; if (flat || GameArgs.Has("-vrPage")) return; }

        // ---- the two controllers, as one gamepad: A B X Y, sticks and triggers as on a gamepad; either grip = the shoulder buttons; the right stick up or down = the next or last thing you carry
        void Touch()
        {
            var L = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); var R = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); if (!L.isValid && !R.isValid) return; bool B(UnityEngine.XR.InputDevice d, InputFeatureUsage<bool> u) => d.TryGetFeatureValue(u, out var v) && v; float F(UnityEngine.XR.InputDevice d, InputFeatureUsage<float> u) => d.TryGetFeatureValue(u, out var v) ? v : 0; Vector2 S(UnityEngine.XR.InputDevice d) => d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var v) ? v : Vector2.zero;
            var s = new GamepadState { leftStick = S(L), rightStick = S(R), leftTrigger = F(L, UnityEngine.XR.CommonUsages.trigger), rightTrigger = F(R, UnityEngine.XR.CommonUsages.trigger) }; float up = s.rightStick.y; bool page = Time.timeScale == 0 || Menu;
            s = s.WithButton(GamepadButton.South, B(R, UnityEngine.XR.CommonUsages.primaryButton)).WithButton(GamepadButton.East, B(R, UnityEngine.XR.CommonUsages.secondaryButton)).WithButton(GamepadButton.West, B(L, UnityEngine.XR.CommonUsages.primaryButton)).WithButton(GamepadButton.North, B(L, UnityEngine.XR.CommonUsages.secondaryButton)).WithButton(GamepadButton.LeftStick, B(L, UnityEngine.XR.CommonUsages.primary2DAxisClick)).WithButton(GamepadButton.RightStick, B(R, UnityEngine.XR.CommonUsages.primary2DAxisClick))
                .WithButton(GamepadButton.LeftShoulder, F(L, UnityEngine.XR.CommonUsages.grip) > .6f).WithButton(GamepadButton.RightShoulder, F(R, UnityEngine.XR.CommonUsages.grip) > .6f).WithButton(GamepadButton.Start, B(L, UnityEngine.XR.CommonUsages.menuButton)).WithButton(page ? GamepadButton.DpadUp : GamepadButton.DpadRight, up > .7f).WithButton(page ? GamepadButton.DpadDown : GamepadButton.DpadLeft, up < -.7f);
            if (!Same(s, sent)) { sent = s; InputSystem.QueueStateEvent(touch, s); }
        }
        GamepadState sent; static bool Same(GamepadState a, GamepadState b) => a.buttons == b.buttons && a.leftStick == b.leftStick && a.rightStick == b.rightStick && a.leftTrigger == b.leftTrigger && a.rightTrigger == b.rightTrigger;
        public static void Buzz(float low, float high) { if (!On || flat) return; float a = Mathf.Clamp01(Mathf.Max(low, high * .8f)); foreach (var n in new[] { XRNode.LeftHand, XRNode.RightHand }) { var d = InputDevices.GetDeviceAtXRNode(n); if (!d.isValid) continue; if (a < .01f) d.StopHaptics(); else d.SendHapticImpulse(0, a, .2f); } }
        /// <summary>Puts "ahead" where you are looking now.</summary>
        public static void Centre() { if (I) { I.fresh = true; I.placed = false; } }
    }
}
