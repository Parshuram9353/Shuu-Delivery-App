using UnityEngine;
using UnityEngine.InputSystem;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Reads keyboard + gamepad through the Unity Input System (actions created in
    /// code, no .inputactions asset required) and feeds GameInput every frame.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        InputActionAsset actions;
        InputAction throttle;
        InputAction brake;
        InputAction steer;
        InputAction horn;
        InputAction interact;
        InputAction pause;
        InputAction jump;
        InputAction sprint;

        void Awake()
        {
            actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Drive");
            actions.AddActionMap(map);

            throttle = map.AddAction("Throttle", InputActionType.Button);
            throttle.AddBinding("<Keyboard>/w");
            throttle.AddBinding("<Keyboard>/upArrow");
            throttle.AddBinding("<Gamepad>/rightTrigger");

            brake = map.AddAction("Brake", InputActionType.Button);
            brake.AddBinding("<Keyboard>/s");
            brake.AddBinding("<Keyboard>/downArrow");
            brake.AddBinding("<Gamepad>/leftTrigger");

            steer = map.AddAction("Steer", InputActionType.Value);
            steer.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            steer.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            steer.AddBinding("<Gamepad>/leftStick/x");

            horn = map.AddAction("Horn", InputActionType.Button);
            horn.AddBinding("<Keyboard>/h");
            horn.AddBinding("<Gamepad>/buttonEast");

            interact = map.AddAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonWest");

            pause = map.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");

            jump = map.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            sprint = map.AddAction("Sprint", InputActionType.Button);
            sprint.AddBinding("<Keyboard>/leftShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            actions.Enable();
        }

        void Update()
        {
            GameInput.KeyboardThrottle = throttle.ReadValue<float>();
            GameInput.KeyboardBrake = brake.ReadValue<float>();
            GameInput.KeyboardSteer = Mathf.Clamp(steer.ReadValue<float>(), -1f, 1f);
            GameInput.KeyboardSprint = sprint.IsPressed();

            if (horn.WasPressedThisFrame()) GameInput.PressHorn();
            if (interact.WasPressedThisFrame()) GameInput.PressInteract();
            if (pause.WasPressedThisFrame()) GameInput.PressPause();
            if (jump.WasPressedThisFrame()) GameInput.PressJump();
        }

        void OnDestroy()
        {
            if (actions != null)
            {
                actions.Disable();
                actions = null;
            }
        }
    }
}
