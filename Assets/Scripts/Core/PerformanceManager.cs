using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Device-tier performance scaling (Milestone 6): estimates capability from
    /// memory + GPU level and adjusts frame rate, URP render scale, MSAA, Bloom
    /// and shadow distance. Also exposes ApplyTier for live Settings changes.
    /// </summary>
    public class PerformanceManager : MonoBehaviour
    {
        void Start()
        {
            var state = EconomyManager.Instance != null ? EconomyManager.Instance.State : null;
            int tier = state != null && state.qualityTier >= 0 && state.qualityTier <= 2
                ? state.qualityTier
                : EstimateTier();
            ApplyTier(tier);
            if (state != null)
            {
                state.qualityTier = tier;
                AudioListener.volume = state.soundOn ? 1f : 0f;
            }
        }

        /// <summary>0 = low-end, 1 = mid, 2 = high. Pure so tests can call it.</summary>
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
            tier = Mathf.Clamp(tier, 0, 2);
            switch (tier)
            {
                case 0:
                    Application.targetFrameRate = 30;
                    SetRenderScale(0.78f);
                    SetShadowDistance(35f);
                    SetMsaa(1);
                    SetBloom(false);
                    break;
                case 2:
                    Application.targetFrameRate = 60;
                    SetRenderScale(1f);
                    SetShadowDistance(75f);
                    SetMsaa(4);
                    SetBloom(true);
                    break;
                default:
                    Application.targetFrameRate = 60;
                    SetRenderScale(0.9f);
                    SetShadowDistance(55f);
                    SetMsaa(2);
                    SetBloom(true);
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

        static void SetBloom(bool enabled)
        {
            var volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            foreach (var v in volumes)
            {
                if (v.sharedProfile != null && v.sharedProfile.TryGet<Bloom>(out var bloom))
                    bloom.active = enabled;
            }
        }
    }
}
