using UnityEngine;
using FoodDelivery.Core;

namespace FoodDelivery.Player
{
    /// <summary>
    /// On-foot movement using a CharacterController. Steer turns the rider,
    /// throttle walks/runs forward, brake steps back, and jump launches when grounded.
    /// Enabled only while dismounted.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 3.6f;
        public float runSpeed = 5.6f;
        public float backSpeed = 1.8f;
        public float turnSpeed = 185f;
        public float jumpHeight = 1.35f;
        public float gravity = -22f;
        public float speedSmooth = 10f;

        public float CurrentSpeed { get; private set; }
        public float TurnRate { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool IsAirborne => controller != null && !controller.isGrounded;

        CharacterController controller;
        float verticalVelocity;
        float smoothedForward;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.02f;
        }

        void OnDisable()
        {
            smoothedForward = 0f;
            CurrentSpeed = 0f;
            TurnRate = 0f;
            IsRunning = false;
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            float steer = GameInput.Steer;
            TurnRate = steer;
            transform.Rotate(0f, steer * turnSpeed * dt, 0f);

            float throttle = GameInput.Throttle;
            float brake = GameInput.Brake;
            bool wantsRun = throttle > 0.1f && (GameInput.KeyboardSprint || GameInput.TouchThrottleAnalog >= 0.85f);
            float forwardMax = wantsRun ? runSpeed : walkSpeed;
            float targetForward = throttle * forwardMax - brake * backSpeed;

            smoothedForward = Mathf.MoveTowards(smoothedForward, targetForward, speedSmooth * dt);
            CurrentSpeed = Mathf.Abs(smoothedForward);
            IsRunning = wantsRun && CurrentSpeed > walkSpeed + 0.35f;

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f;
                if (GameInput.ConsumeJump())
                {
                    verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                }
            }
            else
            {
                // Discard buffered jump while airborne so player cannot multi-jump.
                GameInput.ConsumeJump();
            }

            verticalVelocity += gravity * dt;

            Vector3 motion = transform.forward * smoothedForward + Vector3.up * verticalVelocity;
            controller.Move(motion * dt);
        }
    }
}
