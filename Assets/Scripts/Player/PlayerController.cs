using UnityEngine;
using FoodDelivery.Core;

namespace FoodDelivery.Player
{
    /// <summary>
    /// On-foot movement using a CharacterController. Steer buttons rotate the rider,
    /// throttle walks forward, brake steps back. Enabled only while dismounted.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 2.4f;
        public float backSpeed = 1.2f;
        public float turnSpeed = 150f;
        public float gravity = -22f;

        public float CurrentSpeed { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;

        CharacterController controller;
        float verticalVelocity;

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

        void Update()
        {
            if (Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, GameInput.Steer * turnSpeed * dt, 0f);

            float forward = GameInput.Throttle * walkSpeed - GameInput.Brake * backSpeed;
            CurrentSpeed = Mathf.Abs(forward);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * dt;

            Vector3 motion = transform.forward * forward + Vector3.up * verticalVelocity;
            controller.Move(motion * dt);
        }
    }
}
