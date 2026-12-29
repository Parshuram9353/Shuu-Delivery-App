using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Device-tier performance scaling (0 = Low, 1 = Medium, 2 = High, 3 = Ultra):
    /// adjusts target FPS, URP render scale, MSAA, shadow distance, Bloom, and Vignette.
    /// </summary>
    public class PerformanceManager : MonoBehaviour
    {
        void Start()
        {
            var state = EconomyManager.Instance != null ? EconomyManager.Instance.State : null;
            int tier = state != null && state.qualityTier >= 0 && state.qualityTier <= 3
                ? state.qualityTier
                : EstimateTier();
            ApplyTier(tier);
            if (state != null)
            {
                state.qualityTier = tier;
                AudioListener.volume = state.soundOn ? 1f : 0f;
            }
        }

        /// <summary>0 = Low, 1 = Medium, 2 = High. Pure so tests can call it.</summary>
        public static int EstimateTier()
        {
            int memoryMb = SystemInfo.systemMemorySize;
            int vramMb = SystemInfo.graphicsMemorySize;
            int score = 0;
            if (memoryMb >= 3000 || vramMb >= 1000) score++;
            if (memoryMb >= 6000 && vramMb >= 2000) score++;
            return Mathf.Clamp(score - 1, 0, 2);
        }

        public static void ApplyTier(int tier)
        {
            tier = Mathf.Clamp(tier, 0, 3);
            switch (tier)
            {
                case 0: // Low
                    Application.targetFrameRate = 30;
                    SetRenderScale(0.75f);
                    SetShadowDistance(35f);
                    SetMsaa(1);
                    SetPostEffects(false, false);
                    break;
                case 2: // High
                    Application.targetFrameRate = 60;
                    SetRenderScale(1.0f);
                    SetShadowDistance(75f);
                    SetMsaa(4);
                    SetPostEffects(true, true);
                    break;
                case 3: // Ultra
                    Application.targetFrameRate = 60;
                    SetRenderScale(1.1f);
                    SetShadowDistance(95f);
                    SetMsaa(4);
                    SetPostEffects(true, true);
                    break;
                default: // Medium
                    Application.targetFrameRate = 60;
                    SetRenderScale(0.88f);
                    SetShadowDistance(55f);
                    SetMsaa(2);
                    SetPostEffects(true, false);
                    break;
            }
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        static void SetRenderScale(float scale)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) urp.renderScale = scale;
        }

        static void SetShadowDistance(float distance)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) urp.shadowDistance = distance;
        }

        static void SetMsaa(int samples)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) urp.msaaSampleCount = samples;
        }

        static void SetPostEffects(bool bloomOn, bool vignetteOn)
        {
            var volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            foreach (var v in volumes)
            {
                if (v.sharedProfile == null) continue;
                if (v.sharedProfile.TryGet<Bloom>(out var bloom)) bloom.active = bloomOn;
                if (v.sharedProfile.TryGet<Vignette>(out var vig)) vig.active = vignetteOn;
            }
        }
    }
}
