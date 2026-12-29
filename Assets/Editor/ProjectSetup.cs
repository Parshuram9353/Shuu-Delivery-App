using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// One-time project bootstrap. Runs automatically on first open (idempotent)
    /// and from the Food Delivery menu. Configures URP, Android player settings,
    /// generates materials/prefabs and builds the playable scene.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string DoneKey = "FoodDelivery_M6_SetupDone";
        const string SettingsFolder = "Assets/Generated/Settings";
        const string UrpPath = SettingsFolder + "/URP-Mobile.asset";

        static ProjectSetup()
        {
            EditorApplication.delayCall += TryAutoSetup;
        }

        static void TryAutoSetup()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryAutoSetup;
                return;
            }
            if (EditorPrefs.GetBool(DoneKey, false) && File.Exists(SceneBuilder.ScenePath)) return;
            RunSetup();
        }

        [MenuItem("Food Delivery/Setup Project (All Milestones)")]
        public static void SetupMenu() => RunSetup();

        [MenuItem("Food Delivery/Rebuild City and Scene")]
        public static void RebuildMenu()
        {
            if (File.Exists(SceneBuilder.ScenePath)) AssetDatabase.DeleteAsset(SceneBuilder.ScenePath);
            if (AssetDatabase.IsValidFolder(ModelFactory.MeshFolder)) AssetDatabase.DeleteAsset(ModelFactory.MeshFolder);
            if (AssetDatabase.IsValidFolder(ModelFactory.PrefabFolder)) AssetDatabase.DeleteAsset(ModelFactory.PrefabFolder);
            if (AssetDatabase.IsValidFolder(Palette.TextureFolder)) AssetDatabase.DeleteAsset(Palette.TextureFolder);
            Palette.ClearCache();
            EditorPrefs.DeleteKey(DoneKey);
            RunSetup();
        }

        public static void RunSetup()
        {
            try
            {
                EnsureFolders();
                EnsureLayers();
                ConfigurePlayerSettings();
                EnsureUrp();
                Palette.EnsureAll();
                ModelFactory.SavePrefabs();

                // Always rebuild the scene so milestone-2..6 manager wiring stays in sync.
                if (File.Exists(SceneBuilder.ScenePath)) AssetDatabase.DeleteAsset(SceneBuilder.ScenePath);
                SceneBuilder.BuildScene();

                EditorPrefs.SetBool(DoneKey, true);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("Food Delivery setup complete (Milestones 1-6). Open Assets/Scenes/Game.unity and press Play.\n" +
                          "NOTE: Active Input Handling was set to the new Input System. If controls do not respond on the very first Play, restart Unity once.");
            }
            catch (System.Exception e)
            {
                Debug.LogError("Food Delivery setup failed: " + e);
                throw;
            }
        }

        static void EnsureFolders()
        {
            foreach (var folder in new[]
                     {
                         "Assets/Generated", "Assets/Generated/Materials", Palette.TextureFolder, ModelFactory.MeshFolder,
                         ModelFactory.PrefabFolder, SettingsFolder, "Assets/Scenes"
                     })
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
            AssetDatabase.Refresh();
        }

        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            SetLayer(layers, 8, "Environment");
            SetLayer(layers, 9, "Vehicle");
            SetLayer(layers, 10, "Player");
            SetLayer(layers, 11, "Zone");
            tagManager.ApplyModifiedProperties();
        }

        static void SetLayer(SerializedProperty layers, int index, string name)
        {
            var slot = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(slot.stringValue)) slot.stringValue = name;
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Shuu Games";
            PlayerSettings.productName = "Food Delivery Simulator";
            PlayerSettings.bundleVersion = "0.2.1";
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.shuugames.fooddeliverysim");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.runInBackground = true;

            // New Input System only (required by InputReader + InputSystemUIInputModule).
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var inputHandler = ps.FindProperty("activeInputHandler");
            if (inputHandler != null && inputHandler.intValue != 1)
            {
                inputHandler.intValue = 1;
                ps.ApplyModifiedProperties();
                Debug.Log("Food Delivery: Active Input Handling -> Input System Package (New). A Unity restart may be required once.");
            }
        }

        static void EnsureUrp()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            if (existing != null)
            {
                AssignPipeline(existing);
                return;
            }

            // Use URP's own creation menu so renderer + shader resources are initialized correctly.
            var before = new HashSet<string>(AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"));
            var beforeRenderers = new HashSet<string>(AssetDatabase.FindAssets("t:UniversalRendererData"));
            bool ok = EditorApplication.ExecuteMenuItem("Assets/Create/Rendering/URP Asset (with Universal Renderer)");
            AssetDatabase.Refresh();

            UniversalRenderPipelineAsset created = null;
            string createdPath = null;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                if (before.Contains(guid)) continue;
                createdPath = AssetDatabase.GUIDToAssetPath(guid);
                created = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(createdPath);
                break;
            }

            if (!ok || created == null)
            {
                Debug.LogError("Food Delivery: could not auto-create the URP asset. Create it manually via " +
                               "Assets > Create > Rendering > URP Asset (with Universal Renderer), move it to " +
                               UrpPath + ", then run Food Delivery > Setup Project again.");
                return;
            }

            // Move any sibling renderer asset next to the pipeline asset (GUIDs survive moves).
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                if (beforeRenderers.Contains(guid)) continue;
                string rPath = AssetDatabase.GUIDToAssetPath(guid);
                if (rPath.StartsWith(SettingsFolder)) continue;
                AssetDatabase.MoveAsset(rPath, SettingsFolder + "/URP-Mobile-Renderer.asset");
            }
            if (createdPath != UrpPath)
                AssetDatabase.MoveAsset(createdPath, UrpPath);
            AssetDatabase.Refresh();

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
            TuneForMobile(asset);
            AssignPipeline(asset);
        }

        static void TuneForMobile(UniversalRenderPipelineAsset asset)
        {
            if (asset == null) return;
            var so = new SerializedObject(asset);
            SetInt(so, "m_MSAA", 2);
            SetBool(so, "m_SupportsHDR", false);
            SetFloat(so, "m_RenderScale", 1f);
            SetFloat(so, "m_ShadowDistance", 60f);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetInt(so, "m_MainLightShadowmapResolution", 1024);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_AdditionalLightsRenderingMode", 1); // per-vertex
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_UseSRPBatcher", true);
            SetBool(so, "m_SupportsDynamicBatching", true);
            SetInt(so, "m_ColorGradingMode", 0); // LDR
            SetBool(so, "m_MixedLightingSupported", true);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
        }

        static void SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        static void SetBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        static void AssignPipeline(UniversalRenderPipelineAsset asset)
        {
            if (asset == null) return;
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            QualitySettings.antiAliasing = 0; // MSAA handled by URP asset
            EditorUtility.SetDirty(asset);
        }
    }
}
