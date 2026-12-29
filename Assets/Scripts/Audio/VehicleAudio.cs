using UnityEngine;
using FoodDelivery.Vehicle;

namespace FoodDelivery.Audio
{
    /// <summary>
    /// Engine loop pitched by speed/throttle, plus horn and impact one-shots.
    /// Lives on the scooter; subscribes to MotorcycleController events.
    /// </summary>
    [RequireComponent(typeof(MotorcycleController))]
    public class VehicleAudio : MonoBehaviour
    {
        public AudioSource engineSource;
        public AudioSource hornSource;
        public AudioSource thudSource;

        MotorcycleController bike;

        void Awake()
        {
            bike = GetComponent<MotorcycleController>();

            if (engineSource == null) engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.clip = ProceduralAudio.EngineLoop;
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.spatialBlend = 0.7f;
            engineSource.dopplerLevel = 0f;
            engineSource.volume = 0f;
            engineSource.Play();

            if (hornSource == null) hornSource = gameObject.AddComponent<AudioSource>();
            hornSource.playOnAwake = false;
            hornSource.spatialBlend = 0.8f;

            if (thudSource == null) thudSource = gameObject.AddComponent<AudioSource>();
            thudSource.playOnAwake = false;
            thudSource.spatialBlend = 0.8f;

            bike.OnHonk += HandleHonk;
            bike.OnDamaged += HandleDamage;
        }

        void OnDestroy()
        {
            if (bike != null)
            {
                bike.OnHonk -= HandleHonk;
                bike.OnDamaged -= HandleDamage;
            }
        }

        void Update()
        {
            if (bike == null) return;

            if (bike.IsMounted && bike.fuelLiters > 0f)
            {
                float speedNorm = Mathf.Clamp01(bike.SpeedKmh / 60f);
                engineSource.pitch = 0.75f + speedNorm * 1.15f + bike.ThrottleInput * 0.25f;
                engineSource.volume = 0.10f + bike.ThrottleInput * 0.20f + speedNorm * 0.08f;
            }
            else
            {
                engineSource.volume = Mathf.MoveTowards(engineSource.volume, 0f, Time.deltaTime * 0.5f);
            }
        }

        void HandleHonk()
        {
            hornSource.PlayOneShot(ProceduralAudio.Horn, 0.8f);
        }

        void HandleDamage(float impact)
        {
            thudSource.PlayOneShot(ProceduralAudio.Thud, Mathf.Clamp01(impact / 12f));
        }
    }
}
