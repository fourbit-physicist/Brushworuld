using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace GalleryEditor
{
    /// Two steps for the menu or for batchmode. `Headset` writes the OpenXR settings, once. `Windows` builds the player.
    public static class Setup
    {
        const string Scene = "Assets/Gallery/Gallery.unity";

        [MenuItem("Gallery/Set up the headset")]
        public static void Headset()
        {
            Directory.CreateDirectory("Assets/XR");
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget per))
            {
                per = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, per, true);
            }
            const BuildTargetGroup group = BuildTargetGroup.Standalone;
            if (!per.HasSettingsForBuildTarget(group)) per.CreateDefaultSettingsForBuildTarget(group);
            if (!per.HasManagerSettingsForBuildTarget(group)) per.CreateDefaultManagerSettingsForBuildTarget(group);
            var general = per.SettingsForBuildTarget(group);
            general.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(general.AssignedSettings, "UnityEngine.XR.OpenXR.OpenXRLoader", group);

            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            openxr.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;
            // In batchmode nothing has filled the feature list yet, and with it empty the player talks to a pretend headset.
            FeatureHelpers.RefreshFeatures(group);
            foreach (var f in openxr.GetFeatures<OpenXRFeature>())
                f.enabled = f is OculusTouchControllerProfile || f is ValveIndexControllerProfile ||
                            f is HTCViveControllerProfile || f is KHRSimpleControllerProfile || f is EyeGazeInteraction;
            EditorUtility.SetDirty(openxr);
            AssetDatabase.SaveAssets();
            Debug.Log("Gallery: the headset is set up");
        }

        [MenuItem("Gallery/Build for Windows")]
        public static void Windows()
        {
            var report = BuildPipeline.BuildPlayer(new[] { Scene }, "Build/Gallery.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
            var good = report.summary.result == BuildResult.Succeeded;
            Debug.Log("Gallery: the build " + (good ? "is in unity/Build" : "failed"));
            if (Application.isBatchMode) EditorApplication.Exit(good ? 0 : 1);
        }
    }
}
