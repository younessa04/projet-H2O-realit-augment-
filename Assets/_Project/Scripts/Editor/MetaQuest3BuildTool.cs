using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace ReactifLimitant.EditorTools
{
    public static class MetaQuest3BuildTool
    {
        private const string ScenePath = "Assets/_Project/Scenes/ReactifLimitant_AR.unity";
        private const string QuestBuildProfilePath = "Assets/Settings/Build Profiles/Android_Quest3.asset";

        [MenuItem("Tools/ReactifLimitant/Activer Meta Horizon Link (PC VR Play Mode)")]
        public static void EnablePCVRLinkPlayMode()
        {
            SetStandaloneXRStartup(true);
            Debug.Log("[MetaQuest3BuildTool] Mode Meta Horizon Link (PC VR Play Mode) ACTIVÉ. Lancez Horizon Link sur le Quest 3 puis cliquez sur Play !");
        }

        [MenuItem("Tools/ReactifLimitant/Mode PC Souris-Clavier (Sans Casque)")]
        public static void DisablePCVRLinkPlayMode()
        {
            SetStandaloneXRStartup(false);
            Debug.Log("[MetaQuest3BuildTool] Mode PC Souris-Clavier (sans casque) ACTIVÉ pour Play Mode.");
        }

        private static void SetStandaloneXRStartup(bool enable)
        {
            var standaloneXR = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (standaloneXR != null)
            {
                standaloneXR.InitManagerOnStart = enable;
                EditorUtility.SetDirty(standaloneXR);
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tools/ReactifLimitant/Configure Meta Quest 3")]
        public static void ConfigureOnly()
        {
            var questProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>(QuestBuildProfilePath);
            if (questProfile != null)
            {
                BuildProfile.SetActiveBuildProfile(questProfile);
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC };

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            // Enable Meta Quest feature set & required OpenXR features for Quest 3 Passthrough + Hands + Controllers
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);

            foreach (var fs in OpenXRFeatureSetManager.FeatureSetsForBuildTarget(BuildTargetGroup.Android))
            {
                if (fs == null) continue;
                bool wantSet = fs.featureSetId == "com.unity.openxr.featureset.meta";
                fs.isEnabled = wantSet;
            }
            OpenXRFeatureSetManager.SetFeaturesFromEnabledFeatureSets(BuildTargetGroup.Android);

            var androidOpenXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (androidOpenXR != null)
            {
                androidOpenXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                androidOpenXR.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;

                foreach (OpenXRFeature f in androidOpenXR.GetFeatures<OpenXRFeature>())
                {
                    if (f == null) continue;
                    string fn = f.GetType().FullName ?? string.Empty;
                    string tn = f.GetType().Name;

                    bool enable =
                        tn == "MetaQuestFeature" ||
                        tn == "OpenXRCompositionLayersFeature" ||
                        tn == "ARSessionFeature" ||
                        tn == "ARCameraFeature" ||
                        tn == "DisplayUtilitiesFeature" ||
                        tn == "MetaQuestTouchPlusControllerProfile" ||
                        tn == "MetaQuestTouchProControllerProfile" ||
                        tn == "OculusTouchControllerProfile" ||
                        tn == "HandTracking" ||
                        tn == "HandInteractionProfile" ||
                        tn == "HandCommonPosesInteraction" ||
                        tn == "MetaHandTrackingAim";

                    if (enable)
                    {
                        f.enabled = true;
                        EditorUtility.SetDirty(f);
                    }
                    else if (fn.Contains("MockRuntime") || tn == "OculusQuestFeature")
                    {
                        f.enabled = false;
                        EditorUtility.SetDirty(f);
                    }
                }
                EditorUtility.SetDirty(androidOpenXR);
            }

            WireSceneForQuest3Passthrough();
            AssetDatabase.SaveAssets();
            Debug.Log("[MetaQuest3BuildTool] Configuration Quest 3 (ARM64 + OpenXR Meta Passthrough + Touch Plus + Hand Tracking) terminée.");
        }

        private static void WireSceneForQuest3Passthrough()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject xrOrigin = GameObject.Find("XR Origin Hands (XR Rig)");
            Camera mainCam = null;
            if (xrOrigin != null)
            {
                Transform camTr = xrOrigin.transform.Find("Camera Offset/Main Camera");
                if (camTr != null) mainCam = camTr.GetComponent<Camera>();
            }
            if (mainCam == null) mainCam = Camera.main;

            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0f, 0f, 0f, 0f);

                ARCameraManager arCam = mainCam.GetComponent<ARCameraManager>();
                if (arCam == null)
                    arCam = mainCam.gameObject.AddComponent<ARCameraManager>();
                arCam.enabled = true;
                EditorUtility.SetDirty(mainCam.gameObject);
                EditorUtility.SetDirty(arCam);

                var labEnv = Object.FindFirstObjectByType<LabEnvironmentController>();
                if (labEnv != null)
                {
                    var so = new SerializedObject(labEnv);
                    var camProp = so.FindProperty("xrCamera");
                    var arCamProp = so.FindProperty("arCameraManager");
                    if (camProp != null) camProp.objectReferenceValue = mainCam;
                    if (arCamProp != null) arCamProp.objectReferenceValue = arCam;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(labEnv);
                }
            }

            foreach (var tmp in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!string.IsNullOrEmpty(tmp.text) && tmp.text.Contains("\u2082"))
                {
                    tmp.text = tmp.text.Replace("\u2082", "<sub>2</sub>");
                    EditorUtility.SetDirty(tmp);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Tools/ReactifLimitant/Build Meta Quest 3 APK")]
        public static void BuildAPK()
        {
            ConfigureOnly();

            string outDir = Path.GetFullPath("Builds");
            if (!Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            string apkPath = Path.Combine(outDir, "ReactifLimitant_Quest3.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            Debug.Log($"[MetaQuest3BuildTool] Result={summary.result} Errors={summary.totalErrors} Warnings={summary.totalWarnings} Size={summary.totalSize} Time={summary.totalTime.TotalSeconds:F1}s Path={summary.outputPath}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
