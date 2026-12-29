using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FoodDelivery.Audio;
using FoodDelivery.Core;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Multi-touch on-screen control. Each button instance tracks its own pointer,
    /// so steering + throttle can be held simultaneously with different fingers.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class PressableButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Channel { SteerLeft, SteerRight, Throttle, Brake, Horn, Interact, Pause, Jump }

        public Channel channel;
        public Color normalColor = new Color(1f, 1f, 1f, 0.25f);
        public Color pressedColor = new Color(1f, 1f, 1f, 0.55f);

        Image image;
        bool held;
        int activePointer = int.MinValue;
        int seenGeneration;

        void Awake()
        {
            image = GetComponent<Image>();
            image.color = normalColor;
            seenGeneration = GameInput.ResetGeneration;
        }

        void Update()
        {
            // If input was force-reset (e.g. pause), drop any stuck held state.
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
            image.color = pressedColor;
            SetChannel(true);

            if (channel == Channel.Horn || channel == Channel.Interact || channel == Channel.Pause || channel == Channel.Jump)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = 0.5f;
                src.PlayOneShot(ProceduralAudio.Click);
                Destroy(src, 0.2f);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            Release();
        }

        void OnDisable() => Release();

        void Release()
        {
            if (!held) return;
            held = false;
            activePointer = int.MinValue;
            if (image != null) image.color = normalColor;
            SetChannel(false);
        }

        void SetChannel(bool value)
        {
            switch (channel)
            {
                case Channel.SteerLeft: GameInput.TouchSteerLeft = value; break;
                case Channel.SteerRight: GameInput.TouchSteerRight = value; break;
                case Channel.Throttle: GameInput.TouchThrottle = value; break;
                case Channel.Brake: GameInput.TouchBrake = value; break;
                case Channel.Horn: if (value) GameInput.PressHorn(); break;
                case Channel.Interact: if (value) GameInput.PressInteract(); break;
                case Channel.Pause: if (value) GameInput.PressPause(); break;
                case Channel.Jump: if (value) GameInput.PressJump(); break;
            }
        }
    }
}
