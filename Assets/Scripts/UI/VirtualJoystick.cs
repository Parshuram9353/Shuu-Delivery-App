using UnityEngine;
using UnityEngine.EventSystems;
using FoodDelivery.Core;

namespace FoodDelivery.UI
{
    /// <summary>
    /// On-screen stick. Drag inside the base: up accelerates, down brakes,
    /// left and right steer. Arrow labels around the base are visual only.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float handleRange = 100f;
        public float deadZone = 0.12f;

        int activePointer = int.MinValue;
        bool held;
        int seenGeneration;

        void Awake() => seenGeneration = GameInput.ResetGeneration;

        void Update()
        {
            if (seenGeneration != GameInput.ResetGeneration)
            {
                seenGeneration = GameInput.ResetGeneration;
                Release();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (held) return;
            held = true;
            activePointer = eventData.pointerId;
            Apply(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!held || eventData.pointerId != activePointer) return;
            Apply(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            Release();
        }

        void OnDisable() => Release();

        void Apply(PointerEventData eventData)
        {
            var area = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Vector2 clamped = Vector2.ClampMagnitude(local, handleRange);
            if (knob != null) knob.anchoredPosition = clamped;

            Vector2 n = clamped / Mathf.Max(1f, handleRange);
            if (n.magnitude < deadZone) n = Vector2.zero;

            GameInput.TouchSteer = Mathf.Clamp(n.x, -1f, 1f);
            GameInput.TouchThrottleAnalog = Mathf.Clamp01(n.y);
            GameInput.TouchBrakeAnalog = Mathf.Clamp01(-n.y);
        }

        void Release()
        {
            if (!held && knob != null && knob.anchoredPosition == Vector2.zero) return;
            held = false;
            activePointer = int.MinValue;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            GameInput.TouchSteer = 0f;
            GameInput.TouchThrottleAnalog = 0f;
            GameInput.TouchBrakeAnalog = 0f;
        }
    }
}
