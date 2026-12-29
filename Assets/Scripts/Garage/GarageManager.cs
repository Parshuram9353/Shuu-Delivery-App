using UnityEngine;
using FoodDelivery.Core;
using FoodDelivery.Player;
using FoodDelivery.Vehicle;
using FoodDelivery.World;

namespace FoodDelivery.Garage
{
    /// <summary>
    /// The shop: bikes, upgrades and outfits. Purchases spend EconomyManager
    /// money, persist through GameState and immediately retune the live
    /// MotorcycleController. The garage screen (GarageUI) reads this component.
    /// </summary>
    public class GarageManager : MonoBehaviour
    {
        public struct BikeDef
        {
            public string Id, Name;
            public int Cost;
            public float MaxSpeedKmh, EngineForce, ColorR, ColorG, ColorB;
            public string Blurb;
        }

        public struct UpgradeDef
        {
            public string Key, Name;
            public int BaseCost;
        }

        public static GarageManager Instance { get; private set; }

        public static readonly BikeDef[] Bikes =
        {
            new BikeDef { Id = "ShuuZip",     Name = "Shuu Zip",     Cost = 0,    MaxSpeedKmh = 62f, EngineForce = 1500f, ColorR = 0.2f,  ColorG = 0.7f,  ColorB = 0.7f, Blurb = "Reliable starter scooter" },
            new BikeDef { Id = "ShuuSport",   Name = "Shuu Sport",   Cost = 2500, MaxSpeedKmh = 78f, EngineForce = 1950f, ColorR = 0.9f,  ColorG = 0.2f,  ColorB = 0.15f, Blurb = "Quick pickup, sporty red" },
            new BikeDef { Id = "ShuuCruiser", Name = "Shuu Cruiser", Cost = 6000, MaxSpeedKmh = 88f, EngineForce = 2300f, ColorR = 0.15f, ColorG = 0.2f,  ColorB = 0.45f, Blurb = "Fast long-haul machine" },
        };

        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { Key = "upgradesEngine",    Name = "Engine Tune",  BaseCost = 450 },
            new UpgradeDef { Key = "upgradesBrakes",     Name = "Brake Pads",  BaseCost = 300 },
            new UpgradeDef { Key = "upgradesHandling",   Name = "Handling Kit", BaseCost = 350 },
            new UpgradeDef { Key = "upgradesFuel",       Name = "Fuel Tank",   BaseCost = 250 },
        };

        public static readonly string[] Outfits = { "Classic", "Night Blue", "Forest Green", "Midnight Black" };
        static readonly Color[] OutfitColors =
        {
            new Color(0.95f, 0.45f, 0.15f), new Color(0.2f, 0.35f, 0.8f),
            new Color(0.15f, 0.6f, 0.35f), new Color(0.15f, 0.15f, 0.18f)
        };

        [Header("Scene references (wired by scene builder)")]
        public MotorcycleController bike;
        public RiderAnimator riderAnimator;
        public CityRegistry registry;
        public GameManager gameManager;
        public Transform[] displayBikes;

        public bool IsOpen { get; private set; }
        public int SelectedBikeIndex { get; private set; }

        void Awake() => Instance = this;

        void Start()
        {
            var economy = EconomyManager.Instance;
            if (economy != null)
            {
                ApplyBikeStats(economy.State.equippedBike, economy.State);
                ApplyOutfit(economy.State.outfit);
                economy.OnLevelUp += World.DistrictGate.RefreshAll;
            }
        }

        public int UpgradeLevel(GameState state, int upgradeIndex)
        {
            switch (Upgrades[upgradeIndex].Key)
            {
                case "upgradesEngine": return state.upgradesEngine;
                case "upgradesBrakes": return state.upgradesBrakes;
                case "upgradesHandling": return state.upgradesHandling;
                default: return state.upgradesFuel;
            }
        }

        public static int UpgradeCost(int index, int currentLevel) =>
            Upgrades[index].BaseCost * (currentLevel + 1);

        public static int MaxUpgradeLevel => 3;

        public static int BikeIndexFor(string id)
        {
            for (int i = 0; i < Bikes.Length; i++)
                if (Bikes[i].Id == id) return i;
            return 0;
        }

        // ---------------- world interaction ----------------

        /// <summary>Open the shop when parked near the garage anchor.</summary>
        public bool TryOpenFromWorld()
        {
            if (registry == null || registry.garage == null || gameManager == null) return false;
            if (gameManager.IsRiding && bike != null && bike.SpeedKmh > 3f) return false;
            Vector3 pos = gameManager.IsRiding && bike != null ? bike.transform.position : gameManager.riderRoot.position;
            if (Vector3.Distance(pos, registry.garage.position) > 16f) return false;
            Open();
            return true;
        }

        public void Open()
        {
            IsOpen = true;
            SelectedBikeIndex = BikeIndexFor(EconomyManager.Instance != null ? EconomyManager.Instance.State.equippedBike : "ShuuZip");
            Time.timeScale = 0f;
            GameInput.ResetAll();
            GarageUI.Show(this);
        }

        public void Close()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            GarageUI.Hide();
        }

        public void SelectBike(int index) => SelectedBikeIndex = Mathf.Clamp(index, 0, Bikes.Length - 1);

        public bool BuySelectedBike()
        {
            var economy = EconomyManager.Instance;
            if (economy == null) return false;
            var bikeDef = Bikes[SelectedBikeIndex];
            if (economy.State.OwnsBike(bikeDef.Id)) { EquipBike(bikeDef.Id); return true; }
            if (!economy.TrySpend(bikeDef.Cost)) return false;
            economy.State.AddOwnedBike(bikeDef.Id);
            EquipBike(bikeDef.Id);
            economy.Save();
            return true;
        }

        public void EquipBike(string id)
        {
            var economy = EconomyManager.Instance;
            if (economy == null) return;
            economy.State.equippedBike = id;
            ApplyBikeStats(id, economy.State);
            economy.Save();
        }

        public bool BuyUpgrade(int upgradeIndex)
        {
            var economy = EconomyManager.Instance;
            if (economy == null) return false;
            int level = UpgradeLevel(economy.State, upgradeIndex);
            if (level >= MaxUpgradeLevel) return false;
            if (!economy.TrySpend(UpgradeCost(upgradeIndex, level))) return false;
            SetUpgradeLevel(economy.State, upgradeIndex, level + 1);
            ApplyBikeStats(economy.State.equippedBike, economy.State);
            economy.Save();
            return true;
        }

        public bool BuyOutfit(int outfitIndex)
        {
            var economy = EconomyManager.Instance;
            if (economy == null) return false;
            int cost = outfitIndex == 0 ? 0 : 400;
            if (!economy.TrySpend(cost)) return false;
            economy.State.outfit = Outfits[outfitIndex];
            ApplyOutfit(Outfits[outfitIndex]);
            economy.Save();
            return true;
        }

        static void SetUpgradeLevel(GameState state, int index, int level)
        {
            switch (Upgrades[index].Key)
            {
                case "upgradesEngine": state.upgradesEngine = level; break;
                case "upgradesBrakes": state.upgradesBrakes = level; break;
                case "upgradesHandling": state.upgradesHandling = level; break;
                default: state.upgradesFuel = level; break;
            }
        }

        // ---------------- applying to the live scooter/rider ----------------

        void ApplyBikeStats(string bikeId, GameState state)
        {
            if (bike == null) return;
            int idx = BikeIndexFor(bikeId);
            var def = Bikes[idx];

            bike.maxSpeedKmh = def.MaxSpeedKmh + state.upgradesEngine * 2.5f;
            bike.engineForce = def.EngineForce * (1f + 0.08f * state.upgradesEngine);
            bike.brakeForce = 3200f * (1f + 0.12f * state.upgradesBrakes);
            bike.maxYawTorque = 540f * (1f + 0.10f * state.upgradesHandling);
            bike.steerSpeed = 16f;
            bike.gripFactor = 12f * (1f + 0.08f * state.upgradesHandling);
            bike.fuelCapacity = 6f + 1.2f * state.upgradesFuel;
            bike.fuelLiters = Mathf.Min(bike.fuelLiters, bike.fuelCapacity);

            // Recolour the body panels: shared material swap with an instanced copy.
            Color body = new Color(def.ColorR, def.ColorG, def.ColorB);
            foreach (var r in bike.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.sharedMaterial == null) continue;
                if (r.sharedMaterial.name.Contains("Scooter"))
                {
                    var copy = Instantiate(r.sharedMaterial);
                    copy.name = "ScooterBodyRuntime";
                    if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", body);
                    if (copy.HasProperty("_Color")) copy.SetColor("_Color", body);
                    r.sharedMaterial = copy;
                }
            }
        }

        void ApplyOutfit(string outfit)
        {
            int idx = 0;
            for (int i = 0; i < Outfits.Length; i++)
                if (Outfits[i] == outfit) idx = i;
            Color c = OutfitColors[idx];

            Transform riderRoot = gameManager != null ? gameManager.riderRoot : (riderAnimator != null ? riderAnimator.transform : null);
            if (riderRoot == null) return;
            foreach (var r in riderRoot.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.sharedMaterial == null) continue;
                bool jacket = r.sharedMaterial.name.Contains("Jacket") || r.sharedMaterial.name.Contains("Backpack");
                if (!jacket) continue;
                var copy = Instantiate(r.sharedMaterial);
                copy.name = "OutfitRuntime";
                if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", c);
                if (copy.HasProperty("_Color")) copy.SetColor("_Color", c);
                r.sharedMaterial = copy;
            }
        }
    }
}
