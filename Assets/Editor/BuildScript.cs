using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Android build entry points, usable from the menu or Unity batchmode:
    /// Unity.exe -batchmode -quit -projectPath &lt;path&gt; -executeMethod FoodDelivery.Editor.BuildScript.BuildAPK
    /// Requires Android Build Support module (SDK/NDK/JDK) and an activated license.
    /// </summary>
    public static class BuildScript
    {
        [MenuItem("Food Delivery/Rebuild Scene And APK")]
        public static void RebuildSceneAndAPK()
        {
            SceneBuilder.BuildScene();
            BuildAPK();
        }

        [MenuItem("Food Delivery/Build Android APK")]
        public static void BuildAPK() => Build(false);

        [MenuItem("Food Delivery/Build Android App Bundle (AAB)")]
        public static void BuildAAB() => Build(true);

        static void Build(bool aab)
        {
            if (!File.Exists(SceneBuilder.ScenePath))
                throw new System.Exception("Game.unity missing. Run Food Delivery > Setup Project (Milestone 1) first.");

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = aab;

            Directory.CreateDirectory("Builds");
            string output = aab ? "Builds/FoodDeliverySimulator.aab" : "Builds/FoodDeliverySimulator.apk";

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Android build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");

            Debug.Log($"Food Delivery: build succeeded -> {output} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
        }
    }
}
