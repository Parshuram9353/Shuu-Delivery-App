using System;
using UnityEngine;
using FoodDelivery.Vehicle;
using FoodDelivery.World;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Money, XP, levels, delivery rating and district unlocks. All money math
    /// that tests need lives in the pure static section at the bottom.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        public GameState State { get; private set; }

        /// <summary>Raised after money changes (purchases, rewards).</summary>
        public event Action OnMoneyChanged;
        /// <summary>Raised with the new level whenever the player levels up.</summary>
        public event Action<int> OnLevelUp;
        /// <summary>Raised with the gate id when a district gate unlocks.</summary>
        public event Action<int> OnDistrictUnlocked;

        void Awake()
        {
            Instance = this;
            var saver = FindObjectOfType<SaveManager>();
            if (saver == null) saver = gameObject.AddComponent<SaveManager>();
            State = saver.Load();
        }

        public int Money => State.money;
        public int Level => State.level;
        public float AverageRating => State.ratingCount > 0 ? State.ratingSum / State.ratingCount : 5f;
        public int DeliveriesCompleted => State.deliveriesCompleted;

        public bool CanAfford(int amount) => State.money >= amount;

        public bool TrySpend(int amount)
        {
            if (amount < 0 || State.money < amount) return false;
            State.money -= amount;
            OnMoneyChanged?.Invoke();
            Save();
            return true;
        }

        public void AddMoney(int amount)
        {
            State.money += Mathf.Max(0, amount);
            OnMoneyChanged?.Invoke();
        }

        public void AddXp(int amount)
        {
            State.xp += Mathf.Max(0, amount);
            while (State.level < 20 && State.xp >= XpForNextLevel(State.level))
            {
                State.xp -= XpForNextLevel(State.level);
                State.level++;
                OnLevelUp?.Invoke(State.level);
                int gate = World.DistrictGate.GateForLevel(State.level);
                if (gate >= 0 && !State.IsDistrictUnlocked(gate))
                {
                    State.UnlockDistrict(gate);
                    OnDistrictUnlocked?.Invoke(gate);
                }
            }
            Save();
        }

        public void RegisterDelivery(int reward, int xp, float rating)
        {
            State.deliveriesCompleted++;
            State.ratingSum += Mathf.Clamp(rating, 1f, 5f);
            State.ratingCount++;
            AddMoney(reward);
            AddXp(xp);
            Save();
        }

        public void Save()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Save(State);
        }

        // ---------------- pure math (unit-tested) ----------------

        public static int XpForNextLevel(int currentLevel) => 120 * Mathf.Max(1, currentLevel);

        /// <summary>Total payout for one delivery, including the early-bonus / late penalty.</summary>
        public static int RewardFor(int baseReward, float secondsLeft, float secondsLimit)
        {
            baseReward = Mathf.Max(0, baseReward);
            if (secondsLeft <= 0f) return Mathf.RoundToInt(baseReward * 0.5f);          // late: half pay
            float bonus = BikeMath.TimeBonusMultiplier(secondsLeft, secondsLimit);        // 1.0 .. 1.5
            return Mathf.RoundToInt(baseReward * bonus);
        }

        /// <summary>Customer star rating from how much of the limit was left.</summary>
        public static float RatingFor(float secondsLeft, float secondsLimit)
        {
            if (secondsLimit <= 0f) return 4f;
            float frac = Mathf.Clamp01(secondsLeft / secondsLimit);
            if (frac > 0.5f) return 5f;
            if (frac > 0.2f) return 4f;
            return secondsLeft > 0f ? 3f : 2f;
        }
    }
}
