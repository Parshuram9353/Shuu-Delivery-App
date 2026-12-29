using System;
using System.IO;
using UnityEngine;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Offline save system: one JSON file in Application.persistentDataPath.
    /// Fully local - the game never needs a network connection.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        static string PathFor => Path.Combine(Application.persistentDataPath, "food_delivery_save.json");

        void Awake() => Instance = this;

        /// <summary>Load the save file; a fresh GameState when none exists.</summary>
        public GameState Load()
        {
            try
            {
                if (File.Exists(PathFor))
                {
                    var state = JsonUtility.FromJson<GameState>(File.ReadAllText(PathFor));
                    if (state != null) return Sanitize(state);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Food Delivery: save file unreadable, starting fresh. " + e.Message);
            }
            return new GameState();
        }

        public void Save(GameState state)
        {
            if (state == null) return;
            try
            {
                File.WriteAllText(PathFor, JsonUtility.ToJson(state, prettyPrint: true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Food Delivery: save failed. " + e.Message);
            }
        }

        public void DeleteSave()
        {
            try { if (File.Exists(PathFor)) File.Delete(PathFor); }
            catch (Exception e) { Debug.LogWarning("Food Delivery: delete failed. " + e.Message); }
        }

        static GameState Sanitize(GameState s)
        {
            if (string.IsNullOrEmpty(s.equippedBike)) s.equippedBike = "ShuuZip";
            if (string.IsNullOrEmpty(s.ownedBikes)) s.ownedBikes = "ShuuZip";
            if (!s.OwnsBike(s.equippedBike)) s.equippedBike = "ShuuZip";
            s.money = Math.Max(0, s.money);
            s.level = Math.Max(1, s.level);
            return s;
        }
    }
}
