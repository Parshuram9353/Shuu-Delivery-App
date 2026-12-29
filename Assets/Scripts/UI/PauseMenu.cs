using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.Core;
using FoodDelivery.Garage;
using FoodDelivery.World;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Pause panel with Resume / Garage / Settings / Respawn / Quit.
    /// Settings (graphics quality, sound, camera sensitivity) are built at runtime
    /// via UIFactory and persisted to GameState.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public GameObject panel;
        public bool IsPaused { get; private set; }

        GameObject settingsPanel;
        Text qualityLabel, soundLabel, sensLabel, weatherLabel, timeLabel;
        static readonly string[] QualityNames = { "LOW (30 FPS)", "MEDIUM (60 FPS)", "HIGH (60 FPS)", "ULTRA (60 FPS)" };
        static readonly float[] SensValues = { 0.65f, 1.0f, 1.45f };
        static readonly string[] SensNames = { "LOW", "NORMAL", "HIGH" };
        int sensIndex = 1;

        void Start()
        {
            if (panel != null)
            {
                panel.SetActive(false);
                EnsureSettingsButton();
            }
            Time.timeScale = 1f;
        }

        void EnsureSettingsButton()
        {
            var box = panel.transform.Find("PauseBox");
            if (box == null) return;

            var boxRt = box.GetComponent<RectTransform>();
            if (boxRt != null && boxRt.sizeDelta.y < 660f)
                boxRt.sizeDelta = new Vector2(boxRt.sizeDelta.x, 670f);

            // Add Settings button at the bottom of the pause stack without breaking existing buttons.
            if (box.Find("SettingsButton") == null)
            {
                UIFactory.ButtonOf("SettingsButton", box, "SETTINGS",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(360f, 80f),
                    OpenSettings, new Color(0.22f, 0.42f, 0.72f, 1f), 32);
            }
        }

        public void Toggle()
        {
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            GameInput.ResetAll();
            if (panel != null) panel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (panel != null) panel.SetActive(false);
        }

        public void Respawn()
        {
            Resume();
            if (GameManager.Instance != null) GameManager.Instance.Respawn();
        }

        /// <summary>GARAGE button: opens the shop screen without leaving the pause state.</summary>
        public void OpenGarage()
        {
            if (GarageManager.Instance != null)
            {
                Resume();
                GarageManager.Instance.Open();
            }
        }

        public void OpenSettings()
        {
            EnsureSettingsPanel();
            RefreshSettingsLabels();
            settingsPanel.SetActive(true);
        }

        void EnsureSettingsPanel()
        {
            if (settingsPanel != null) return;
            var parent = panel != null ? panel.transform : transform;
            settingsPanel = UIFactory.Panel("SettingsBox", parent, UIFactory.CardDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 700f));

            UIFactory.PlaceLabel("SettingsTitle", settingsPanel.transform, "SETTINGS", 48, UIFactory.Gold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(540f, 64f));

            var qBtn = UIFactory.ButtonOf("QualityBtn", settingsPanel.transform, "Graphics: MEDIUM",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(520f, 76f),
                CycleQuality, new Color(0.18f, 0.24f, 0.34f, 1f), 26);
            qualityLabel = qBtn.GetComponentInChildren<Text>();

            var sBtn = UIFactory.ButtonOf("SoundBtn", settingsPanel.transform, "Sound: ON",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(520f, 76f),
                ToggleSound, new Color(0.18f, 0.24f, 0.34f, 1f), 26);
            soundLabel = sBtn.GetComponentInChildren<Text>();

            var cBtn = UIFactory.ButtonOf("SensBtn", settingsPanel.transform, "Camera Sensitivity: NORMAL",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(520f, 76f),
                CycleSensitivity, new Color(0.18f, 0.24f, 0.34f, 1f), 26);
            sensLabel = cBtn.GetComponentInChildren<Text>();

            var wBtn = UIFactory.ButtonOf("WeatherBtn", settingsPanel.transform, "Weather: SUNNY",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(520f, 76f),
                CycleWeather, new Color(0.18f, 0.24f, 0.34f, 1f), 26);
            weatherLabel = wBtn.GetComponentInChildren<Text>();

            var tBtn = UIFactory.ButtonOf("TimeBtn", settingsPanel.transform, "Time: AFTERNOON",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(520f, 76f),
                CycleTime, new Color(0.18f, 0.24f, 0.34f, 1f), 26);
            timeLabel = tBtn.GetComponentInChildren<Text>();

            UIFactory.ButtonOf("BackSettings", settingsPanel.transform, "BACK",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(360f, 80f),
                () => settingsPanel.SetActive(false), UIFactory.Accent, 32);
        }

        void CycleQuality()
        {
            var eco = EconomyManager.Instance;
            int tier = eco != null && eco.State != null ? (eco.State.qualityTier + 1) % 4 : 1;
            PerformanceManager.ApplyTier(tier);
            if (eco != null && eco.State != null)
            {
                eco.State.qualityTier = tier;
                eco.Save();
            }
            RefreshSettingsLabels();
        }

        void CycleWeather()
        {
            if (WeatherManager.Instance != null) WeatherManager.Instance.CycleWeather();
            RefreshSettingsLabels();
        }

        void CycleTime()
        {
            if (WeatherManager.Instance != null) WeatherManager.Instance.CycleTimeOfDay();
            RefreshSettingsLabels();
        }

        void ToggleSound()
        {
            var eco = EconomyManager.Instance;
            bool on = eco != null && eco.State != null ? !eco.State.soundOn : AudioListener.volume < 0.5f;
            AudioListener.volume = on ? 1f : 0f;
            if (eco != null && eco.State != null)
            {
                eco.State.soundOn = on;
                eco.Save();
            }
            RefreshSettingsLabels();
        }

        void CycleSensitivity()
        {
            sensIndex = (sensIndex + 1) % SensValues.Length;
            if (CameraController.Active != null)
                CameraController.Active.sensitivity = SensValues[sensIndex];
            RefreshSettingsLabels();
        }

        void RefreshSettingsLabels()
        {
            var eco = EconomyManager.Instance;
            int tier = eco != null && eco.State != null ? Mathf.Clamp(eco.State.qualityTier, 0, 3) : 1;
            bool sound = eco != null && eco.State != null ? eco.State.soundOn : AudioListener.volume >= 0.5f;

            if (qualityLabel != null) qualityLabel.text = "Graphics: " + QualityNames[tier];
            if (soundLabel != null) soundLabel.text = "Sound: " + (sound ? "ON" : "OFF");
            if (sensLabel != null) sensLabel.text = "Camera Sensitivity: " + SensNames[sensIndex];
            if (weatherLabel != null) weatherLabel.text = "Weather: " + (WeatherManager.Instance != null ? WeatherManager.Instance.CurrentWeatherName : "SUNNY");
            if (timeLabel != null) timeLabel.text = "Time: " + (WeatherManager.Instance != null ? WeatherManager.Instance.CurrentTimeName : "AFTERNOON");
        }

        public void Quit()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
