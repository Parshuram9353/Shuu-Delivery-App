using UnityEngine;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Third-person follow camera with smooth riding/on-foot framing transitions,
    /// speed-based FOV, wall avoidance and zero unnecessary shake.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public Transform target;
        public LayerMask obstacleMask = ~0;

        [Header("Riding framing")]
        public float rideDistance = 5.6f;
        public float rideHeight = 2.3f;

        [Header("On-foot framing")]
        public float footDistance = 4.2f;
        public float footHeight = 1.9f;

        public float smoothTime = 0.16f;
        public float framingTransitionSpeed = 6f;
        public float baseFov = 60f;
        public float maxFovBoost = 10f;
        public float collisionRadius = 0.25f;

        public bool Riding { get; set; } = true;
        public float SpeedNorm { get; set; }

        [Header("Look drag (right side of the screen)")]
        public float lookYaw;
        public float lookPitch;
        public float minLookPitch = -28f;
        public float maxLookPitch = 42f;
        public float sensitivity = 1f;

        public static CameraController Active { get; private set; }

        UnityEngine.Camera cam;
        Vector3 velocity;
        float currentDist;
        float currentHeight;
        bool snapNext;

        void Awake()
        {
            cam = GetComponent<UnityEngine.Camera>();
            if (cam == null) cam = UnityEngine.Camera.main;
            currentDist = rideDistance;
            currentHeight = rideHeight;
        }

        void OnEnable() => Active = this;

        void OnDisable()
        {
            if (Active == this) Active = null;
        }

        /// <summary>Orbit offset from the rider, in degrees. Called by the right-side drag pad.</summary>
        public void AddLook(float yawDegrees, float pitchDegrees)
        {
            lookYaw += yawDegrees * sensitivity;
            lookPitch = Mathf.Clamp(lookPitch + pitchDegrees * sensitivity, minLookPitch, maxLookPitch);
        }

        public void Snap() => snapNext = true;

        void LateUpdate()
        {
            if (target == null) return;

            float dt = Time.deltaTime;
            float frameLerp = 1f - Mathf.Exp(-framingTransitionSpeed * dt);
            currentDist = Mathf.Lerp(currentDist, Riding ? rideDistance : footDistance, frameLerp);
            currentHeight = Mathf.Lerp(currentHeight, Riding ? rideHeight : footHeight, frameLerp);

            Vector3 focus = target.position + Vector3.up * 1.15f;
            float yaw = target.eulerAngles.y + lookYaw;
            Quaternion orbit = Quaternion.Euler(lookPitch, yaw, 0f);
            Vector3 desired = focus + orbit * Vector3.back * currentDist + Vector3.up * (currentHeight * 0.35f);

            // Pull the camera in if a wall sits between it and the rider.
            Vector3 from = focus;
            Vector3 toCam = desired - from;
            if (Physics.SphereCast(from, collisionRadius, toCam.normalized, out RaycastHit hit,
                    toCam.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                desired = from + toCam.normalized * Mathf.Max(0.45f, hit.distance - 0.12f);
            }

            if (snapNext)
            {
                transform.position = desired;
                velocity = Vector3.zero;
                currentDist = Riding ? rideDistance : footDistance;
                currentHeight = Riding ? rideHeight : footHeight;
                snapNext = false;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            }

            Vector3 orbitForward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 lookAt = focus + orbitForward * (Riding ? 1.25f : 0.5f);
            transform.LookAt(lookAt);

            if (cam != null)
            {
                float targetFov = baseFov + (Riding ? SpeedNorm * maxFovBoost : 0f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-4.5f * dt));
            }
        }
    }
}
