using UnityEngine;

namespace FoodDelivery.Player
{
    /// <summary>
    /// Procedural rider animation (no Animator/clip assets needed). Joint transforms
    /// are created by the model builder; limbs hang along -Y from each joint.
    /// Poses are blended with Slerp so mounting/dismounting transitions are smooth.
    /// </summary>
    public class RiderAnimator : MonoBehaviour
    {
        public enum PoseState { Idle, Walk, Ride }

        [Header("Joints (wired by model builder)")]
        public Transform hips;
        public Transform torso;
        public Transform neck;
        public Transform shoulderL, shoulderR;
        public Transform elbowL, elbowR;
        public Transform hipL, hipR;
        public Transform kneeL, kneeR;

        public float blendSpeed = 10f;
        public float walkCycleFrequency = 1.6f;

        public PoseState State { get; private set; } = PoseState.Idle;
        public float MoveSpeed { get; set; }
        public float Steer { get; set; }
        public float SpeedNorm { get; set; }

        float phase;
        float hipsBaseY;
        bool initialized;

        public void SetState(PoseState state) => State = state;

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

            // Walk cycle phase advances with actual movement speed.
            phase += MoveSpeed * walkCycleFrequency * dt * 2f * Mathf.PI;
            float swing = Mathf.Sin(phase);
            float swingOpp = Mathf.Sin(phase + Mathf.PI);

            switch (State)
            {
                case PoseState.Idle:
                    ApplyIdle(blend, dt);
                    break;
                case PoseState.Walk:
                    ApplyWalk(blend, swing, swingOpp);
                    break;
                case PoseState.Ride:
                    ApplyRide(blend);
                    break;
            }
        }

        void ApplyIdle(float blend, float dt)
        {
            float breathe = Mathf.Sin(Time.time * 2f) * 1.5f;
            BlendJoint(torso, Quaternion.Euler(breathe, 0f, 0f), blend);
            BlendJoint(neck, Quaternion.identity, blend);
            BlendJoint(shoulderL, Quaternion.Euler(0f, 0f, 4f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(0f, 0f, -4f), blend);
            BlendJoint(elbowL, Quaternion.Euler(-8f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(-8f, 0f, 0f), blend);
            BlendJoint(hipL, Quaternion.identity, blend);
            BlendJoint(hipR, Quaternion.identity, blend);
            BlendJoint(kneeL, Quaternion.identity, blend);
            BlendJoint(kneeR, Quaternion.identity, blend);
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY, 0f), blend);
        }

        void ApplyWalk(float blend, float swing, float swingOpp)
        {
            float amp = Mathf.Clamp01(MoveSpeed / 2.4f);
            BlendJoint(hipL, Quaternion.Euler(swing * 32f * amp, 0f, 0f), blend);
            BlendJoint(hipR, Quaternion.Euler(swingOpp * 32f * amp, 0f, 0f), blend);
            BlendJoint(kneeL, Quaternion.Euler(Mathf.Max(0f, -swing) * 48f * amp, 0f, 0f), blend);
            BlendJoint(kneeR, Quaternion.Euler(Mathf.Max(0f, -swingOpp) * 48f * amp, 0f, 0f), blend);
            BlendJoint(shoulderL, Quaternion.Euler(swingOpp * 24f * amp, 0f, 3f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(swing * 24f * amp, 0f, -3f), blend);
            BlendJoint(elbowL, Quaternion.Euler(-18f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(-18f, 0f, 0f), blend);
            BlendJoint(torso, Quaternion.Euler(4f * amp, swing * 3f * amp, 0f), blend);
            BlendJoint(neck, Quaternion.Euler(-3f * amp, 0f, 0f), blend);
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.045f * amp;
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY + bob, 0f), blend);
        }

        void ApplyRide(float blend)
        {
            // Thighs forward to the floorboard, shins down, arms to the handlebar.
            BlendJoint(hipL, Quaternion.Euler(-82f, 0f, -6f), blend);
            BlendJoint(hipR, Quaternion.Euler(-82f, 0f, 6f), blend);
            BlendJoint(kneeL, Quaternion.Euler(82f, 0f, 0f), blend);
            BlendJoint(kneeR, Quaternion.Euler(82f, 0f, 0f), blend);
            BlendJoint(shoulderL, Quaternion.Euler(-52f, 0f, 8f), blend);
            BlendJoint(shoulderR, Quaternion.Euler(-52f, 0f, -8f), blend);
            BlendJoint(elbowL, Quaternion.Euler(-22f, 0f, 0f), blend);
            BlendJoint(elbowR, Quaternion.Euler(-22f, 0f, 0f), blend);
            float lean = 10f + SpeedNorm * 8f;
            BlendJoint(torso, Quaternion.Euler(lean, Steer * 6f, -Steer * 8f), blend);
            BlendJoint(neck, Quaternion.Euler(-lean * 0.6f, 0f, 0f), blend);
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY, 0f), blend);
        }

        static void BlendJoint(Transform joint, Quaternion target, float blend)
        {
            if (joint == null) return;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, target, blend);
        }
    }
}
