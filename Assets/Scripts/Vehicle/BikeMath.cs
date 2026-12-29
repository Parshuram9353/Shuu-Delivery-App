using UnityEngine;

namespace FoodDelivery.Vehicle
{
    /// <summary>
    /// Pure, unit-testable motorcycle math. The physics controller calls these so
    /// tuning behaviour can be verified without running the simulation.
    /// </summary>
    public static class BikeMath
    {
        public const float MsToKmh = 3.6f;

        public static float ToKmh(float metersPerSecond) => metersPerSecond * MsToKmh;
        public static float ToMs(float kmh) => kmh / MsToKmh;

        /// <summary>Engine output multiplier based on damage (0..100). Never below 0.4.</summary>
        public static float EngineDerate(float damage)
        {
            damage = Mathf.Clamp(damage, 0f, 100f);
            return 1f - 0.6f * (damage / 100f);
        }

        /// <summary>Liters per second. Idle burn plus throttle burn.</summary>
        public static float FuelBurnRate(float throttle01, float speedMs)
        {
            throttle01 = Mathf.Clamp01(throttle01);
            float idle = 0.0002f;
            float driving = throttle01 * 0.0016f + Mathf.Abs(speedMs) * 0.00004f;
            return idle + driving;
        }

        /// <summary>Steering authority: zero at standstill, ramps up, fades slightly at speed.</summary>
        public static float SteerFactor(float speedMs)
        {
            float s = Mathf.Abs(speedMs);
            // Reach full steer very quickly (~3.6 km/h) and retain strong authority
            // across city speeds for ~2x tighter, responsive cornering.
            float ramp = Mathf.Clamp01(s / 1.0f);
            float fade = 1f / (1f + s * 0.005f);
            return ramp * fade;
        }

        /// <summary>Aerodynamic drag force magnitude (opposes velocity).</summary>
        public static float DragForce(float speedMs, float coefficient)
        {
            return coefficient * speedMs * Mathf.Abs(speedMs);
        }

        /// <summary>Damage added by a collision impact speed (m/s). Impacts under 4 m/s are harmless.</summary>
        public static float CollisionDamage(float impactSpeedMs)
        {
            if (impactSpeedMs <= 4f) return 0f;
            return Mathf.Clamp((impactSpeedMs - 4f) * 3f, 0f, 60f);
        }

        public static float ClampDamage(float damage) => Mathf.Clamp(damage, 0f, 100f);

        /// <summary>Early-delivery style bonus helper reserved for Milestone 3 economy math.</summary>
        public static float TimeBonusMultiplier(float secondsLeft, float secondsLimit)
        {
            if (secondsLimit <= 0f) return 1f;
            float frac = Mathf.Clamp01(secondsLeft / secondsLimit);
            return 1f + 0.5f * frac;
        }
    }
}
