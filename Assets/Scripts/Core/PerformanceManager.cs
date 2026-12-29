using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Device-tier performance scaling (Milestone 6): estimates capability from
    /// memory + GPU level and adjusts frame rate, URP render scale and shadow
    /// distance once at startup. Nothing else runs per frame here.
    /// </summary>
    public class PerformanceManager : MonoBehaviour
    {
        void Start()
        {
            int tier = EstimateTier();
            Apply(tier);
            var state = EconomyManager.Instance != null ? EconomyManager.Instance.State : null;
            if (state != null) state.qualityTier = tier;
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

        static void Apply(int tier)
        {
            switch (tier)
            {
                case 0:
                    Application.targetFrameRate = 30;
                    SetRenderScale(0.8f);
                    SetShadowDistance(35f);
                    break;
                case 2:
                    Application.targetFrameRate = 60;
                    SetRenderScale(1f);
                    SetShadowDistance(70f);
                    break;
                default:
                    Application.targetFrameRate = 60;
                    SetRenderScale(0.9f);
                    SetShadowDistance(50f);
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
    }
}
