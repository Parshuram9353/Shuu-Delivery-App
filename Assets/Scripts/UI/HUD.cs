using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.Core;
using FoodDelivery.Vehicle;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Gameplay HUD: speedometer, fuel gauge, damage bar, context hints and the
    /// dynamic RIDE / GET OFF button label. All values are live - nothing is faked.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public MotorcycleController bike;
        public Text speedText;
        public Text hintText;
        public Text districtText;
        public Text interactLabel;
        public Image fuelFill;
        public Image damageFill;
        public GameObject fuelWarning;
        public GameObject joystickRoot;
        public GameObject drivingArrowsRoot;
        public GameObject jumpButtonRoot;

        GameManager gm;

        void Start()
        {
            gm = GameManager.Instance;
            if (districtText != null && gm != null) districtText.text = gm.districtName;
            EnsureControlGroups();
        }

        void EnsureControlGroups()
        {
            if (joystickRoot == null)
            {
                var joy = GetComponentInChildren<VirtualJoystick>(true);
                if (joy != null) joystickRoot = joy.gameObject;
            }

            if (drivingArrowsRoot == null && joystickRoot != null)
            {
                var existing = joystickRoot.transform.parent.Find("DrivingArrows");
                if (existing != null)
                {
                    drivingArrowsRoot = existing.gameObject;
                }
                else
                {
                    drivingArrowsRoot = BuildDrivingArrowsRuntime(joystickRoot.transform.parent);
                }
            }

            if (jumpButtonRoot == null && joystickRoot != null)
            {
                var existingJump = joystickRoot.transform.parent.Find("JumpButton");
                if (existingJump != null)
                {
                    jumpButtonRoot = existingJump.gameObject;
                }
                else
                {
                    jumpButtonRoot = BuildJumpButtonRuntime(joystickRoot.transform.parent);
                }
            }
        }

        static GameObject BuildDrivingArrowsRuntime(Transform parent)
        {
            var container = new GameObject("DrivingArrows", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Vector2 size = new Vector2(126f, 126f);
            CreateArrowButton(container.transform, "ArrowUpBtn", "\u2191", Vector2.zero, new Vector2(150f, 295f), size, PressableButton.Channel.Throttle, font, 64);
            CreateArrowButton(container.transform, "ArrowDownBtn", "\u2193", Vector2.zero, new Vector2(150f, 145f), size, PressableButton.Channel.Brake, font, 64);
            CreateArrowButton(container.transform, "ArrowLeftBtn", "\u2190", new Vector2(1f, 0f), new Vector2(-265f, 175f), size, PressableButton.Channel.SteerLeft, font, 64);
            CreateArrowButton(container.transform, "ArrowRightBtn", "\u2192", new Vector2(1f, 0f), new Vector2(-115f, 175f), size, PressableButton.Channel.SteerRight, font, 64);
            return container;
        }

        static GameObject BuildJumpButtonRuntime(Transform parent)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("JumpButton", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-145f, 185f);
            rt.sizeDelta = new Vector2(160f, 110f);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.11f, 0.16f, 0.62f);
            img.sprite = UIFactory.RoundedSprite;
            img.type = Image.Type.Sliced;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.22f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var btn = go.AddComponent<PressableButton>();
            btn.channel = PressableButton.Channel.Jump;

            var labelGo = new GameObject("JumpButtonLabel", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            UIFactory.Stretch(labelGo.GetComponent<RectTransform>(), 0f, 0f);
            var t = labelGo.AddComponent<Text>();
            t.font = font;
            t.text = "JUMP";
            t.fontSize = 32;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return go;
        }

        static void CreateArrowButton(Transform parent, string name, string glyph, Vector2 anchor, Vector2 pos, Vector2 size,
            PressableButton.Channel channel, Font font, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.11f, 0.16f, 0.62f);
            img.sprite = UIFactory.RoundedSprite;
            img.type = Image.Type.Sliced;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.22f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var btn = go.AddComponent<PressableButton>();
            btn.channel = channel;

            var labelGo = new GameObject(name + "Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            var t = labelGo.AddComponent<Text>();
            t.font = font;
            t.text = glyph;
            t.fontSize = fontSize;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
        }

        void Update()
        {
            if (bike == null || gm == null) return;

            if (speedText != null) speedText.text = Mathf.RoundToInt(bike.SpeedKmh).ToString();

            if (fuelFill != null)
            {
                float f = bike.fuelLiters / Mathf.Max(0.01f, bike.fuelCapacity);
                fuelFill.fillAmount = f;
                fuelFill.color = f > 0.5f ? new Color(0.3f, 0.85f, 0.4f)
                    : f > 0.25f ? new Color(0.95f, 0.8f, 0.25f)
                    : new Color(0.9f, 0.3f, 0.25f);
                if (fuelWarning != null) fuelWarning.SetActive(f <= 0.15f);
            }

            if (damageFill != null)
            {
                damageFill.fillAmount = bike.damage / 100f;
                damageFill.color = new Color(0.9f, 0.45f, 0.2f);
            }

            if (interactLabel != null)
            {
                string action = FoodDelivery.Missions.MissionManager.Instance != null
                    ? FoodDelivery.Missions.MissionManager.Instance.ActionLabel : null;
                if (!string.IsNullOrEmpty(action)) interactLabel.text = action;
                else interactLabel.text = gm.IsRiding ? "GET OFF" : "RIDE";
            }

            bool riding = gm.IsRiding;
            if (joystickRoot != null && joystickRoot.activeSelf == riding)
                joystickRoot.SetActive(!riding);
            if (drivingArrowsRoot != null && drivingArrowsRoot.activeSelf != riding)
                drivingArrowsRoot.SetActive(riding);
            if (jumpButtonRoot != null && jumpButtonRoot.activeSelf == riding)
                jumpButtonRoot.SetActive(!riding);

            if (hintText != null)
            {
                string hint = gm.ZoneHint;
                if (string.IsNullOrEmpty(hint))
                {
                    if (gm.IsOnFoot)
                    {
                        float dist = Vector3.Distance(gm.riderRoot.position, bike.transform.position);
                        hint = dist <= gm.MountRange ? "Press E or RIDE to get on the scooter" : "Joystick walks. Drag the right side of the screen to look around";
                    }
                    else if (bike.fuelLiters <= 0f)
                    {
                        hint = "Out of fuel! Push or respawn, then refuel at Fuel Point";
                    }
                    else
                    {
                        hint = "Arrow keys drive. Drag the right side of the screen to look around";
                    }
                }
                hintText.text = hint;
            }
        }
    }
}
