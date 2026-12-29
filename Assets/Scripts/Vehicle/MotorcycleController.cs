using UnityEngine;
using FoodDelivery.Core;

namespace FoodDelivery.Vehicle
{
    /// <summary>
    /// Arcade-sim motorcycle using raycast suspension (stable on two wheels, unlike
    /// WheelCollider). Root origin sits at ground level between the wheels, +Z forward.
    /// All tuning math lives in BikeMath so it can be unit-tested.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MotorcycleController : MonoBehaviour
    {
        [Header("Visual references (wired by scene builder)")]
        public Transform frontWheelVisual;
        public Transform rearWheelVisual;
        public Transform frontForkVisual;
        public Transform leanRoot;
        public Transform seatAnchor;
        public Transform dismountPoint;

        [Header("Wheels & suspension")]
        public float wheelRadius = 0.28f;
        public float wheelBase = 1.32f;
        public float axleHeight = 0.45f;
        public float suspensionRest = 0.34f;
        public float suspensionTravel = 0.22f;
        public float springStrength = 9500f;
        public float springDamper = 950f;
        public LayerMask groundMask = ~0;

        [Header("Drive")]
        public float engineForce = 1500f;
        public float brakeForce = 3200f;
        public float reverseForce = 700f;
        public float maxSpeedKmh = 62f;
        public float maxReverseKmh = 9f;
        public float dragCoefficient = 5f;
        public float rollingResistance = 25f;
        public float baseMass = 160f;
        public float riderMass = 75f;

        [Header("Steering & balance")]
        public float steerSpeed = 26f;
        public float maxYawTorque = 2250f;
        public float uprightStrength = 1100f;
        public float uprightDamping = 145f;
        public float gripFactor = 16f;
        public float maxGripForce = 7500f;
        public float visualLeanDegrees = 14f;
        public float forkSteerDegrees = 42f;

        [Header("Fuel & damage")]
        public float fuelCapacity = 6f;
        public float fuelLiters = 6f;
        [Range(0f, 100f)] public float damage;

        public bool IsMounted { get; private set; }
        public bool EngineRunning => IsMounted && fuelLiters > 0f;
        public float SpeedKmh => BikeMath.ToKmh(HorizontalVelocity.magnitude);
        public float ForwardSpeedMs => Vector3.Dot(HorizontalVelocity, transform.forward);
        public float ThrottleInput { get; private set; }
        public float SteerSmoothed { get; private set; }
        public bool RearGrounded { get; private set; }

        public event System.Action OnHonk;
        public event System.Action<float> OnDamaged;

        Rigidbody rb;
        Vector3 HorizontalVelocity => new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        float spinAngle;
        float steerSmooth;
        float rearWheelY, frontWheelY;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = baseMass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.angularDrag = 2.5f;
            rb.drag = 0.02f;
            rb.maxAngularVelocity = 8f;
            rb.centerOfMass = new Vector3(0f, 0.32f, 0.05f);
            rearWheelY = frontWheelY = axleHeight - suspensionRest;
        }

        public void Mount()
        {
            IsMounted = true;
            rb.mass = baseMass + riderMass;
            rb.WakeUp();
        }

        public void Dismount()
        {
            IsMounted = false;
            rb.mass = baseMass;
            steerSmooth = 0f;
        }

        public void Honk() => OnHonk?.Invoke();

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            rb.position = position;
            rb.rotation = rotation;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(position, rotation);
            steerSmooth = 0f;
        }

        public void Refuel(float liters)
        {
            fuelLiters = Mathf.Clamp(fuelLiters + liters, 0f, fuelCapacity);
        }

        public void Repair(float amount)
        {
            damage = BikeMath.ClampDamage(damage - amount);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            float steerTarget = 0f, throttle = 0f, brake = 0f;
            if (IsMounted)
            {
                steerTarget = GameInput.Steer;
                throttle = GameInput.Throttle;
                brake = GameInput.Brake;
            }
            ThrottleInput = throttle;
            steerSmooth = Mathf.MoveTowards(steerSmooth, steerTarget, steerSpeed * dt);
            SteerSmoothed = steerSmooth;

            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            float forwardSpeed = ForwardSpeedMs;
            float speedMs = HorizontalVelocity.magnitude;

            // --- Suspension raycasts ---
            Vector3 rearAnchor = transform.TransformPoint(new Vector3(0f, axleHeight, -wheelBase * 0.5f));
            Vector3 frontAnchor = transform.TransformPoint(new Vector3(0f, axleHeight, wheelBase * 0.5f));
            float maxDist = suspensionRest + wheelRadius;

            bool rearHit = Physics.Raycast(rearAnchor, -up, out RaycastHit rear, maxDist, groundMask, QueryTriggerInteraction.Ignore);
            bool frontHit = Physics.Raycast(frontAnchor, -up, out RaycastHit front, maxDist, groundMask, QueryTriggerInteraction.Ignore);
            RearGrounded = rearHit;

            float rearComp = 0f, frontComp = 0f;
            if (rearHit)
            {
                rearComp = Mathf.Clamp(suspensionRest - (rear.distance - wheelRadius), 0f, suspensionTravel);
                ApplySpring(rear.point, up, rearComp, dt);
                rearWheelY = axleHeight - (rear.distance - wheelRadius);
            }
            else rearWheelY = axleHeight - suspensionRest;

            if (frontHit)
            {
                frontComp = Mathf.Clamp(suspensionRest - (front.distance - wheelRadius), 0f, suspensionTravel);
                ApplySpring(front.point, up, frontComp, dt);
                frontWheelY = axleHeight - (front.distance - wheelRadius);
            }
            else frontWheelY = axleHeight - suspensionRest;

            bool grounded = rearHit || frontHit;

            // --- Drive / brake / reverse ---
            if (rearHit && EngineRunning)
            {
                float derate = BikeMath.EngineDerate(damage);
                if (throttle > 0.01f && forwardSpeed < BikeMath.ToMs(maxSpeedKmh))
                {
                    float force = throttle * engineForce * derate;
                    rb.AddForceAtPosition(fwd * force, rear.point, ForceMode.Force);
                }
            }

            if (brake > 0.01f && grounded)
            {
                if (forwardSpeed > 0.5f)
                {
                    // Clamp so braking never pushes the bike backwards in one step.
                    float maxStop = rb.mass * forwardSpeed / dt;
                    float force = Mathf.Min(brake * brakeForce, maxStop);
                    Vector3 dir = HorizontalVelocity.normalized;
                    if (rearHit) rb.AddForceAtPosition(-dir * force * 0.6f, rear.point, ForceMode.Force);
                    if (frontHit) rb.AddForceAtPosition(-dir * force * 0.4f, front.point, ForceMode.Force);
                }
                else if (EngineRunning && forwardSpeed > -BikeMath.ToMs(maxReverseKmh))
                {
                    if (rearHit) rb.AddForceAtPosition(-fwd * reverseForce * brake, rear.point, ForceMode.Force);
                }
            }

            // --- Drag & rolling resistance ---
            if (speedMs > 0.05f)
            {
                Vector3 dir = HorizontalVelocity.normalized;
                rb.AddForce(-dir * BikeMath.DragForce(speedMs, dragCoefficient), ForceMode.Force);
                if (grounded) rb.AddForce(-dir * rollingResistance, ForceMode.Force);
            }

            // --- Lateral grip (keeps the bike tracking where it points) ---
            if (rearHit) ApplyGrip(rear.point, up, fwd);
            if (frontHit) ApplyGrip(front.point, up, fwd);

            // --- Steering yaw ---
            float steerFactor = BikeMath.SteerFactor(speedMs);
            float yawSign = forwardSpeed < -0.3f ? -1f : 1f;
            rb.AddTorque(up * (steerSmooth * maxYawTorque * steerFactor * yawSign), ForceMode.Force);

            // --- Balance: lean into turns, self-right otherwise ---
            float lean = Mathf.Asin(Mathf.Clamp(Vector3.Dot(Vector3.up, transform.right), -1f, 1f));
            float leanRate = Vector3.Dot(rb.angularVelocity, fwd);
            float targetLean = -steerSmooth * steerFactor * 0.22f;
            float balanceTorque = (targetLean - lean) * uprightStrength - leanRate * uprightDamping;
            if (!grounded) balanceTorque *= 0.3f;
            rb.AddTorque(fwd * balanceTorque, ForceMode.Force);

            // --- Parking stability when nobody is riding ---
            if (!IsMounted && grounded && speedMs < 0.4f)
            {
                rb.velocity *= 0.8f;
                rb.angularVelocity *= 0.8f;
            }

            // --- Fuel ---
            if (IsMounted && (throttle > 0.01f || speedMs > 0.5f))
            {
                fuelLiters = Mathf.Max(0f, fuelLiters - BikeMath.FuelBurnRate(throttle, speedMs) * dt);
            }

            UpdateVisuals(forwardSpeed, steerFactor, dt);
        }

        void ApplySpring(Vector3 contact, Vector3 up, float compression, float dt)
        {
            float velocityAlongUp = Vector3.Dot(rb.GetPointVelocity(contact), up);
            float force = springStrength * compression - springDamper * velocityAlongUp;
            if (force > 0f) rb.AddForceAtPosition(up * force, contact, ForceMode.Force);
        }

        void ApplyGrip(Vector3 contact, Vector3 up, Vector3 fwd)
        {
            Vector3 pointVel = rb.GetPointVelocity(contact);
            Vector3 lateral = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(pointVel, up), fwd);
            Vector3 force = -lateral * gripFactor * (rb.mass * 0.5f);
            force = Vector3.ClampMagnitude(force, maxGripForce);
            rb.AddForceAtPosition(force, contact, ForceMode.Force);
        }

        void UpdateVisuals(float forwardSpeed, float steerFactor, float dt)
        {
            spinAngle += forwardSpeed / wheelRadius * Mathf.Rad2Deg * dt;
            spinAngle = Mathf.Repeat(spinAngle, 360f);

            if (rearWheelVisual != null)
            {
                rearWheelVisual.localPosition = new Vector3(0f, rearWheelY, -wheelBase * 0.5f);
                rearWheelVisual.localRotation = Quaternion.Euler(spinAngle, 0f, 0f);
            }
            if (frontWheelVisual != null)
            {
                frontWheelVisual.localPosition = new Vector3(0f, frontWheelY, 0f);
                frontWheelVisual.localRotation = Quaternion.Euler(spinAngle, 0f, 0f);
            }
            if (frontForkVisual != null)
                frontForkVisual.localRotation = Quaternion.Euler(0f, steerSmooth * forkSteerDegrees, 0f);
            if (leanRoot != null)
                leanRoot.localRotation = Quaternion.Euler(0f, 0f, -steerSmooth * steerFactor * visualLeanDegrees);
        }

        void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            float added = BikeMath.CollisionDamage(impact);
            if (added > 0f)
            {
                damage = BikeMath.ClampDamage(damage + added);
                OnDamaged?.Invoke(impact);
            }
        }
    }
}
