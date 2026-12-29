using UnityEngine;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Central input state. Keyboard/gamepad (InputReader) and on-screen touch
    /// buttons (PressableButton) both write here; gameplay reads the combined values.
    /// </summary>
    public static class GameInput
    {
        // Keyboard / gamepad channels
        public static float KeyboardSteer;
        public static float KeyboardThrottle;
        public static float KeyboardBrake;
        public static bool KeyboardSprint;

        // Touch channels. Buttons are on/off; the joystick writes analog values.
        public static bool TouchSteerLeft;
        public static bool TouchSteerRight;
        public static bool TouchThrottle;
        public static bool TouchBrake;
        public static float TouchSteer;
        public static float TouchThrottleAnalog;
        public static float TouchBrakeAnalog;

        // Edge-triggered actions (set on press, consumed by GameManager / PlayerController)
        static bool hornPressed;
        static bool interactPressed;
        static bool pausePressed;
        static bool jumpPressed;

        /// <summary>Increments on ResetAll so held UI buttons can release themselves.</summary>
        public static int ResetGeneration { get; private set; }

        public static float Steer
        {
            get
            {
                float touch = TouchSteer;
                if (TouchSteerLeft) touch = -1f;
                if (TouchSteerRight) touch = 1f;
                return Mathf.Abs(KeyboardSteer) >= Mathf.Abs(touch) ? KeyboardSteer : touch;
            }
        }

        public static float Throttle => Mathf.Max(KeyboardThrottle, TouchThrottle ? 1f : 0f, Mathf.Clamp01(TouchThrottleAnalog));
        public static float Brake => Mathf.Max(KeyboardBrake, TouchBrake ? 1f : 0f, Mathf.Clamp01(TouchBrakeAnalog));

        public static void PressHorn() { hornPressed = true; }
        public static void PressInteract() { interactPressed = true; }
        public static void PressPause() { pausePressed = true; }
        public static void PressJump() { jumpPressed = true; }

        public static bool ConsumeHorn()
        {
            bool v = hornPressed;
            hornPressed = false;
            return v;
        }

        public static bool ConsumeInteract()
        {
            bool v = interactPressed;
            interactPressed = false;
            return v;
        }

        public static bool ConsumePause()
        {
            bool v = pausePressed;
            pausePressed = false;
            return v;
        }

        public static bool ConsumeJump()
        {
            bool v = jumpPressed;
            jumpPressed = false;
            return v;
        }

        public static void ResetAll()
        {
            KeyboardSteer = KeyboardThrottle = KeyboardBrake = 0f;
            KeyboardSprint = false;
            TouchSteerLeft = TouchSteerRight = TouchThrottle = TouchBrake = false;
            TouchSteer = TouchThrottleAnalog = TouchBrakeAnalog = 0f;
            hornPressed = interactPressed = pausePressed = jumpPressed = false;
            ResetGeneration++;
        }
    }
}
