using NUnit.Framework;
using UnityEngine;
using FoodDelivery.Vehicle;

namespace FoodDelivery.Tests
{
    public class BikeMathTests
    {
        [Test]
        public void SpeedConversion_RoundTrips()
        {
            Assert.AreEqual(36f, BikeMath.ToKmh(10f), 0.001f);
            Assert.AreEqual(10f, BikeMath.ToMs(36f), 0.001f);
        }

        [Test]
        public void EngineDerate_FullAtZeroDamage_FloorAtMax()
        {
            Assert.AreEqual(1f, BikeMath.EngineDerate(0f), 0.001f);
            Assert.AreEqual(0.7f, BikeMath.EngineDerate(50f), 0.001f);
            Assert.AreEqual(0.4f, BikeMath.EngineDerate(100f), 0.001f);
            Assert.AreEqual(1f, BikeMath.EngineDerate(-20f), 0.001f);
            Assert.AreEqual(0.4f, BikeMath.EngineDerate(500f), 0.001f);
        }

        [Test]
        public void FuelBurn_IdlePositive_AndIncreasesWithThrottle()
        {
            float idle = BikeMath.FuelBurnRate(0f, 0f);
            Assert.Greater(idle, 0f);
            Assert.Greater(BikeMath.FuelBurnRate(0.5f, 5f), idle);
            Assert.Greater(BikeMath.FuelBurnRate(1f, 5f), BikeMath.FuelBurnRate(0.5f, 5f));
        }

        [Test]
        public void SteerFactor_ZeroAtStandstill_BoundedElsewhere()
        {
            Assert.AreEqual(0f, BikeMath.SteerFactor(0f), 0.001f);
            for (float s = 1f; s <= 30f; s += 1f)
            {
                float f = BikeMath.SteerFactor(s);
                Assert.Greater(f, 0f);
                Assert.LessOrEqual(f, 1f);
            }
        }

        [Test]
        public void CollisionDamage_IgnoresLightImpacts_ClampsHeavy()
        {
            Assert.AreEqual(0f, BikeMath.CollisionDamage(2f));
            Assert.AreEqual(0f, BikeMath.CollisionDamage(4f));
            Assert.AreEqual(18f, BikeMath.CollisionDamage(10f), 0.001f);
            Assert.AreEqual(60f, BikeMath.CollisionDamage(200f), 0.001f);
        }

        [Test]
        public void Damage_ClampedToHundred()
        {
            Assert.AreEqual(0f, BikeMath.ClampDamage(-5f));
            Assert.AreEqual(100f, BikeMath.ClampDamage(150f));
            Assert.AreEqual(42f, BikeMath.ClampDamage(42f));
        }

        [Test]
        public void Drag_GrowsQuadratically()
        {
            float a = BikeMath.DragForce(5f, 5f);
            float b = BikeMath.DragForce(10f, 5f);
            Assert.AreEqual(4f * a, b, 0.001f);
        }

        [Test]
        public void TimeBonus_RewardsEarlyDelivery()
        {
            Assert.AreEqual(1f, BikeMath.TimeBonusMultiplier(0f, 100f), 0.001f);
            Assert.AreEqual(1.5f, BikeMath.TimeBonusMultiplier(100f, 100f), 0.001f);
            Assert.AreEqual(1f, BikeMath.TimeBonusMultiplier(-10f, 100f), 0.001f);
            Assert.AreEqual(1f, BikeMath.TimeBonusMultiplier(50f, 0f), 0.001f);
        }
    }
}
