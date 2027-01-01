using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prehistoric.EditorTools
{
    // Project settings, render pipeline and texture import settings, made the same way every time (re-runnable). See CLAUDE.md for the commands.
    public static class ProjectSetup
    {
        public const string Set = "Assets/_Project/Settings/", Tex = "Assets/_Project/Art/Textures/", Scene = "Assets/_Project/Scenes/Forest.unity"; public static readonly string[] Scenes = { "Assets/_Project/Scenes/Title.unity", Scene, "Assets/_Project/Scenes/River.unity", "Assets/_Project/Scenes/Burrow.unity", "Assets/_Project/Scenes/Canopy.unity", "Assets/_Project/Scenes/Cell.unity", "Assets/_Project/Scenes/Stream.unity", "Assets/_Project/Scenes/Estuary.unity", "Assets/_Project/Scenes/Sea.unity", "Assets/_Project/Scenes/Valley.unity", "Assets/_Project/Scenes/Ape.unity", "Assets/_Project/Scenes/Swamp.unity", "Assets/_Project/Scenes/Owl.unity", "Assets/_Project/Scenes/Giant.unity", "Assets/_Project/Scenes/Mammoth.unity", "Assets/_Project/Scenes/Lion.unity", "Assets/_Project/Scenes/Gorgon.unity", "Assets/_Project/Scenes/Dawn.unity", "Assets/_Project/Scenes/Mega.unity", "Assets/_Project/Scenes/Glide.unity", "Assets/_Project/Scenes/Lake.unity", "Assets/_Project/Scenes/Ice.unity", "Assets/_Project/Scenes/Rex.unity" };
        public static void Run()
        {
            Name(); PlayerSettings.colorSpace = ColorSpace.Linear;
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); so.FindProperty("activeInputHandler").intValue = 1; so.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.visibleInBackground = true; PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SplashScreen.show = false; PlayerSettings.gcIncremental = true;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Textures(); Pipeline(); AssetDatabase.SaveAssets(); Debug.Log("[Setup] done");
        }
        static void Name() { PlayerSettings.companyName = PlayerSettings.productName = "Primal Legacy"; PlayerSettings.bundleVersion = GameVersion.Version; var ic = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Title/icon.png"); if (ic) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ic }, IconKind.Any); }
        static void Textures()
        {
            foreach (var f in Directory.GetFiles(Tex, "*.png"))
            {
                var p = f.Replace('\\', '/'); var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (ti == null) continue; bool n = p.EndsWith("_n.png"), leaf = p.Contains("leaves");
                ti.textureType = n ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = !n; ti.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.anisoLevel = leaf ? 4 : 8; ti.maxTextureSize = leaf ? 4096 : 1024;
                ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = leaf; ti.alphaTestReferenceValue = .45f; ti.alphaSource = n ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
            }
        }
        static void Pipeline()
        {
            Directory.CreateDirectory(Set);
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Set + "Renderer.asset");
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, Set + "Renderer.asset"); ResourceReloader.ReloadAllNullIn(rd, UniversalRenderPipelineAsset.packagePath);
                rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                var ao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion")); ao.name = "Contact shade";
                var mist = ScriptableObject.CreateInstance<MistFeature>(); mist.name = "Mist"; mist.shader = Shader.Find("Hidden/PS/Mist");
                foreach (var f in new[] { ao, mist }) { AssetDatabase.AddObjectToAsset(f, rd); rd.rendererFeatures.Add(f); }
                var a = new SerializedObject(ao); var st = a.FindProperty("m_Settings"); st.FindPropertyRelative("Radius").floatValue = .9f; st.FindPropertyRelative("Intensity").floatValue = 1.6f; st.FindPropertyRelative("DirectLightingStrength").floatValue = .15f;
                st.FindPropertyRelative("Falloff").floatValue = 220f; st.FindPropertyRelative("Downsample").boolValue = true; st.FindPropertyRelative("AfterOpaque").boolValue = false; a.ApplyModifiedPropertiesWithoutUndo();
                rd.SetDirty(); EditorUtility.SetDirty(rd);
            }
            rd.renderingMode = RenderingMode.ForwardPlus;
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Set + "URP.asset"); if (urp == null) { urp = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(urp, Set + "URP.asset"); }
            var u = new SerializedObject(urp); void I(string k, int v) { var p = u.FindProperty(k); if (p != null) p.intValue = v; else Debug.LogWarning("no " + k); } void F(string k, float v) => u.FindProperty(k).floatValue = v; void B(string k, bool v) => u.FindProperty(k).boolValue = v;
            B("m_RequireDepthTexture", true); B("m_SupportsHDR", true); I("m_MSAA", 1); I("m_MainLightShadowmapResolution", 4096); F("m_ShadowDistance", 300); I("m_ShadowCascadeCount", 4); u.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.05f, .16f, .42f);
            B("m_SoftShadowsSupported", true); I("m_SoftShadowQuality", 2); F("m_ShadowDepthBias", .6f); F("m_ShadowNormalBias", .5f); I("m_ColorGradingMode", 1); B("m_UseSRPBatcher", true); I("m_AdditionalLightsRenderingMode", 1); u.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = urp; for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.renderPipeline = urp; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.vSyncCount = 1; QualitySettings.lodBias = 2; }
            var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Set + "Look.asset"); if (vp == null) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, Set + "Look.asset"); }
            T Get<T>() where T : VolumeComponent { if (!vp.TryGet<T>(out var c)) { c = vp.Add<T>(true); AssetDatabase.AddObjectToAsset(c, vp); } return c; }
            var tm = Get<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES); var bl = Get<Bloom>(); bl.threshold.Override(1.05f); bl.intensity.Override(.55f); bl.scatter.Override(.72f);
            var ca = Get<ColorAdjustments>(); ca.postExposure.Override(.42f); ca.contrast.Override(2); ca.saturation.Override(8); var vg = Get<Vignette>(); vg.intensity.Override(.27f); vg.smoothness.Override(.45f);
            var fg = Get<FilmGrain>(); fg.intensity.Override(.16f); fg.response.Override(.8f); var df = Get<DepthOfField>(); df.mode.Override(DepthOfFieldMode.Gaussian); df.gaussianStart.Override(110); df.gaussianEnd.Override(420); df.gaussianMaxRadius.Override(.8f);
            var mb = Get<MotionBlur>(); mb.intensity.Override(.12f); EditorUtility.SetDirty(vp);
        }
        public static void Build()
        {
            if (!GameRig.Building) AssetDatabase.DeleteAsset("Assets/_Project/FilmOnly"); /* never in the game itself */ Name(); AssetDatabase.SaveAssets(); string dir = Path.GetFullPath(System.Environment.GetEnvironmentVariable("PS_BUILD") ?? "Builds/Next"); Directory.CreateDirectory(dir);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = System.Array.FindAll(Scenes, File.Exists), locationPathName = dir + "/PrimalLegacy.exe", target = BuildTarget.StandaloneWindows64 }); VrSetup.Quiet(dir);
            if (File.Exists("Builds/Launcher/PrehistoricSurvival.exe")) File.Copy("Builds/Launcher/PrehistoricSurvival.exe", dir + "/PrehistoricSurvival.exe", true); Directory.CreateDirectory(dir + "/Artwork"); foreach (var f in Directory.GetFiles("SourceArt/Title/Artwork")) File.Copy(f, dir + "/Artwork/" + Path.GetFileName(f), true);
            File.WriteAllText(dir + "/BUILD_INFO.txt", $"Primal Legacy {GameVersion.Version} (build {GameVersion.Build}), {r.summary.result}\n"); Debug.Log($"BUILD {r.summary.result} errors {r.summary.totalErrors} size {r.summary.totalSize / 1048576} MB in {r.summary.totalTime.TotalSeconds:0} s"); if (Application.isBatchMode && !GameRig.Building) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
