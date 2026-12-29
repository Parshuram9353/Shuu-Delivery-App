using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using FoodDelivery.Audio;
using FoodDelivery.Core;
using FoodDelivery.Garage;
using FoodDelivery.Missions;
using FoodDelivery.Player;
using FoodDelivery.UI;
using FoodDelivery.Vehicle;
using FoodDelivery.World;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Creates Assets/Scenes/Game.unity: lighting, city, scooter + rider, camera,
    /// managers, HUD and EventSystem - all cross-referenced and ready to Play.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";

        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Lighting & atmosphere ----
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.4f;
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.72f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.66f, 0.60f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.30f);
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.94f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0036f;
            RenderSettings.skybox = CreateOrLoadSkybox();

            // ---- Post-processing (mobile-lightweight Bloom + ACES + Vignette + vibrant colour) ----
            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = CreateOrLoadVolumeProfile();

            // ---- City Reflection Probe (metallic/wet-road reflections) ----
            var probeGo = new GameObject("CityReflectionProbe");
            probeGo.transform.position = new Vector3(CityLayout.Extent * 0.5f, 18f, CityLayout.Extent * 0.5f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.size = new Vector3(420f, 140f, 420f);
            probe.intensity = 0.85f;

            // ---- City ----
            var city = new GameObject("City");
            var registry = CityBuilder.Build(city.transform);

            // ---- Scooter & rider ----
            var scooterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFactory.PrefabFolder + "/Scooter.prefab");
            var riderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFactory.PrefabFolder + "/Rider.prefab");
            if (scooterPrefab == null || riderPrefab == null)
                throw new System.Exception("Scooter/Rider prefabs missing. Run setup again.");

            var bikeGo = (GameObject)PrefabUtility.InstantiatePrefab(scooterPrefab);
            bikeGo.name = "Scooter";
            bikeGo.transform.SetPositionAndRotation(registry.spawnPoint.position, registry.spawnPoint.rotation);
            var bike = bikeGo.GetComponent<MotorcycleController>();
            bike.groundMask = (1 << 8) | (1 << 0);
            bike.steerSpeed = 16f;
            bike.maxYawTorque = 540f;
            bike.forkSteerDegrees = 42f;

            var riderGo = (GameObject)PrefabUtility.InstantiatePrefab(riderPrefab);
            riderGo.name = "Rider";
            riderGo.transform.SetPositionAndRotation(registry.spawnPoint.position, registry.spawnPoint.rotation);

            // ---- Camera ----
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 420f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            var camCtrl = camGo.AddComponent<CameraController>();
            camCtrl.obstacleMask = 1 << 8;
            camCtrl.target = bikeGo.transform;
            camGo.transform.position = registry.spawnPoint.position - registry.spawnPoint.forward * 6f + Vector3.up * 2.5f;
            camGo.transform.LookAt(registry.spawnPoint.position + Vector3.up * 1f);

            // ---- Managers ----
            var managers = new GameObject("Managers");
            managers.AddComponent<InputReader>();
            managers.AddComponent<SaveManager>();
            managers.AddComponent<PerformanceManager>();
            var economy = managers.AddComponent<EconomyManager>();
            var gm = managers.AddComponent<GameManager>();
            gm.bike = bike;
            gm.player = riderGo.GetComponent<PlayerController>();
            gm.riderAnimator = riderGo.GetComponent<RiderAnimator>();
            gm.riderRoot = riderGo.transform;
            gm.cameraController = camCtrl;
            gm.spawnPoint = registry.spawnPoint;
            gm.districtName = registry.districtName;

            // ---- Milestone 2-6 managers ----
            var missions = managers.AddComponent<MissionManager>();
            missions.registry = registry;
            missions.bike = bike;
            missions.riderAnimator = riderGo.GetComponent<RiderAnimator>();
            missions.gameManager = gm;
            gm.missions = missions;

            var garageShop = managers.AddComponent<GarageManager>();
            garageShop.bike = bike;
            garageShop.riderAnimator = riderGo.GetComponent<RiderAnimator>();
            garageShop.registry = registry;
            garageShop.gameManager = gm;
            garageShop.displayBikes = BuildGarageDisplays(registry);
            gm.garageShop = garageShop;

            var trafficGo = new GameObject("Traffic");
            trafficGo.transform.SetParent(managers.transform, false);
            trafficGo.AddComponent<TrafficManager>();

            var pedsGo = new GameObject("Pedestrians");
            pedsGo.transform.SetParent(managers.transform, false);
            pedsGo.AddComponent<PedestrianManager>();

            var weatherGo = new GameObject("Weather");
            weatherGo.transform.SetParent(managers.transform, false);
            weatherGo.AddComponent<WeatherManager>();

            var missionHudGo = new GameObject("MissionHUD");
            missionHudGo.AddComponent<FoodDelivery.UI.MissionHUD>();
            var minimapGo = new GameObject("Minimap");
            minimapGo.AddComponent<FoodDelivery.UI.Minimap>();

            // Level-up gate refresh is wired by GarageManager.Start, so nothing extra here.

            // ---- UI ----
            var ui = UIBuilder.Build(bike);
            gm.pauseMenu = ui.pause;

            // ---- EventSystem (Input System UI module) ----
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();

            // ---- Save ----
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Food Delivery: Game.unity created and added to Build Settings.");
        }

        /// <summary>
        /// Three display scooters parked in the Shuu Garage bay (one per shop bike),
        /// recoloured per model, physics stripped so they are pure showroom props.
        /// </summary>
        static Transform[] BuildGarageDisplays(CityRegistry registry)
        {
            var scooterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFactory.PrefabFolder + "/Scooter.prefab");
            if (scooterPrefab == null || registry == null || registry.garage == null) return new Transform[0];

            Color[] colors =
            {
                new Color(0.2f, 0.7f, 0.7f), new Color(0.9f, 0.2f, 0.15f), new Color(0.15f, 0.2f, 0.45f)
            };
            var displays = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < colors.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(scooterPrefab);
                go.name = "GarageDisplay_" + i;
                // Order matters: VehicleAudio requires MotorcycleController, so it goes first.
                Object.DestroyImmediate(go.GetComponent<VehicleAudio>());
                Object.DestroyImmediate(go.GetComponent<MotorcycleController>());
                Object.DestroyImmediate(go.GetComponent<Rigidbody>());
                Object.DestroyImmediate(go.GetComponent<BoxCollider>());

                Vector3 local = new Vector3(-3.2f + i * 3.2f, 0f, 8.4f);
                go.transform.SetParent(registry.garage, false);
                go.transform.localPosition = local;
                go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.sharedMaterial == null || !r.sharedMaterial.name.Contains("Scooter")) continue;
                    var mat = Object.Instantiate(r.sharedMaterial);
                    mat.name = "GarageDisplayBody" + i;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colors[i]);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", colors[i]);
                    r.sharedMaterial = mat;
                }
                displays.Add(go.transform);
            }
            return displays.ToArray();
        }

        static Material CreateOrLoadSkybox()
        {
            const string path = "Assets/Generated/Settings/CitySky.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Skybox/Procedural");
                if (shader == null) return AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
                mat = new Material(shader) { name = "CitySky" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_SunDisk", 2);
            mat.SetFloat("_SunSize", 0.055f);
            mat.SetFloat("_SunSizeConvergence", 6f);
            mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", new Color(0.32f, 0.62f, 0.96f));
            mat.SetColor("_GroundColor", new Color(0.72f, 0.78f, 0.72f));
            mat.SetFloat("_Exposure", 1.2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static VolumeProfile CreateOrLoadVolumeProfile()
        {
            const string path = "Assets/Generated/Settings/CityVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.58f);
            bloom.highQualityFiltering.Override(false);

            if (!profile.TryGet<Tonemapping>(out var tone))
                tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<ColorAdjustments>(out var color))
                color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(14f);
            color.contrast.Override(8f);

            if (!profile.TryGet<Vignette>(out var vig))
                vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.35f);

            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
