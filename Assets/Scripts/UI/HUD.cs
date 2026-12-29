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

        GameManager gm;

        void Start()
        {
            gm = GameManager.Instance;
            if (districtText != null && gm != null) districtText.text = gm.districtName;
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

            if (hintText != null)
            {
                string hint = gm.ZoneHint;
                if (string.IsNullOrEmpty(hint))
                {
                    if (gm.IsOnFoot)
                    {
                        float dist = Vector3.Distance(gm.riderRoot.position, bike.transform.position);
                        hint = dist <= gm.MountRange ? "Press E or RIDE to get on the scooter" : "Joystick: up walks, left and right turn";
                    }
                    else if (bike.fuelLiters <= 0f)
                    {
                        hint = "Out of fuel! Push or respawn, then refuel at Fuel Point";
                    }
                    else
                    {
                        hint = "Joystick drives. Drag the right side of the screen to look around";
                    }
                }
                hintText.text = hint;
            }
        }
    }
}
