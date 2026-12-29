using UnityEngine;
using FoodDelivery.Audio;
using FoodDelivery.Core;

namespace FoodDelivery.Player
{
    /// <summary>
    /// On-foot movement using a CharacterController: 50% faster brisk walking,
    /// automatic smooth transition into running at full forward tilt, and
    /// grounded jumping with gravity and building-safe collision.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 3.6f;
        public float runSpeed = 5.2f;
        public float backSpeed = 1.8f;
        public float turnSpeed = 160f;
        public float gravity = -22f;
        public float jumpHeight = 1.35f;
        public float coyoteTime = 0.10f;

        public float CurrentSpeed { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool IsAirborne => controller != null && !controller.isGrounded && airborneTimer > 0.08f;

        CharacterController controller;
        float verticalVelocity;
        float coyoteTimer;
        float airborneTimer;
        float sprintHoldTimer;
        float smoothedForward;
        float stepTimer;
        AudioSource stepSource;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.02f;

            stepSource = gameObject.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.spatialBlend = 0.5f;
        }

        void OnDisable()
        {
            CurrentSpeed = 0f;
            smoothedForward = 0f;
            sprintHoldTimer = 0f;
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, GameInput.Steer * turnSpeed * dt, 0f);

            float throttle = GameInput.Throttle;
            float brake = GameInput.Brake;

            if (throttle >= 0.85f) sprintHoldTimer += dt;
            else sprintHoldTimer = 0f;

            float targetForward = 0f;
            if (throttle > 0.01f)
            {
                float maxFwd = sprintHoldTimer > 0.25f ? runSpeed : walkSpeed;
                targetForward = throttle * maxFwd;
            }
            else if (brake > 0.01f)
            {
                targetForward = -brake * backSpeed;
            }

            smoothedForward = Mathf.MoveTowards(smoothedForward, targetForward, 14f * dt);
            CurrentSpeed = Mathf.Abs(smoothedForward);

            if (controller.isGrounded)
            {
                coyoteTimer = coyoteTime;
                airborneTimer = 0f;
                if (verticalVelocity < 0f) verticalVelocity = -2f;
            }
            else
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
                airborneTimer += dt;
            }

            if (GameInput.ConsumeJump() && coyoteTimer > 0f)
            {
                verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                coyoteTimer = 0f;
                airborneTimer = 0.1f;
                if (stepSource != null) stepSource.PlayOneShot(ProceduralAudio.JumpWhoosh, 0.55f);
            }

            if (controller.isGrounded && CurrentSpeed > 0.4f)
            {
                stepTimer += dt * (CurrentSpeed > 4.0f ? 2.8f : 2.1f);
                if (stepTimer >= 1f)
                {
                    stepTimer = 0f;
                    if (stepSource != null) stepSource.PlayOneShot(ProceduralAudio.Footstep, 0.32f);
                }
            }
            else
            {
                stepTimer = 0.5f;
            }

            verticalVelocity += gravity * dt;

            Vector3 motion = transform.forward * smoothedForward + Vector3.up * verticalVelocity;
            controller.Move(motion * dt);
        }
    }
}
