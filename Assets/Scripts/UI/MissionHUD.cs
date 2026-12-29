using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.Core;
using FoodDelivery.Missions;
using FoodDelivery.Vehicle;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Mission/economy HUD built at runtime: money-XP-level bar, current order
    /// panel with live timer, and the delivery completion screen. Also feeds the
    /// interact button label via MissionManager.ActionLabel.
    /// </summary>
    public class MissionHUD : MonoBehaviour
    {
        static MissionHUD instance;

        Canvas canvas;
        Text moneyText, levelText, stepText, orderText, timerText;
        GameObject missionPanel, completionOverlay;
        Text cTitle, cTimeText, cRewardText, cRatingText, cBalanceText, cXpText;

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
        }

        void Start()
        {
            canvas = UIFactory.Canvas("MissionCanvas", 9);
            var root = UIFactory.SafeRoot(canvas.transform).transform;

            // ---- Money / level bar (top-right, left of pause) ----
            var economyPanel = UIFactory.Panel("EconomyBar", root, UIFactory.PanelDark,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-260f, -25f), new Vector2(420f, 60f));
            moneyText = UIFactory.PlaceLabel("MoneyText", economyPanel.transform, "Rs 0", 30, new Color(0.4f, 0.95f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(150f, 40f), TextAnchor.MiddleLeft);
            levelText = UIFactory.PlaceLabel("LevelText", economyPanel.transform, "LV 1", 28, new Color(1f, 0.9f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(150f, 40f), TextAnchor.MiddleRight);

            // ---- Mission panel (top-centre under the hint) ----
            missionPanel = UIFactory.Panel("MissionPanel", root, UIFactory.PanelDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(760f, 100f));
            stepText = UIFactory.PlaceLabel("StepText", missionPanel.transform, "", 26, new Color(1f, 0.85f, 0.4f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(720f, 34f));
            orderText = UIFactory.PlaceLabel("OrderText", missionPanel.transform, "", 24, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(720f, 30f));
            timerText = UIFactory.PlaceLabel("TimerText", missionPanel.transform, "", 30, new Color(1f, 0.4f, 0.35f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(720f, 34f));

            // ---- Completion screen ----
            completionOverlay = UIFactory.FullOverlay(root.transform, new Color(0f, 0f, 0f, 0.72f));
            completionOverlay.SetActive(false);
            var box = UIFactory.Panel("CompletionBox", completionOverlay.transform, new Color(0.1f, 0.12f, 0.17f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 560f));
            cTitle = UIFactory.PlaceLabel("CTitle", box.transform, "DELIVERED!", 56, new Color(0.4f, 0.95f, 0.5f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 70f));
            cTimeText = CompletionLine(box.transform, -130f, "Time");
            cRewardText = CompletionLine(box.transform, -190f, "Reward");
            cRatingText = CompletionLine(box.transform, -250f, "Rating");
            cXpText = CompletionLine(box.transform, -310f, "XP");
            cBalanceText = CompletionLine(box.transform, -370f, "Balance");
            UIFactory.ButtonOf("ContinueButton", box.transform, "CONTINUE",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(420f, 84f),
                () => { if (MissionManager.Instance != null) MissionManager.Instance.Continue(); });
        }

        static Text CompletionLine(Transform parent, float y, string label)
        {
            var t = UIFactory.PlaceLabel("C_" + label, parent, label + ":", 28, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(560f, 40f));
            return t;
        }

        void Update()
        {
            var economy = EconomyManager.Instance;
            var missions = MissionManager.Instance;

            if (economy != null)
            {
                moneyText.text = "Rs " + economy.Money;
                levelText.text = "LV " + economy.Level + "  (" + economy.AverageRating.ToString("F1") + "*)";
            }

            if (missions != null)
            {
                switch (missions.CurrentStep)
                {
                    case FoodDelivery.Missions.MissionManager.Step.Idle:
                        missionPanel.SetActive(false);
                        break;
                    case FoodDelivery.Missions.MissionManager.Step.ToRestaurant:
                        missionPanel.SetActive(true);
                        stepText.text = "PICK UP at " + missions.RestaurantName;
                        orderText.text = missions.FoodName + "   -   Rs " + missions.RewardBase;
                        break;
                    default:
                        missionPanel.SetActive(true);
                        stepText.text = "DELIVER to " + missions.CustomerArea;
                        orderText.text = missions.FoodName + "   -   Rs " + missions.RewardBase;
                        break;
                }
                if (missions.CurrentStep != FoodDelivery.Missions.MissionManager.Step.Idle)
                {
                    int left = Mathf.CeilToInt(missions.SecondsLeft);
                    timerText.text = left / 60 + ":" + (left % 60).ToString("00");
                    timerText.color = missions.SecondsLeft < 30f ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.75f, 0.45f);
                }
            }
        }

        public static void Refresh(MissionManager missions) { }

        public static void ShowCompletion(MissionManager missions, float rating, int xp, EconomyManager economy)
        {
            if (instance == null) return;
            instance.completionOverlay.SetActive(true);
            instance.cTitle.text = "DELIVERED!";
            instance.cTimeText.text = "Time left: " + Mathf.CeilToInt(missions.SecondsLeft) + "s";
            instance.cRewardText.text = "Reward: Rs " + missions.RewardFinal + "  (base Rs " + missions.RewardBase + ")";
            instance.cRatingText.text = "Rating: " + rating.ToString("F1") + " stars";
            instance.cXpText.text = "XP earned: " + xp;
            instance.cBalanceText.text = "Balance: Rs " + (economy != null ? economy.Money : 0);
            if (economy != null) economy.Save();
        }

        public static void HideCompletion()
        {
            if (instance != null) instance.completionOverlay.SetActive(false);
        }
    }
}
