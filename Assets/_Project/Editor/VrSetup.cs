using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Prehistoric.EditorTools
{
    // The headset (OpenXR): off until the game starts it itself (Core/Vr.cs). PS_MOCK=1 builds a copy with Unity's pretend headset, only for tests and never for a release.
    public static class VrSetup
    {
        /// <summary>Takes out the line that makes Windows open the headset's program at every start of the game, also for players without one.</summary>
        public static void Quiet(string dir) { string f = dir + "/PrimalLegacy_Data/boot.config"; if (System.IO.File.Exists(f)) System.IO.File.WriteAllLines(f, System.IO.File.ReadAllLines(f).Where(l => !l.StartsWith("xrsdk-pre-init"))); }
        public static void Mock() { System.Environment.SetEnvironmentVariable("PS_MOCK", "1"); Run(); ProjectSetup.Build(); }
        public static void Real() { System.Environment.SetEnvironmentVariable("PS_MOCK", null); Run(); ProjectSetup.Build(); }
        public static void Run()
        {
            const string at = ProjectSetup.Set + "XR.asset"; var g = BuildTargetGroup.Standalone;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget all) || !all)
            { all = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(at); if (!all) { all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); AssetDatabase.CreateAsset(all, at); } EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, all, true); }
            if (!all.HasManagerSettingsForBuildTarget(g)) all.CreateDefaultManagerSettingsForBuildTarget(g);
            var s = all.SettingsForBuildTarget(g); s.InitManagerOnStart = false; var m = all.ManagerSettingsForBuildTarget(g); m.automaticLoading = false; m.automaticRunning = false;
            bool ok = m.activeLoaders.Any(l => l is OpenXRLoaderBase) || XRPackageMetadataStore.AssignLoader(m, "UnityEngine.XR.OpenXR.OpenXRLoader", g);
            FeatureHelpers.RefreshFeatures(g); var x = OpenXRSettings.GetSettingsForBuildTargetGroup(g); x.renderMode = OpenXRSettings.RenderMode.MultiPass; x.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None;
            bool mock = System.Environment.GetEnvironmentVariable("PS_MOCK") == "1"; string on = "";
            foreach (var f in x.GetFeatures()) { string n = f.GetType().Name; bool want = n.StartsWith("OculusTouch") || n.StartsWith("MetaQuestTouch") || n.StartsWith("ValveIndex") || (mock && n == "MockRuntime"); f.enabled = want; if (want) on += " " + n; if (n == "MockRuntime") { var o = new SerializedObject(f); o.FindProperty("ignoreValidationErrors").boolValue = true; o.ApplyModifiedPropertiesWithoutUndo(); } EditorUtility.SetDirty(f); }
            EditorUtility.SetDirty(x); EditorUtility.SetDirty(all); EditorUtility.SetDirty(s); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); Debug.Log($"[Setup] headset: loader {ok}, start by itself {s.InitManagerOnStart}, on:{on}");
        }
    }
}
