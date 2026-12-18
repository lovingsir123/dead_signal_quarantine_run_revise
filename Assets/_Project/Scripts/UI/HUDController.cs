using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DeadSignal
{
    /// <summary>
    /// Gameplay HUD, prompt, event banner, pause/victory/defeat screens.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Scene")]
        public PlayerController2D player;
        public PlayerHealth playerHealth;
        public ObjectiveManager objectives;
        public GameManager gameManager;

        [Header("Vitals")]
        public Image healthFill;
        public Image staminaFill;
        public Text healthText;
        public Text conditionText;
        public Text movementText;
        public Text threatText;

        [Header("Objective")]
        public Text objectiveText;
        public Text objectiveDistanceText;
        public Text keycardText;
        public Text relayText;
        public Text extractionText;

        [Header("Prompt")]
        public GameObject promptPanel;
        public Text promptText;

        [Header("Event banner")]
        public CanvasGroup messageGroup;
        public Text messageText;
        public Text messageSubText;

        [Header("Screens")]
        public GameObject pausePanel;
        public GameObject victoryPanel;
        public GameObject defeatPanel;
        public Text victoryTimeText;
        public CanvasGroup damageOverlay;
        public CanvasGroup fadeOverlay;

        [Header("Options")]
        public float messageHold = 3.4f;
        public string signalTag = "QUARANTINE ZONE 07  //  SIGNAL RELAY";

        private Coroutine _messageRoutine;
        private Coroutine _damageRoutine;
        private float _nextDistanceUpdate;
        private bool _subscribed;
        private ZombieBrain[] _zombies;

        private void Start()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += HandleHealthChanged;
                playerHealth.Damaged += HandleDamaged;
                _subscribed = true;
                HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.maxHealth);
            }

            if (objectives != null)
            {
                objectives.ObjectiveChanged += HandleObjectiveChanged;
                objectives.KeycardCollected += HandleKeycardCollected;
                objectives.RelayActivatedEvent += HandleRelayActivated;
                objectives.ExtractionUnlockedEvent += HandleExtractionUnlocked;
            }

            if (pausePanel != null) pausePanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (defeatPanel != null) defeatPanel.SetActive(false);
            if (promptPanel != null) promptPanel.SetActive(false);

            if (messageGroup != null)
            {
                messageGroup.alpha = 0f;
            }

            if (damageOverlay != null)
            {
                damageOverlay.alpha = 0f;
            }

            RefreshObjective();
            RefreshStatuses();
            RefreshVitals();

            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 1f;
                StartCoroutine(FadeFromBlack());
            }
        }

        private void Update()
        {
            RefreshStamina();

            if (Time.unscaledTime < _nextDistanceUpdate)
            {
                return;
            }

            _nextDistanceUpdate = Time.unscaledTime + 0.2f;

            if (player != null && objectives != null && objectiveDistanceText != null)
            {
                float distance = Vector2.Distance(player.transform.position, objectives.TargetPosition);
                objectiveDistanceText.text = $"{Mathf.RoundToInt(distance)} m";
            }

            RefreshVitals();
        }

        private void RefreshStamina()
        {
            if (staminaFill == null || player == null)
            {
                return;
            }

            float fraction = player.StaminaFraction;
            staminaFill.fillAmount = fraction;
            staminaFill.color = Color.Lerp(new Color(0.95f, 0.35f, 0.18f), new Color(0.95f, 0.78f, 0.35f), fraction);
        }

        private void RefreshVitals()
        {
            if (conditionText != null)
            {
                if (playerHealth == null || playerHealth.IsDead)
                {
                    conditionText.text = "CONDITION   LOST";
                    conditionText.color = new Color(1f, 0.4f, 0.3f);
                }
                else
                {
                    float fraction = playerHealth.HealthFraction;
                    string condition = fraction > 0.66f ? "STABLE" : fraction > 0.33f ? "WOUNDED" : "CRITICAL";
                    conditionText.text = $"CONDITION   {condition}";
                    conditionText.color = fraction > 0.66f
                        ? new Color(0.45f, 1f, 0.65f)
                        : fraction > 0.33f ? new Color(1f, 0.72f, 0.3f) : new Color(1f, 0.4f, 0.3f);
                }
            }

            if (movementText != null && player != null)
            {
                bool moving = player.IsMoving;
                string movement = moving ? (player.IsRunning ? "RUNNING" : "WALKING") : "STILL";
                movementText.text = $"MOVEMENT    {movement}";
                movementText.color = !moving
                    ? new Color(0.62f, 0.68f, 0.6f)
                    : player.IsRunning ? new Color(1f, 0.72f, 0.3f) : new Color(0.45f, 1f, 0.65f);
            }

            if (threatText != null)
            {
                if (_zombies == null || _zombies.Length == 0)
                {
                    _zombies = FindObjectsByType<ZombieBrain>(FindObjectsInactive.Exclude);
                }

                bool pursuit = false;
                bool alert = false;
                for (int i = 0; i < _zombies.Length; i++)
                {
                    ZombieBrain zombie = _zombies[i];
                    if (zombie == null)
                    {
                        continue;
                    }

                    if (zombie.State == ZombieState.Chase)
                    {
                        pursuit = true;
                        break;
                    }

                    if (zombie.State != ZombieState.Wander)
                    {
                        alert = true;
                    }
                }

                string threat = pursuit ? "PURSUIT" : alert ? "ALERT" : "CLEAR";
                threatText.text = $"THREAT      {threat}";
                threatText.color = pursuit
                    ? new Color(1f, 0.4f, 0.3f)
                    : alert ? new Color(1f, 0.72f, 0.3f) : new Color(0.45f, 1f, 0.65f);
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && playerHealth != null)
            {
                playerHealth.HealthChanged -= HandleHealthChanged;
                playerHealth.Damaged -= HandleDamaged;
            }

            if (objectives != null)
            {
                objectives.ObjectiveChanged -= HandleObjectiveChanged;
                objectives.KeycardCollected -= HandleKeycardCollected;
                objectives.RelayActivatedEvent -= HandleRelayActivated;
                objectives.ExtractionUnlockedEvent -= HandleExtractionUnlocked;
            }
        }

        private void HandleHealthChanged(int current, int max)
        {
            float fraction = max <= 0 ? 0f : Mathf.Clamp01((float)current / max);
            if (healthFill != null)
            {
                healthFill.fillAmount = fraction;
                healthFill.color = Color.Lerp(new Color(0.92f, 0.24f, 0.18f), new Color(0.55f, 0.95f, 0.55f), fraction);
            }

            if (healthText != null)
            {
                healthText.text = $"{current} / {max}";
            }
        }

        private void HandleDamaged(int amount)
        {
            if (_damageRoutine != null)
            {
                StopCoroutine(_damageRoutine);
            }
            _damageRoutine = StartCoroutine(DamageFlash());
        }

        private IEnumerator DamageFlash()
        {
            if (damageOverlay == null)
            {
                yield break;
            }

            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                damageOverlay.alpha = Mathf.Lerp(0.42f, 0f, t / 0.55f);
                yield return null;
            }

            damageOverlay.alpha = 0f;
            _damageRoutine = null;
        }

        private void HandleObjectiveChanged(string objective)
        {
            if (objectiveText != null)
            {
                objectiveText.text = objective;
            }
        }

        private void HandleKeycardCollected()
        {
            RefreshStatuses();
        }

        private void HandleRelayActivated()
        {
            RefreshStatuses();
        }

        private void HandleExtractionUnlocked()
        {
            RefreshStatuses();
        }

        public void RefreshObjective()
        {
            if (objectiveText != null && objectives != null)
            {
                objectiveText.text = objectives.CurrentObjective;
            }
        }

        public void RefreshStatuses()
        {
            if (objectives == null)
            {
                return;
            }

            if (keycardText != null)
            {
                keycardText.text = objectives.HasKeycard ? "KEYCARD   ACQUIRED" : "KEYCARD   MISSING";
                keycardText.color = objectives.HasKeycard ? new Color(0.45f, 1f, 0.65f) : new Color(0.7f, 0.74f, 0.68f);
            }

            if (relayText != null)
            {
                relayText.text = objectives.RelayActivated ? "RELAY     ONLINE" : "RELAY     OFFLINE";
                relayText.color = objectives.RelayActivated ? new Color(0.45f, 1f, 0.65f) : new Color(1f, 0.55f, 0.35f);
            }

            if (extractionText != null)
            {
                extractionText.text = objectives.ExtractionUnlocked ? "GATE      OPEN" : "GATE      SEALED";
                extractionText.color = objectives.ExtractionUnlocked ? new Color(0.45f, 1f, 0.65f) : new Color(1f, 0.45f, 0.32f);
            }
        }

        public void SetInteractionPrompt(string prompt)
        {
            if (promptPanel == null || promptText == null)
            {
                return;
            }

            bool show = !string.IsNullOrEmpty(prompt);
            if (promptPanel.activeSelf != show)
            {
                promptPanel.SetActive(show);
            }

            if (show)
            {
                promptText.text = prompt;
            }
        }

        public void ShowMessage(string text, Color color, float hold = -1f)
        {
            if (messageGroup == null || messageText == null)
            {
                return;
            }

            if (_messageRoutine != null)
            {
                StopCoroutine(_messageRoutine);
            }

            messageText.text = text;
            messageText.color = color;
            if (messageSubText != null)
            {
                messageSubText.text = signalTag;
            }

            messageGroup.alpha = 1f;
            _messageRoutine = StartCoroutine(MessageRoutine(hold < 0f ? messageHold : hold));
        }

        public void ShowZone(string zoneName, string subtitle)
        {
            if (messageGroup == null)
            {
                return;
            }

            if (_messageRoutine != null)
            {
                StopCoroutine(_messageRoutine);
            }

            if (messageText != null)
            {
                messageText.text = zoneName;
                messageText.color = new Color(0.9f, 0.94f, 0.84f);
            }

            if (messageSubText != null)
            {
                messageSubText.text = subtitle;
            }

            messageGroup.alpha = 1f;
            _messageRoutine = StartCoroutine(MessageRoutine(3.2f));
        }

        private IEnumerator MessageRoutine(float hold)
        {
            yield return new WaitForSecondsRealtime(hold);

            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                if (messageGroup != null)
                {
                    messageGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.5f);
                }
                yield return null;
            }

            if (messageGroup != null)
            {
                messageGroup.alpha = 0f;
            }
            _messageRoutine = null;
        }

        public void ShowPause(bool show)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(show);
            }

            if (show)
            {
                SetInteractionPrompt(null);
            }
        }

        public void ShowVictory(float elapsed)
        {
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }

            if (victoryTimeText != null)
            {
                int minutes = Mathf.FloorToInt(elapsed / 60f);
                int seconds = Mathf.FloorToInt(elapsed % 60f);
                victoryTimeText.text = $"EXTRACTION TIME  {minutes:00}:{seconds:00}";
            }

            SetInteractionPrompt(null);
        }

        public void ShowDefeat()
        {
            if (defeatPanel != null)
            {
                defeatPanel.SetActive(true);
            }

            SetInteractionPrompt(null);
        }

        private IEnumerator FadeFromBlack()
        {
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                if (fadeOverlay != null)
                {
                    fadeOverlay.alpha = Mathf.Lerp(1f, 0f, t / 1.1f);
                }
                yield return null;
            }

            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
            }
        }

        // Persistent UI button callbacks.
        public void OnResumePressed()
        {
            gameManager?.ResumeRun();
        }

        public void OnPausePressed()
        {
            gameManager?.PauseRun();
        }

        public void OnRestartPressed()
        {
            gameManager?.RestartRun();
        }

        public void OnMainMenuPressed()
        {
            gameManager?.ReturnToMainMenu();
        }
    }
}
