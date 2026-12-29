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

        [MenuItem("Food Delivery/Rebuild All Assets And V2 APK")]
        public static void RebuildAllAndBuildV2APK()
        {
            ProjectSetup.RebuildMenu();
            BuildAPK();
            string canonical = "Builds/FoodDeliverySimulator.apk";
            string versioned = "Builds/FoodDeliverySimulator_v2.apk";
            File.Copy(canonical, versioned, true);
            Debug.Log($"Food Delivery: V2 copy written -> {versioned}");
        }

        [MenuItem("Food Delivery/Build Android APK")]
        public static void BuildAPK() => Build(false);

        [MenuItem("Food Delivery/Rebuild All Assets And V3 APK")]
        public static void RebuildAllAndBuildV3APK()
        {
            ProjectSetup.RebuildMenu();
            BuildAPK();
            string canonical = "Builds/FoodDeliverySimulator.apk";
            string versioned = "Builds/FoodDeliverySimulator_v3.apk";
            string v3DocPath = "V3/build/Shuu-Delivery-App-V3.apk";
            File.Copy(canonical, versioned, true);
            Directory.CreateDirectory("V3/build");
            File.Copy(canonical, v3DocPath, true);
            Debug.Log($"Food Delivery: V3 copies written -> {versioned}, {v3DocPath}");
        }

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
