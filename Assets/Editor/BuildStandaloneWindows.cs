using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LiquidSort.Editor
{
    public static class BuildStandaloneWindows
    {
        public static void BuildWindows64()
        {
            const string outDir = @"C:\Users\OS\Desktop\Linh tinh\LiquidSort_Windows";
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "LiquidSort.exe");

            PlayerSettings.productName = "Liquid Sort";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"BUILD_SUCCEEDED: {exePath} ({summary.totalSize} bytes)");
            }
            else
            {
                Debug.LogError($"BUILD_FAILED: {summary.result}, errors={summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }
    }
}
