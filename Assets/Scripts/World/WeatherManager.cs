using System.Collections.Generic;
using UnityEngine;
using FoodDelivery.Audio;
using FoodDelivery.Vehicle;

namespace FoodDelivery.World
{
    /// <summary>
    /// Dynamic weather (Sunny / Cloudy / Rain) and time-of-day (Morning / Afternoon /
    /// Evening / Night) system. Updates directional sun, trilight ambient, fog, skybox,
    /// wet-road smoothness, scooter headlight SpotLight, rain particles, and ambience.
    /// </summary>
    public class WeatherManager : MonoBehaviour
    {
        public enum WeatherKind { Sunny, Cloudy, Rain }
        public enum TimeOfDay { Morning, Afternoon, Evening, Night }

        public static WeatherManager Instance { get; private set; }

        [Header("Initial state")]
        public WeatherKind weather = WeatherKind.Sunny;
        public TimeOfDay timeOfDay = TimeOfDay.Afternoon;
        public bool autoCycleTime = false;
        public float dayDurationSeconds = 420f;

        Light sun;
        Light bikeHeadlight;
        ParticleSystem rainPs;
        AudioSource rainAudio;
        AudioSource cityAudio;
        readonly List<Material> roadMaterials = new List<Material>();

        float wetness;
        float cycleTimer;

        public string CurrentWeatherName => weather.ToString().ToUpper();
        public string CurrentTimeName => timeOfDay.ToString().ToUpper();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null) sun = sunGo.GetComponent<Light>();

            CacheRoadMaterials();
            SetupBikeHeadlight();
            SetupRainParticles();
            SetupAmbience();
            ApplyInstant();
        }

        void CacheRoadMaterials()
        {
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.sharedMaterial == null) continue;
                string n = r.sharedMaterial.name;
                if ((n.Contains("Asphalt") || n.Contains("Sidewalk")) && !roadMaterials.Contains(r.sharedMaterial))
                    roadMaterials.Add(r.sharedMaterial);
            }
        }

        void SetupBikeHeadlight()
        {
            var bike = FindFirstObjectByType<MotorcycleController>();
            if (bike == null) return;
            var go = new GameObject("BikeHeadlight");
            go.transform.SetParent(bike.leanRoot != null ? bike.leanRoot : bike.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.88f, 0.72f);
            go.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            bikeHeadlight = go.AddComponent<Light>();
            bikeHeadlight.type = LightType.Spot;
            bikeHeadlight.color = new Color(1f, 0.95f, 0.82f);
            bikeHeadlight.range = 28f;
            bikeHeadlight.spotAngle = 58f;
            bikeHeadlight.intensity = 4.5f;
            bikeHeadlight.shadows = LightShadows.None;
            bikeHeadlight.enabled = false;
        }

        void SetupRainParticles()
        {
            var go = new GameObject("RainParticles");
            go.transform.SetParent(transform, false);
            rainPs = go.AddComponent<ParticleSystem>();
            var main = rainPs.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 140;
            main.startLifetime = 0.65f;
            main.startSpeed = 24f;
            main.startSize = 0.06f;
            main.startColor = new Color(0.75f, 0.85f, 0.95f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = rainPs.emission;
            emission.rateOverTime = 160f;

            var shape = rainPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 0.5f, 26f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 5.5f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = CreateRainMaterial();
        }

        static Material CreateRainMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader) { name = "RainParticleMaterial" };
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.80f, 0.88f, 0.96f, 0.55f));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        void SetupAmbience()
        {
            cityAudio = gameObject.AddComponent<AudioSource>();
            cityAudio.clip = ProceduralAudio.CityAmbience;
            cityAudio.loop = true;
            cityAudio.spatialBlend = 0f;
            cityAudio.volume = 0.08f;
            cityAudio.Play();

            rainAudio = gameObject.AddComponent<AudioSource>();
            rainAudio.clip = ProceduralAudio.RainLoop;
            rainAudio.loop = true;
            rainAudio.spatialBlend = 0f;
            rainAudio.volume = 0f;
            rainAudio.Play();
        }

        public void CycleWeather()
        {
            weather = (WeatherKind)(((int)weather + 1) % 3);
        }

        public void CycleTimeOfDay()
        {
            timeOfDay = (TimeOfDay)(((int)timeOfDay + 1) % 4);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (autoCycleTime && dayDurationSeconds > 10f)
            {
                cycleTimer += dt;
                if (cycleTimer >= dayDurationSeconds / 4f)
                {
                    cycleTimer = 0f;
                    CycleTimeOfDay();
                }
            }

            if (rainPs != null && UnityEngine.Camera.main != null)
            {
                var camT = UnityEngine.Camera.main.transform;
                rainPs.transform.position = camT.position + camT.forward * 8f + Vector3.up * 11f;
                rainPs.transform.rotation = Quaternion.Euler(82f, 0f, 0f);
                bool raining = weather == WeatherKind.Rain;
                if (raining && !rainPs.isPlaying) rainPs.Play();
                else if (!raining && rainPs.isPlaying) rainPs.Stop();
            }

            float targetWet = weather == WeatherKind.Rain ? 1f : 0f;
            wetness = Mathf.MoveTowards(wetness, targetWet, dt * 0.35f);
            for (int i = 0; i < roadMaterials.Count; i++)
            {
                var m = roadMaterials[i];
                if (m != null && m.HasProperty("_Smoothness"))
                    m.SetFloat("_Smoothness", Mathf.Lerp(0.15f, 0.72f, wetness));
            }

            if (rainAudio != null)
                rainAudio.volume = Mathf.MoveTowards(rainAudio.volume, weather == WeatherKind.Rain ? 0.22f : 0f, dt * 0.4f);

            if (bikeHeadlight != null)
                bikeHeadlight.enabled = timeOfDay == TimeOfDay.Evening || timeOfDay == TimeOfDay.Night || weather == WeatherKind.Rain;

            BlendAtmosphere(dt * 1.8f);
        }

        void ApplyInstant() => BlendAtmosphere(1f);

        void BlendAtmosphere(float t)
        {
            GetTargets(out Quaternion sunRot, out Color sunCol, out float sunInt,
                out Color skyAmb, out Color eqAmb, out Color gndAmb,
                out Color fogCol, out float fogDens, out Color skyTint, out float exposure);

            if (weather == WeatherKind.Cloudy)
            {
                sunInt *= 0.62f;
                fogDens *= 1.35f;
                skyTint = Color.Lerp(skyTint, new Color(0.55f, 0.60f, 0.66f), 0.55f);
            }
            else if (weather == WeatherKind.Rain)
            {
                sunInt *= 0.45f;
                fogDens *= 1.85f;
                fogCol = Color.Lerp(fogCol, new Color(0.42f, 0.48f, 0.54f), 0.6f);
                skyTint = Color.Lerp(skyTint, new Color(0.35f, 0.42f, 0.50f), 0.7f);
            }

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Slerp(sun.transform.rotation, sunRot, t);
                sun.color = Color.Lerp(sun.color, sunCol, t);
                sun.intensity = Mathf.Lerp(sun.intensity, sunInt, t);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, skyAmb, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, eqAmb, t);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, gndAmb, t);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, fogCol, t);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, fogDens, t);

            var sky = RenderSettings.skybox;
            if (sky != null)
            {
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", Color.Lerp(sky.GetColor("_SkyTint"), skyTint, t));
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(sky.GetFloat("_Exposure"), exposure, t));
            }
        }

        void GetTargets(out Quaternion sunRot, out Color sunCol, out float sunInt,
            out Color skyAmb, out Color eqAmb, out Color gndAmb,
            out Color fogCol, out float fogDens, out Color skyTint, out float exposure)
        {
            switch (timeOfDay)
            {
                case TimeOfDay.Morning:
                    sunRot = Quaternion.Euler(24f, -65f, 0f);
                    sunCol = new Color(1f, 0.90f, 0.75f);
                    sunInt = 1.15f;
                    skyAmb = new Color(0.55f, 0.68f, 0.88f);
                    eqAmb = new Color(0.72f, 0.64f, 0.56f);
                    gndAmb = new Color(0.35f, 0.32f, 0.28f);
                    fogCol = new Color(0.84f, 0.82f, 0.78f);
                    fogDens = 0.0042f;
                    skyTint = new Color(0.45f, 0.68f, 0.95f);
                    exposure = 1.15f;
                    break;
                case TimeOfDay.Evening:
                    sunRot = Quaternion.Euler(14f, 70f, 0f);
                    sunCol = new Color(1f, 0.62f, 0.36f);
                    sunInt = 1.05f;
                    skyAmb = new Color(0.45f, 0.42f, 0.60f);
                    eqAmb = new Color(0.68f, 0.48f, 0.38f);
                    gndAmb = new Color(0.28f, 0.22f, 0.20f);
                    fogCol = new Color(0.78f, 0.60f, 0.52f);
                    fogDens = 0.0048f;
                    skyTint = new Color(0.78f, 0.48f, 0.42f);
                    exposure = 0.95f;
                    break;
                case TimeOfDay.Night:
                    sunRot = Quaternion.Euler(52f, 140f, 0f);
                    sunCol = new Color(0.52f, 0.64f, 0.88f);
                    sunInt = 0.38f;
                    skyAmb = new Color(0.14f, 0.18f, 0.30f);
                    eqAmb = new Color(0.18f, 0.20f, 0.28f);
                    gndAmb = new Color(0.10f, 0.10f, 0.14f);
                    fogCol = new Color(0.12f, 0.15f, 0.22f);
                    fogDens = 0.0052f;
                    skyTint = new Color(0.08f, 0.12f, 0.22f);
                    exposure = 0.45f;
                    break;
                default: // Afternoon
                    sunRot = Quaternion.Euler(48f, -32f, 0f);
                    sunCol = new Color(1f, 0.95f, 0.86f);
                    sunInt = 1.3f;
                    skyAmb = new Color(0.58f, 0.72f, 0.92f);
                    eqAmb = new Color(0.68f, 0.66f, 0.60f);
                    gndAmb = new Color(0.36f, 0.34f, 0.30f);
                    fogCol = new Color(0.76f, 0.85f, 0.94f);
                    fogDens = 0.0036f;
                    skyTint = new Color(0.32f, 0.62f, 0.96f);
                    exposure = 1.2f;
                    break;
            }
        }
    }
}
