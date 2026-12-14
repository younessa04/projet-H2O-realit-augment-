using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ReactifLimitant.EditorTools
{
    public static class Quest3BuildTool
    {
        [MenuItem("Tools/ReactifLimitant/Build Meta Quest 3 APK")]
        public static void BuildAPK()
        {
            string outDir = Path.GetFullPath("Builds");
            if (!Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            string apkPath = Path.Combine(outDir, "ReactifLimitant_Quest3.apk");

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

            Debug.Log($"[Quest3BuildTool] Result={summary.result} Errors={summary.totalErrors} Warnings={summary.totalWarnings} Size={summary.totalSize} Time={summary.totalTime.TotalSeconds:F1}s Path={summary.outputPath}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
