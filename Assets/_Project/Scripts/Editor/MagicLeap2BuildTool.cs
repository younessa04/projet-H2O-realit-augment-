using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.OpenXR;

namespace ReactifLimitant.EditorTools
{
    public static class MagicLeap2BuildTool
    {
        [MenuItem("Tools/ReactifLimitant/Build Magic Leap 2 APK")]
        public static void BuildAPK()
        {
            var mlProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>("Assets/Settings/Build Profiles/Android_MagicLeap2.asset");
            if (mlProfile != null)
            {
                BuildProfile.SetActiveBuildProfile(mlProfile);
            }

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86_64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.androidTargetDevices = AndroidTargetDevices.AllDevices;
            PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.DXTC };

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            var androidOpenXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (androidOpenXR != null)
            {
                androidOpenXR.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;
                foreach (var f in androidOpenXR.GetFeatures())
                {
                    if (f == null) continue;
                    string fn = f.GetType().FullName;
                    if (fn.Contains("MagicLeapSecondaryViewSupportFeature") ||
                        fn.Contains("MagicLeapSpatialAnchorsStorageFeature") ||
                        fn.Contains("MagicLeapMeshingFeature") ||
                        fn.Contains("PalmPoseInteraction") ||
                        fn.Contains("XrPerformanceSettingsFeature"))
                    {
                        f.enabled = false;
                        EditorUtility.SetDirty(f);
                    }
                }
                EditorUtility.SetDirty(androidOpenXR);
            }

            AssetDatabase.SaveAssets();

            string outDir = Path.GetFullPath("Builds");
            if (!Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            string apkPath = Path.Combine(outDir, "ar-ch.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/ReactifLimitant_AR.unity" },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            Debug.Log($"[MagicLeap2BuildTool] Result={summary.result} Errors={summary.totalErrors} Warnings={summary.totalWarnings} Size={summary.totalSize} Time={summary.totalTime.TotalSeconds:F1}s Path={summary.outputPath}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
