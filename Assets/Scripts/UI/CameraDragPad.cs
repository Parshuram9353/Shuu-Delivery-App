using UnityEngine;
using UnityEngine.EventSystems;
using FoodDelivery.Core;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Drag anywhere on this pad to orbit the third-person camera.
    /// Sits on the right side of the screen, behind the pause button.
    /// </summary>
    public class CameraDragPad : MonoBehaviour, IDragHandler
    {
        public float yawPerPixel = 0.22f;
        public float pitchPerPixel = 0.14f;

        public void OnDrag(PointerEventData eventData)
        {
            var cam = CameraController.Active;
            if (cam == null || Time.timeScale <= 0f) return;

            float scale = 1f;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) scale = Mathf.Max(0.01f, canvas.scaleFactor);

            cam.AddLook(eventData.delta.x / scale * yawPerPixel, -eventData.delta.y / scale * pitchPerPixel);
        }
    }
}
