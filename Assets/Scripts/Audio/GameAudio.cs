using UnityEngine;

namespace FoodDelivery.Audio
{
    /// <summary>
    /// 2D one-shot channel for game events (orders, pickups, success/fail chimes)
    /// built on the procedural clips so the game stays asset-free and offline.
    /// </summary>
    public static class GameAudio
    {
        static AudioSource source;

        public static void Play2D(AudioClip clip, float volume = 0.6f)
        {
            if (clip == null || !SoundOn()) return;
            if (source == null)
            {
                var go = new GameObject("GameAudio2D");
                go.hideFlags = HideFlags.HideAndDontSave;
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            source.PlayOneShot(clip, volume);
        }

        static bool SoundOn()
        {
            var economy = FoodDelivery.Core.EconomyManager.Instance;
            return economy == null || economy.State == null || economy.State.soundOn;
        }
    }
}
