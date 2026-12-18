using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeadSignal
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject howToPanel;
        public GameObject settingsPanel;
        public GameObject creditsPanel;
        public GameObject levelSelectPanel;

        [Header("Settings")]
        public Slider masterSlider;
        public Slider musicSlider;
        public Toggle muteToggle;
        public Text masterValueText;
        public Text musicValueText;

        [Header("Other")]
        public Text statusText;
        public AudioManager audioManager;
        public CanvasGroup fadeOverlay;
        public string gameplayScene = "QuarantineLevel";

        private bool _initializing;
        private bool _loading;
        private Coroutine _statusRoutine;

        private void Start()
        {
            if (audioManager == null)
            {
                audioManager = AudioManager.Instance;
            }

            CloseAllPanels();

            if (statusText != null)
            {
                statusText.text = string.Empty;
            }

            _initializing = true;
            if (audioManager != null)
            {
                if (masterSlider != null) masterSlider.value = audioManager.masterVolume;
                if (musicSlider != null) musicSlider.value = audioManager.musicVolume;
                if (muteToggle != null) muteToggle.isOn = audioManager.muted;
            }
            _initializing = false;

            UpdateValueLabels();

            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseAllPanels();
            }
        }

        public void OnStartRun()
        {
            StartLevel(gameplayScene);
        }

        public void StartLevel(string sceneName)
        {
            if (_loading)
            {
                return;
            }

            if (string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            _loading = true;
            StartCoroutine(StartRunRoutine(sceneName));
        }

        private IEnumerator StartRunRoutine(string sceneName)
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.blocksRaycasts = true;
                float t = 0f;
                while (t < 0.45f)
                {
                    t += Time.unscaledDeltaTime;
                    fadeOverlay.alpha = Mathf.Clamp01(t / 0.45f);
                    yield return null;
                }
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public void OpenHowTo()
        {
            OpenPanel(howToPanel);
        }

        public void OpenSettings()
        {
            OpenPanel(settingsPanel);
        }

        public void OpenCredits()
        {
            OpenPanel(creditsPanel);
        }

        public void OpenLevelSelect()
        {
            OpenPanel(levelSelectPanel);
        }

        public void CloseAllPanels()
        {
            if (howToPanel != null) howToPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        }

        private void OpenPanel(GameObject panel)
        {
            CloseAllPanels();
            if (panel != null)
            {
                panel.SetActive(true);
            }
        }

        public void OnQuit()
        {
            if (Application.isEditor)
            {
                ShowStatus("QUIT IS DISABLED IN THE EDITOR. IT WORKS IN A STANDALONE BUILD.");
                return;
            }

            Application.Quit();
        }

        public void OnMasterVolumeChanged(float value)
        {
            audioManager?.SetMasterVolume(value);
            UpdateValueLabels();
        }

        public void OnMusicVolumeChanged(float value)
        {
            audioManager?.SetMusicVolume(value);
            UpdateValueLabels();
        }

        public void OnMuteChanged(bool value)
        {
            if (_initializing)
            {
                return;
            }

            audioManager?.SetMuted(value);
        }

        private void UpdateValueLabels()
        {
            if (masterValueText != null)
            {
                masterValueText.text = Mathf.RoundToInt((masterSlider != null ? masterSlider.value : 0f) * 100f) + "%";
            }

            if (musicValueText != null)
            {
                musicValueText.text = Mathf.RoundToInt((musicSlider != null ? musicSlider.value : 0f) * 100f) + "%";
            }
        }

        private void ShowStatus(string text)
        {
            if (statusText == null)
            {
                return;
            }

            if (_statusRoutine != null)
            {
                StopCoroutine(_statusRoutine);
            }

            statusText.text = text;
            statusText.color = new Color(1f, 0.55f, 0.32f);
            _statusRoutine = StartCoroutine(ClearStatusAfterDelay());
        }

        private IEnumerator ClearStatusAfterDelay()
        {
            yield return new WaitForSecondsRealtime(4f);
            if (statusText != null)
            {
                statusText.text = string.Empty;
            }
            _statusRoutine = null;
        }
    }
}
