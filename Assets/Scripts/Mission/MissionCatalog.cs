using System.Collections.Generic;
using UnityEngine;

namespace FoodDelivery.Missions
{
    /// <summary>
    /// Pure mission data: the menu the city sells, and the ten+ sample orders.
    /// Restaurant/house anchors are resolved against CityRegistry list indices,
    /// so this class stays testable without any scene loaded.
    /// </summary>
    public static class MissionCatalog
    {
        public struct OrderTemplate
        {
            public string FoodName;
            public int RestaurantIndex;
            public int HouseIndex;
            public int BaseReward;
        }

        public static readonly string[] Foods =
        {
            "Hyderabadi Chicken Biryani", "Masala Dosa Set", "Paneer Butter Masala Thali",
            "Filter Coffee & Bun", "Ghee Roast Dosa", "Chicken 65 Bucket",
            "Veg Hakka Noodles", "Rava Idli Plate", "Mysore Pak Sweet Box",
            "Punjabi Chole Bhature", "Kerala Parotta Combo", "Filter Coffee & Vada",
            "Bisi Bele Bath Plate", "Andhra Meals Special"
        };

        /// <summary>
        /// The sample missions. RestaurantIndex maps into CityRegistry.restaurants
        /// (built order: Spice Garden 0, Biryani House 1, Dosa Corner 2, Chai Point 3).
        /// HouseIndex maps into CityRegistry.customerHouses.
        /// </summary>
        public static List<OrderTemplate> SampleOrders() => new List<OrderTemplate>
        {
            new OrderTemplate { FoodName = Foods[0],  RestaurantIndex = 0, HouseIndex = 0,  BaseReward = 90 },
            new OrderTemplate { FoodName = Foods[1],  RestaurantIndex = 1, HouseIndex = 3,  BaseReward = 80 },
            new OrderTemplate { FoodName = Foods[3],  RestaurantIndex = 3, HouseIndex = 1,  BaseReward = 55 },
            new OrderTemplate { FoodName = Foods[2],  RestaurantIndex = 2, HouseIndex = 6,  BaseReward = 95 },
            new OrderTemplate { FoodName = Foods[4],  RestaurantIndex = 0, HouseIndex = 2,  BaseReward = 85 },
            new OrderTemplate { FoodName = Foods[5],  RestaurantIndex = 1, HouseIndex = 7,  BaseReward = 110 },
            new OrderTemplate { FoodName = Foods[6],  RestaurantIndex = 2, HouseIndex = 8,  BaseReward = 75 },
            new OrderTemplate { FoodName = Foods[7],  RestaurantIndex = 3, HouseIndex = 9,  BaseReward = 70 },
            new OrderTemplate { FoodName = Foods[8],  RestaurantIndex = 0, HouseIndex = 10, BaseReward = 60 },
            new OrderTemplate { FoodName = Foods[9],  RestaurantIndex = 1, HouseIndex = 11, BaseReward = 120 },
            new OrderTemplate { FoodName = Foods[10], RestaurantIndex = 2, HouseIndex = 4,  BaseReward = 100 },
            new OrderTemplate { FoodName = Foods[12], RestaurantIndex = 3, HouseIndex = 5,  BaseReward = 105 },
        };

        /// <summary>XP awarded for a delivery, scaled a little by reward size.</summary>
        public static int XpFor(float routeLengthMeters, int baseReward) =>
            25 + Mathf.RoundToInt(routeLengthMeters * 0.05f) + Mathf.RoundToInt(baseReward * 0.1f);

        /// <summary>
        /// Time limit for a route: generous riding time at ~9 m/s plus fixed pickup slack,
        /// with a hard floor so short hops still feel like a delivery.
        /// </summary>
        public static float TimeLimitFor(float routeLengthMeters)
        {
            float pickupToHouse = Mathf.Max(40f, routeLengthMeters);
            float seconds = 25f + pickupToHouse / 9f * 1.7f;
            return Mathf.Max(70f, Mathf.RoundToInt(seconds));
        }
    }
}
