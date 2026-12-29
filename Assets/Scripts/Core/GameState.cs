using System;
using System.Collections.Generic;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Everything the offline save file carries. Plain serializable data so
    /// JsonUtility can round-trip it and EditMode tests can verify it.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public int money = 350;
        public int xp;
        public int level = 1;
        public int deliveriesCompleted;
        public float ratingSum = 4.5f;
        public int ratingCount = 1;

        // Owned bikes / upgrades / outfits (M5).
        public string ownedBikes = "ShuuZip";
        public string equippedBike = "ShuuZip";
        public int upgradesEngine;
        public int upgradesBrakes;
        public int upgradesHandling;
        public int upgradesFuel;
        public string outfit = "Classic";

        // Unlocked district gate ids (M5).
        public List<int> unlockedDistricts = new List<int>();

        // Settings.
        public bool soundOn = true;
        public int qualityTier = 1;

        public bool OwnsBike(string id)
        {
            foreach (var part in (ownedBikes ?? string.Empty).Split(','))
                if (part.Trim() == id) return true;
            return false;
        }

        public void AddOwnedBike(string id)
        {
            if (OwnsBike(id)) return;
            ownedBikes = string.IsNullOrEmpty(ownedBikes) ? id : ownedBikes + "," + id;
        }

        public bool IsDistrictUnlocked(int id) => unlockedDistricts != null && unlockedDistricts.Contains(id);

        public void UnlockDistrict(int id)
        {
            if (unlockedDistricts == null) unlockedDistricts = new List<int>();
            if (!unlockedDistricts.Contains(id)) unlockedDistricts.Add(id);
        }
    }
}
