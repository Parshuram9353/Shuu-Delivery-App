using NUnit.Framework;
using FoodDelivery.Core;

namespace FoodDelivery.Tests
{
    public class EconomyProgressionTests
    {
        [Test]
        public void Reward_EarlyDelivery_GetsBonus()
        {
            int reward = EconomyManager.RewardFor(100, 60f, 120f);
            // frac 0.5 -> multiplier 1.25 -> 125.
            Assert.AreEqual(125, reward);
        }

        [Test]
        public void Reward_PerfectDelivery_GetsMaxBonus()
        {
            int reward = EconomyManager.RewardFor(100, 120f, 120f);
            // frac 1 -> multiplier 1.5 -> 150.
            Assert.AreEqual(150, reward);
        }

        [Test]
        public void Reward_LateDelivery_IsHalved()
        {
            Assert.AreEqual(50, EconomyManager.RewardFor(100, 0f, 120f));
            Assert.AreEqual(50, EconomyManager.RewardFor(100, -5f, 120f));
        }

        [Test]
        public void Rating_Steps_AreOrdered()
        {
            Assert.GreaterOrEqual(EconomyManager.RatingFor(90f, 120f), 5f);
            Assert.AreEqual(4f, EconomyManager.RatingFor(30f, 120f));
            Assert.AreEqual(3f, EconomyManager.RatingFor(6f, 120f));
            Assert.AreEqual(2f, EconomyManager.RatingFor(0f, 120f));
        }

        [Test]
        public void Levels_Cost_120TimesLevel()
        {
            Assert.AreEqual(120, EconomyManager.XpForNextLevel(1));
            Assert.AreEqual(240, EconomyManager.XpForNextLevel(2));
            Assert.AreEqual(1200, EconomyManager.XpForNextLevel(10));
        }

        [Test]
        public void BikeOwnership_StringHelpers_RoundTrip()
        {
            var s = new GameState();
            Assert.IsTrue(s.OwnsBike("ShuuZip"));
            Assert.IsFalse(s.OwnsBike("ShuuSport"));
            s.AddOwnedBike("ShuuSport");
            Assert.IsTrue(s.OwnsBike("ShuuSport"));
            s.AddOwnedBike("ShuuSport"); // idempotent
            Assert.IsTrue(s.OwnsBike("ShuuSport"));
            Assert.IsFalse(s.OwnsBike("ShuuS")); // no prefix matches
        }

        [Test]
        public void Json_Save_RoundTrips_Everything()
        {
            var s = new GameState
            {
                money = 1234, xp = 77, level = 3, deliveriesCompleted = 9,
                ratingSum = 41.5f, ratingCount = 10,
                ownedBikes = "ShuuZip,ShuuSport", equippedBike = "ShuuSport",
                upgradesEngine = 2, upgradesBrakes = 1, upgradesHandling = 3, upgradesFuel = 0,
                outfit = "Night Blue"
            };
            s.UnlockDistrict(0);
            s.UnlockDistrict(1);
            s.UnlockDistrict(1); // duplicate ignored

            var json = UnityEngine.JsonUtility.ToJson(s);
            var back = UnityEngine.JsonUtility.FromJson<GameState>(json);

            Assert.AreEqual(1234, back.money);
            Assert.AreEqual(3, back.level);
            Assert.AreEqual("ShuuSport", back.equippedBike);
            Assert.AreEqual(2, back.upgradesEngine);
            Assert.AreEqual(3, back.upgradesHandling);
            Assert.AreEqual("Night Blue", back.outfit);
            Assert.AreEqual(2, back.unlockedDistricts.Count);
            Assert.AreEqual(1, back.unlockedDistricts[1]);
            Assert.IsTrue(back.OwnsBike("ShuuZip"));
            Assert.IsTrue(back.OwnsBike("ShuuSport"));
        }

        [Test]
        public void GateUnlock_Levels_MapTo_Gates()
        {
            Assert.AreEqual(0, FoodDelivery.World.DistrictGate.GateForLevel(2));
            Assert.AreEqual(1, FoodDelivery.World.DistrictGate.GateForLevel(4));
            Assert.AreEqual(2, FoodDelivery.World.DistrictGate.GateForLevel(8));
            Assert.AreEqual(-1, FoodDelivery.World.DistrictGate.GateForLevel(1));
            Assert.AreEqual(2, FoodDelivery.World.DistrictGate.GateForLevel(9)); // highest stays unlocked
        }
    }
}
