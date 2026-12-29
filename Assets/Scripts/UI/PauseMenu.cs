using UnityEngine;
using FoodDelivery.Core;
using FoodDelivery.Garage;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Pause panel with Resume / Garage / Respawn / Quit. Every button performs a real action.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public GameObject panel;
        public bool IsPaused { get; private set; }

        void Start()
        {
            if (panel != null) panel.SetActive(false);
            Time.timeScale = 1f;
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
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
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
