using UnityEngine;

namespace FoodDelivery.Player
{
    /// <summary>
    /// Procedural rider animation (no Animator/clip assets needed). Joint transforms
    /// are created by the model builder; limbs hang along -Y from each joint.
    /// Supports Idle, Walk, Run, Ride, natural turning lean/head-look, and
    /// pickup/delivery/celebration gesture overlays.
    /// </summary>
    public class RiderAnimator : MonoBehaviour
    {
        public enum PoseState { Idle, Walk, Run, Jump, Ride }

        [Header("Joints (wired by model builder)")]
        public Transform hips;
        public Transform torso;
        public Transform neck;
        public Transform shoulderL, shoulderR;
        public Transform elbowL, elbowR;
        public Transform hipL, hipR;
        public Transform kneeL, kneeR;

        public float blendSpeed = 12f;
        public float walkCycleFrequency = 1.6f;

        public PoseState State { get; private set; } = PoseState.Idle;
        public float MoveSpeed { get; set; }
        public float Steer { get; set; }
        public float SpeedNorm { get; set; }
        public float TurnRate { get; set; }

        enum Gesture { None, Pickup, Deliver, Celebrate }
        Gesture activeGesture = Gesture.None;
        float gestureTimer;
        float gestureDuration;

        float phase;
        float hipsBaseY;
        bool initialized;

        public void SetState(PoseState state) => State = state;

        public void TriggerPickup() => StartGesture(Gesture.Pickup, 0.55f);
        public void TriggerDeliver() => StartGesture(Gesture.Deliver, 0.65f);
        public void TriggerCelebrate() => StartGesture(Gesture.Celebrate, 0.9f);

        void StartGesture(Gesture g, float duration)
        {
            activeGesture = g;
            gestureDuration = duration;
            gestureTimer = 0f;
        }

        void LateUpdate()
        {
            if (hips == null || torso == null) return;
            if (!initialized)
            {
                hipsBaseY = hips.localPosition.y;
                initialized = true;
            }

            float dt = Time.deltaTime;
            float blend = 1f - Mathf.Exp(-blendSpeed * dt);

            float cycleMult = State == PoseState.Run ? 1.35f : 1f;
            phase += MoveSpeed * walkCycleFrequency * cycleMult * dt * 2f * Mathf.PI;
            float swing = Mathf.Sin(phase);
            float swingOpp = Mathf.Sin(phase + Mathf.PI);

            switch (State)
            {
                case PoseState.Idle:
                    ApplyIdle(blend);
                    break;
                case PoseState.Walk:
                    ApplyLocomotion(blend, swing, swingOpp, false);
                    break;
                case PoseState.Run:
                    ApplyLocomotion(blend, swing, swingOpp, true);
                    break;
                case PoseState.Jump:
                    ApplyJump(blend);
                    break;
                case PoseState.Ride:
                    ApplyRide(blend);
                    break;
            }

            ApplyGestureOverlay(dt, blend);
        }

        void ApplyIdle(float blend)
        {
            float breathe = Mathf.Sin(Time.time * 2.1f) * 1.6f;
            float weightShift = Mathf.Sin(Time.time * 0.9f) * 1.8f;
            BlendJoint(torso, Quaternion.Euler(breathe, weightShift, 0f), blend);
            BlendJoint(neck, Quaternion.Euler(-breathe * 0.5f, Mathf.Clamp(TurnRate * 14f, -20f, 20f), 0f), blend);
            BlendJoint(shoulderL, Quaternion.Euler(0f, 0f, 5f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(0f, 0f, -5f), blend);
            BlendJoint(elbowL, Quaternion.Euler(-10f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(-10f, 0f, 0f), blend);
            BlendJoint(hipL, Quaternion.identity, blend);
            BlendJoint(hipR, Quaternion.identity, blend);
            BlendJoint(kneeL, Quaternion.identity, blend);
            BlendJoint(kneeR, Quaternion.identity, blend);
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY, 0f), blend);
        }

        void ApplyLocomotion(float blend, float swing, float swingOpp, bool running)
        {
            float norm = running ? Mathf.Clamp01(MoveSpeed / 5.2f) : Mathf.Clamp01(MoveSpeed / 2.6f);
            float legAngle = running ? 46f : 32f;
            float kneeAngle = running ? 72f : 48f;
            float armAngle = running ? 42f : 24f;
            float forwardLean = running ? 13f : 4.5f;
            float turnLean = Mathf.Clamp(-TurnRate * 10f, -12f, 12f);
            float headLook = Mathf.Clamp(TurnRate * 16f, -22f, 22f);

            BlendJoint(hipL, Quaternion.Euler(swing * legAngle * norm, 0f, 0f), blend);
            BlendJoint(hipR, Quaternion.Euler(swingOpp * legAngle * norm, 0f, 0f), blend);
            BlendJoint(kneeL, Quaternion.Euler(Mathf.Max(0f, -swing) * kneeAngle * norm, 0f, 0f), blend);
            BlendJoint(kneeR, Quaternion.Euler(Mathf.Max(0f, -swingOpp) * kneeAngle * norm, 0f, 0f), blend);
            BlendJoint(shoulderL, Quaternion.Euler(swingOpp * armAngle * norm, 0f, 4f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(swing * armAngle * norm, 0f, -4f), blend);
            BlendJoint(elbowL, Quaternion.Euler(running ? -55f : -20f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(running ? -55f : -20f, 0f, 0f), blend);
            BlendJoint(torso, Quaternion.Euler(forwardLean * norm, swing * (running ? 6f : 3f) * norm, turnLean), blend);
            BlendJoint(neck, Quaternion.Euler(-forwardLean * 0.55f * norm, headLook, 0f), blend);

            float bob = Mathf.Abs(Mathf.Sin(phase)) * (running ? 0.075f : 0.045f) * norm;
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY + bob, 0f), blend);
        }

        void ApplyJump(float blend)
        {
            BlendJoint(hipL, Quaternion.Euler(-38f, 0f, 4f), blend);
            BlendJoint(hipR, Quaternion.Euler(-18f, 0f, -4f), blend);
            BlendJoint(kneeL, Quaternion.Euler(58f, 0f, 0f), blend);
            BlendJoint(kneeR, Quaternion.Euler(36f, 0f, 0f), blend);
            BlendJoint(shoulderL, Quaternion.Euler(-34f, 0f, 16f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(-34f, 0f, -16f), blend);
            BlendJoint(elbowL, Quaternion.Euler(-46f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(-46f, 0f, 0f), blend);
            BlendJoint(torso, Quaternion.Euler(10f, 0f, Mathf.Clamp(-TurnRate * 8f, -10f, 10f)), blend);
            BlendJoint(neck, Quaternion.Euler(-6f, 0f, 0f), blend);
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY + 0.04f, 0f), blend);
        }

        void ApplyRide(float blend)
        {
            BlendJoint(hipL, Quaternion.Euler(-82f, 0f, -6f), blend);
            BlendJoint(hipR, Quaternion.Euler(-82f, 0f, 6f), blend);
            BlendJoint(kneeL, Quaternion.Euler(82f, 0f, 0f), blend);
            BlendJoint(kneeR, Quaternion.Euler(82f, 0f, 0f), blend);
            BlendJoint(shoulderL, Quaternion.Euler(-52f, 0f, 8f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(-52f, 0f, -8f), blend);
            BlendJoint(elbowL, Quaternion.Euler(-22f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(-22f, 0f, 0f), blend);

            float lean = 10f + SpeedNorm * 9f;
            float headYaw = Steer * 18f;
            BlendJoint(torso, Quaternion.Euler(lean, Steer * 7f, -Steer * 10f), blend);
            BlendJoint(neck, Quaternion.Euler(-lean * 0.55f, headYaw, -Steer * 4f), blend);
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY, 0f), blend);
        }

        void ApplyGestureOverlay(float dt, float blend)
        {
            if (activeGesture == Gesture.None) return;
            gestureTimer += dt;
            if (gestureTimer >= gestureDuration)
            {
                activeGesture = Gesture.None;
                return;
            }

            float t = gestureTimer / gestureDuration;
            float pulse = Mathf.Sin(t * Mathf.PI);

            switch (activeGesture)
            {
                case Gesture.Pickup:
                    BlendJoint(shoulderR, Quaternion.Euler(-75f * pulse, 0f, -14f * pulse), blend);
                    BlendJoint(elbowR, Quaternion.Euler(-45f * pulse, 0f, 0f), blend);
                    BlendJoint(torso, Quaternion.Euler(14f * pulse, -10f * pulse, 0f), blend);
                    break;
                case Gesture.Deliver:
                    BlendJoint(shoulderR, Quaternion.Euler(-85f * pulse, 10f * pulse, -8f), blend);
                    BlendJoint(elbowR, Quaternion.Euler(-20f * pulse, 0f, 0f), blend);
                    BlendJoint(torso, Quaternion.Euler(12f * pulse, 8f * pulse, 0f), blend);
                    break;
                case Gesture.Celebrate:
                    BlendJoint(shoulderR, Quaternion.Euler(-140f * pulse, 0f, -20f * pulse), blend);
                    BlendJoint(elbowR, Quaternion.Euler(-25f * pulse, 0f, 0f), blend);
                    BlendJoint(neck, Quaternion.Euler(-12f * pulse, 0f, 0f), blend);
                    break;
            }
        }

        static void BlendJoint(Transform joint, Quaternion target, float blend)
        {
            if (joint == null) return;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, target, blend);
        }
    }
}
