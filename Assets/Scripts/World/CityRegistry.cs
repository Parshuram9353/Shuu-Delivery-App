using System.Collections.Generic;
using UnityEngine;

namespace FoodDelivery.World
{
    /// <summary>
    /// Live references to district points of interest, populated by the city builder.
    /// Milestone 2 missions read restaurant/customer anchors from here.
    /// </summary>
    public class CityRegistry : MonoBehaviour
    {
        public static CityRegistry Instance { get; private set; }

        void Awake() => Instance = this;

        public List<Transform> restaurants = new List<Transform>();
        public List<Transform> customerHouses = new List<Transform>();
        public List<string> restaurantNames = new List<string>();
        public List<string> customerAreaNames = new List<string>
        {
            "Gandhi Nagar Homes", "Sunrise Apartments", "Temple Street", "Lake View Homes"
        };
        public List<Transform> districtGates = new List<Transform>();
        public Transform garage;
        public Transform fuelStation;
        public Transform park;
        public Transform spawnPoint;
        public string districtName = "Indiranagar Starter District";
    }
}
