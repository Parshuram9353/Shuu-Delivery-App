using UnityEngine;
using FoodDelivery.Core;
using FoodDelivery.Vehicle;

namespace FoodDelivery.World
{
    /// <summary>
    /// Drive-in service trigger: stop inside the zone to refuel or repair.
    /// Placed at the petrol station and the garage by the city builder.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ServiceZone : MonoBehaviour
    {
        public enum ServiceKind { Fuel, Repair }

        public ServiceKind kind;
        public float ratePerSecond = 1.2f;
        public float maxServiceSpeedKmh = 3f;

        string activeHint;

        void Awake()
        {
            var col = GetComponent<BoxCollider>();
            col.isTrigger = true;
        }

        void OnTriggerStay(Collider other)
        {
            if (other.attachedRigidbody == null) return;
            var bike = other.attachedRigidbody.GetComponent<MotorcycleController>();
            if (bike == null) return;
            if (bike.SpeedKmh > maxServiceSpeedKmh) return;

            var gm = GameManager.Instance;
            if (kind == ServiceKind.Fuel)
            {
                if (bike.fuelLiters >= bike.fuelCapacity)
                {
                    if (gm != null) gm.ZoneHint = "Tank full - ride on!";
                    return;
                }
                bike.Refuel(ratePerSecond * Time.fixedDeltaTime);
                activeHint = "Refueling... stay stopped";
            }
            else
            {
                if (bike.damage <= 0f)
                {
                    if (gm != null) gm.ZoneHint = "Scooter in perfect shape!";
                    return;
                }
                bike.Repair(ratePerSecond * Time.fixedDeltaTime);
                activeHint = "Repairing... stay stopped";
            }
            if (gm != null) gm.ZoneHint = activeHint;
        }

        void OnTriggerExit(Collider other)
        {
            if (other.attachedRigidbody == null) return;
            if (other.attachedRigidbody.GetComponent<MotorcycleController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.ZoneHint == activeHint) gm.ZoneHint = null;
            activeHint = null;
        }
    }
}
