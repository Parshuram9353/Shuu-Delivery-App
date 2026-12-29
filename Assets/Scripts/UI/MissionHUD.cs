using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.Core;
using FoodDelivery.Missions;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Mission/economy HUD built at runtime: money-XP-level bar with XP progress,
    /// current order card with live timer progress bar, and the animated delivery
    /// completion card.
    /// </summary>
    public class MissionHUD : MonoBehaviour
    {
        static MissionHUD instance;

        Canvas canvas;
        Text moneyText, levelText, stepText, orderText, timerText;
        Image xpFill, timerFill;
        GameObject missionPanel, completionOverlay;
        RectTransform completionBox;
        Text cTitle, cTimeText, cRewardText, cRatingText, cBalanceText, cXpText, cStarsText;
        float popTimer = -1f;

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
        }

        void Start()
        {
            canvas = UIFactory.Canvas("MissionCanvas", 9);
            var root = UIFactory.SafeRoot(canvas.transform).transform;

            // ---- Money / level / XP bar (top-right, left of pause) ----
            var economyPanel = UIFactory.Panel("EconomyBar", root, UIFactory.PanelDark,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-145f, -25f), new Vector2(460f, 76f));
            moneyText = UIFactory.PlaceLabel("MoneyText", economyPanel.transform, "Rs 0", 30, new Color(0.4f, 0.95f, 0.55f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(180f, 36f), TextAnchor.MiddleLeft);
            levelText = UIFactory.PlaceLabel("LevelText", economyPanel.transform, "LV 1", 26, UIFactory.Gold,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -10f), new Vector2(210f, 36f), TextAnchor.MiddleRight);
            xpFill = UIFactory.ProgressBar("XpBar", economyPanel.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(424f, 10f), UIFactory.Gold);

            // ---- Mission panel (top-centre under the hint) ----
            missionPanel = UIFactory.Panel("MissionPanel", root, UIFactory.PanelDark,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(760f, 118f));
            stepText = UIFactory.PlaceLabel("StepText", missionPanel.transform, "", 26, new Color(1f, 0.86f, 0.42f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(720f, 32f));
            orderText = UIFactory.PlaceLabel("OrderText", missionPanel.transform, "", 24, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(720f, 30f));
            timerText = UIFactory.PlaceLabel("TimerText", missionPanel.transform, "", 28, new Color(1f, 0.45f, 0.35f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 12f), new Vector2(130f, 30f), TextAnchor.MiddleRight);
            timerFill = UIFactory.ProgressBar("TimerBar", missionPanel.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(580f, 14f), new Color(0.35f, 0.9f, 0.45f));

            // ---- Completion screen ----
            completionOverlay = UIFactory.FullOverlay(root.transform, new Color(0f, 0f, 0f, 0.74f));
            completionOverlay.SetActive(false);
            var box = UIFactory.Panel("CompletionBox", completionOverlay.transform, UIFactory.CardDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 600f));
            completionBox = box.GetComponent<RectTransform>();
            cTitle = UIFactory.PlaceLabel("CTitle", box.transform, "DELIVERED!", 54, new Color(0.4f, 0.95f, 0.55f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(580f, 66f));
            cStarsText = UIFactory.PlaceLabel("CStars", box.transform, "*****", 40, UIFactory.Gold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(580f, 46f));
            cTimeText = CompletionLine(box.transform, -155f, "Time");
            cRewardText = CompletionLine(box.transform, -212f, "Reward");
            cRatingText = CompletionLine(box.transform, -269f, "Rating");
            cXpText = CompletionLine(box.transform, -326f, "XP");
            cBalanceText = CompletionLine(box.transform, -383f, "Balance");
            UIFactory.ButtonOf("ContinueButton", box.transform, "CONTINUE",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -475f), new Vector2(420f, 84f),
                () => { if (MissionManager.Instance != null) MissionManager.Instance.Continue(); }, UIFactory.AccentAlt, 32);
        }

        static Text CompletionLine(Transform parent, float y, string label)
        {
            return UIFactory.PlaceLabel("C_" + label, parent, label + ":", 28, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(560f, 40f));
        }

        void Update()
        {
            if (popTimer >= 0f && completionBox != null)
            {
                popTimer += Time.unscaledDeltaTime * 5f;
                float s = Mathf.SmoothStep(0.84f, 1f, Mathf.Clamp01(popTimer));
                completionBox.localScale = Vector3.one * s;
                if (popTimer >= 1f) popTimer = -1f;
            }

            var economy = EconomyManager.Instance;
            var missions = MissionManager.Instance;

            if (economy != null)
            {
                moneyText.text = "Rs " + economy.Money;
                levelText.text = "LV " + economy.Level + "  (" + economy.AverageRating.ToString("F1") + "*)";
                if (xpFill != null && economy.State != null)
                {
                    float next = Mathf.Max(1f, EconomyManager.XpForNextLevel(economy.Level));
                    xpFill.fillAmount = Mathf.Clamp01(economy.State.xp / next);
                }
            }

            if (missions != null)
            {
                switch (missions.CurrentStep)
                {
                    case MissionManager.Step.Idle:
                        missionPanel.SetActive(false);
                        break;
                    case MissionManager.Step.ToRestaurant:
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
                if (missions.CurrentStep != MissionManager.Step.Idle)
                {
                    int left = Mathf.CeilToInt(missions.SecondsLeft);
                    timerText.text = left / 60 + ":" + (left % 60).ToString("00");
                    float ratio = missions.SecondsLimit > 0.1f ? Mathf.Clamp01(missions.SecondsLeft / missions.SecondsLimit) : 0f;
                    Color timerCol = ratio > 0.45f ? new Color(0.35f, 0.9f, 0.45f)
                        : ratio > 0.22f ? new Color(0.98f, 0.78f, 0.22f)
                        : new Color(1f, 0.28f, 0.24f);
                    timerText.color = timerCol;
                    if (timerFill != null)
                    {
                        timerFill.fillAmount = ratio;
                        timerFill.color = timerCol;
                    }
                }
            }
        }

        public static void Refresh(MissionManager missions) { }

        public static void ShowCompletion(MissionManager missions, float rating, int xp, EconomyManager economy)
        {
            if (instance == null) return;
            instance.completionOverlay.SetActive(true);
            instance.popTimer = 0f;
            if (instance.completionBox != null) instance.completionBox.localScale = Vector3.one * 0.84f;

            int stars = Mathf.Clamp(Mathf.RoundToInt(rating), 1, 5);
            instance.cStarsText.text = new string('\u2605', stars) + new string('\u2606', 5 - stars);
            instance.cTitle.text = "DELIVERED!";
            instance.cTimeText.text = "Time left: " + Mathf.CeilToInt(missions.SecondsLeft) + "s";
            instance.cRewardText.text = "Reward: Rs " + missions.RewardFinal + "  (base Rs " + missions.RewardBase + ")";
            instance.cRatingText.text = "Rating: " + rating.ToString("F1") + " / 5.0";
            instance.cXpText.text = "XP earned: +" + xp;
            instance.cBalanceText.text = "Balance: Rs " + (economy != null ? economy.Money : 0);
            if (economy != null) economy.Save();
        }

        public static void HideCompletion()
        {
            if (instance != null) instance.completionOverlay.SetActive(false);
        }
    }
}
