using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.Core;
using FoodDelivery.UI;

namespace FoodDelivery.Garage
{
    /// <summary>
    /// The garage screen: bike list with BUY/EQUIP, four upgrade tracks with
    /// level pips and prices, outfit swatches, and a live money readout. Built
    /// entirely at runtime by UIFactory; every button performs a real action.
    /// </summary>
    public static class GarageUI
    {
        static Canvas canvas;
        static GameObject overlay;
        static Text moneyLabel, levelLabel, infoLabel;
        static readonly List<Text> bikeLabels = new List<Text>();
        static readonly List<Text> upgradeLabels = new List<Text>();
        static readonly List<Text> outfitLabels = new List<Text>();

        public static void Show(GarageManager garage)
        {
            EnsureBuilt(garage);
            overlay.SetActive(true);
            Refresh(garage);
        }

        public static void Hide()
        {
            if (overlay != null) overlay.SetActive(false);
        }

        static void EnsureBuilt(GarageManager garage)
        {
            if (canvas != null) return;
            canvas = UIFactory.Canvas("GarageCanvas", 12);
            var root = UIFactory.SafeRoot(canvas.transform).transform;

            overlay = UIFactory.FullOverlay(root, new Color(0f, 0f, 0f, 0.8f));
            var box = UIFactory.Panel("GarageBox", overlay.transform, new Color(0.1f, 0.12f, 0.17f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 780f));

            UIFactory.PlaceLabel("Title", box.transform, "SHUU GARAGE", 52, new Color(1f, 0.8f, 0.4f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(600f, 70f));
            moneyLabel = UIFactory.PlaceLabel("Money", box.transform, "", 30, new Color(0.4f, 0.95f, 0.5f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -80f), new Vector2(320f, 40f), TextAnchor.MiddleLeft);
            levelLabel = UIFactory.PlaceLabel("Level", box.transform, "", 28, new Color(1f, 0.9f, 0.5f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -80f), new Vector2(320f, 40f), TextAnchor.MiddleRight);

            // ---- Left column: bikes ----
            UIFactory.PlaceLabel("BikesHeader", box.transform, "VEHICLES", 32, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -140f), new Vector2(560f, 44f), TextAnchor.MiddleLeft);
            bikeLabels.Clear();
            for (int i = 0; i < GarageManager.Bikes.Length; i++)
            {
                int captured = i;
                float y = -200f - i * 120f;
                UIFactory.ButtonOf("Bike" + i, box.transform, "", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(40f, y), new Vector2(560f, 104f), () =>
                    {
                        garage.SelectBike(captured);
                        Refresh(garage);
                    }, new Color(1f, 1f, 1f, 0.08f), 24);
                bikeLabels.Add(UIFactory.PlaceLabel("BikeLabel" + i, box.transform, "", 22, Color.white,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, y - 4f), new Vector2(440f, 30f), TextAnchor.MiddleLeft));
            }
            int bikeCount = GarageManager.Bikes.Length;
            UIFactory.ButtonOf("BuySelected", box.transform, "BUY / EQUIP SELECTED", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -200f - bikeCount * 120f - 10f), new Vector2(560f, 80f), () =>
                {
                    garage.BuySelectedBike();
                    Refresh(garage);
                }, UIFactory.Accent, 28);

            // ---- Middle column: upgrades ----
            UIFactory.PlaceLabel("UpHeader", box.transform, "UPGRADES", 32, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(40f, -140f), new Vector2(400f, 44f), TextAnchor.MiddleLeft);
            upgradeLabels.Clear();
            for (int i = 0; i < GarageManager.Upgrades.Length; i++)
            {
                int captured = i;
                float y = -200f - i * 120f;
                UIFactory.ButtonOf("Up" + i, box.transform, "BUY", new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                    new Vector2(320f, y), new Vector2(150f, 70f), () =>
                    {
                        garage.BuyUpgrade(captured);
                        Refresh(garage);
                    }, UIFactory.AccentAlt, 26);
                upgradeLabels.Add(UIFactory.PlaceLabel("UpLabel" + i, box.transform, "", 24, Color.white,
                    new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(40f, y + 20f), new Vector2(400f, 34f), TextAnchor.MiddleLeft));
            }

            // ---- Right column: outfits ----
            UIFactory.PlaceLabel("OutHeader", box.transform, "RIDER OUTFITS", 32, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -140f), new Vector2(500f, 44f), TextAnchor.MiddleLeft);
            outfitLabels.Clear();
            for (int i = 0; i < GarageManager.Outfits.Length; i++)
            {
                int captured = i;
                float y = -200f - i * 110f;
                var btn = UIFactory.ButtonOf("Outfit" + i, box.transform, GarageManager.Outfits[i], new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-460f, y), new Vector2(420f, 80f), () =>
                    {
                        garage.BuyOutfit(captured);
                        Refresh(garage);
                    }, new Color(1f, 1f, 1f, 0.1f), 24);
                outfitLabels.Add(btn.GetComponentInChildren<Text>());
            }

            infoLabel = UIFactory.PlaceLabel("Info", box.transform, "", 24, new Color(0.85f, 0.9f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1200f, 40f));

            UIFactory.ButtonOf("CloseGarage", box.transform, "CLOSE", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(360f, 80f), () => garage.Close(), UIFactory.Accent, 32);
        }

        static void Refresh(GarageManager garage)
        {
            var economy = EconomyManager.Instance;
            if (economy == null) return;
            var state = economy.State;

            moneyLabel.text = "Money: Rs " + state.money;
            levelLabel.text = "Level " + state.level + "  -  " + economy.DeliveriesCompleted + " deliveries";

            int equipped = GarageManager.BikeIndexFor(state.equippedBike);
            for (int i = 0; i < GarageManager.Bikes.Length && i < bikeLabels.Count; i++)
            {
                var b = GarageManager.Bikes[i];
                bool owned = state.OwnsBike(b.Id);
                bool equippedNow = i == equipped;
                bikeLabels[i].text = b.Name + "  -  " + b.Blurb + "\n" +
                    "Top speed " + Mathf.RoundToInt(b.MaxSpeedKmh) + " km/h   " +
                    (equippedNow ? "[EQUIPPED]" : owned ? "[owned]" : "Rs " + b.Cost);
                bikeLabels[i].color = garage.SelectedBikeIndex == i ? new Color(1f, 0.85f, 0.4f) : Color.white;
            }

            for (int i = 0; i < GarageManager.Upgrades.Length && i < upgradeLabels.Count; i++)
            {
                int level = garage.UpgradeLevel(state, i);
                int cost = GarageManager.UpgradeCost(i, level);
                string pips = "";
                for (int p = 0; p < GarageManager.MaxUpgradeLevel; p++) pips += p < level ? "*" : "-";
                upgradeLabels[i].text = GarageManager.Upgrades[i].Name + "   [" + pips + "]   " +
                    (level >= GarageManager.MaxUpgradeLevel ? "MAX" : "Rs " + cost);
            }

            for (int i = 0; i < outfitLabels.Count; i++) outfitLabels[i].text = GarageManager.Outfits[i];

            var sel = GarageManager.Bikes[garage.SelectedBikeIndex];
            infoLabel.text = state.money < sel.Cost && !state.OwnsBike(sel.Id)
                ? "Not enough money for the " + sel.Name + " - complete more deliveries!"
                : "Stats apply the moment you equip. Fuel tank upgrade also raises range.";
        }
    }
}
