using NUnit.Framework;
using FoodDelivery.Core;

namespace FoodDelivery.Tests
{
    public class GameInputTests
    {
        [SetUp]
        public void SetUp() => GameInput.ResetAll();

        [TearDown]
        public void TearDown() => GameInput.ResetAll();

        [Test]
        public void Steer_TouchOverridesWeakerKeyboard()
        {
            GameInput.KeyboardSteer = 0.4f;
            GameInput.TouchSteerRight = true;
            Assert.AreEqual(1f, GameInput.Steer, 0.001f);
        }

        [Test]
        public void Steer_KeyboardWinsWhenStronger()
        {
            GameInput.KeyboardSteer = -1f;
            GameInput.TouchSteerRight = true;
            Assert.AreEqual(-1f, GameInput.Steer, 0.001f);
        }

        [Test]
        public void Throttle_CombinesByMax()
        {
            GameInput.KeyboardThrottle = 0.6f;
            Assert.AreEqual(0.6f, GameInput.Throttle, 0.001f);
            GameInput.TouchThrottle = true;
            Assert.AreEqual(1f, GameInput.Throttle, 0.001f);
        }

        [Test]
        public void EdgeActions_ConsumeExactlyOnce()
        {
            GameInput.PressHorn();
            Assert.IsTrue(GameInput.ConsumeHorn());
            Assert.IsFalse(GameInput.ConsumeHorn());

            GameInput.PressInteract();
            Assert.IsTrue(GameInput.ConsumeInteract());
            Assert.IsFalse(GameInput.ConsumeInteract());

            GameInput.PressPause();
            Assert.IsTrue(GameInput.ConsumePause());
            Assert.IsFalse(GameInput.ConsumePause());

            GameInput.PressJump();
            Assert.IsTrue(GameInput.ConsumeJump());
            Assert.IsFalse(GameInput.ConsumeJump());
        }

        [Test]
        public void ResetAll_ClearsChannelsAndBumpsGeneration()
        {
            int gen = GameInput.ResetGeneration;
            GameInput.TouchThrottle = true;
            GameInput.KeyboardSteer = 1f;
            GameInput.PressHorn();
            GameInput.ResetAll();
            Assert.AreEqual(0f, GameInput.Throttle);
            Assert.AreEqual(0f, GameInput.Steer);
            Assert.IsFalse(GameInput.ConsumeHorn());
            Assert.AreEqual(gen + 1, GameInput.ResetGeneration);
        }
    }
}
