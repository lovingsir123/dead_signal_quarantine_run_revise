using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DeadSignal
{
    /// <summary>
    /// Owns the run state, pause handling and scene transitions.
    /// </summary>
    [NoAutoStaticsCleanup]
    public class GameManager : MonoBehaviour
    {
        public enum RunState
        {
            Playing,
            Paused,
            Victory,
            Defeat
        }

        public static GameManager Instance { get; private set; }

        [Header("Scene references")]
        public PlayerController2D player;
        public PlayerHealth playerHealth;
        public ObjectiveManager objectives;
        public HUDController hud;
        public AudioManager audioManager;
        public CameraShake2D cameraShake;

        [Header("Run settings")]
        public string mainMenuScene = "MainMenu";
        public string gameplayScene = "QuarantineLevel";
        public string introMessage = "MAINTENANCE ENTRANCE  //  FIND A WAY OUT";
        public bool lockCursorDuringPlay = true;

        public RunState State { get; private set; } = RunState.Playing;
        public bool IsPlaying => State == RunState.Playing;
        public float RunElapsed => Time.time - _runStartTime;

        private float _runStartTime;
        private bool _subscribed;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            ConfigurePhysicsLayers();
            _runStartTime = Time.time;
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                playerHealth.Died += HandlePlayerDied;
                _subscribed = true;
            }

            SetCursorForGameplay(true);
            StartCoroutine(ShowIntroMessage());
        }

        private System.Collections.IEnumerator ShowIntroMessage()
        {
            // Wait one frame so HUDController.Start has finished resetting its overlays.
            yield return null;

            if (hud != null && State == RunState.Playing)
            {
                hud.ShowMessage(introMessage, new Color(0.82f, 0.9f, 0.72f), 4f);
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (State == RunState.Playing)
                {
                    PauseRun();
                }
                else if (State == RunState.Paused)
                {
                    ResumeRun();
                }
            }
        }

        private static void ConfigurePhysicsLayers()
        {
            int zombie = LayerMask.NameToLayer("Zombie");
            int player = LayerMask.NameToLayer("Player");

            // Player and infected collide so bodies stay solid and bites always happen
            // on contact. Zombie-zombie collisions stay disabled; separation steering
            // keeps the horde loose without jamming corridors.
            if (zombie >= 0 && player >= 0)
            {
                Physics2D.IgnoreLayerCollision(zombie, player, false);
            }

            if (zombie >= 0)
            {
                Physics2D.IgnoreLayerCollision(zombie, zombie, true);
            }
        }

        public void PauseRun()
        {
            if (State != RunState.Playing)
            {
                return;
            }

            State = RunState.Paused;
            Time.timeScale = 0f;
            SetCursorForGameplay(false);
            player?.SetInputEnabled(false);
            hud?.ShowPause(true);
            audioManager?.PlayUiClick();
        }

        public void ResumeRun()
        {
            if (State != RunState.Paused)
            {
                return;
            }

            State = RunState.Playing;
            Time.timeScale = 1f;
            SetCursorForGameplay(true);
            player?.SetInputEnabled(true);
            hud?.ShowPause(false);
            audioManager?.PlayUiClick();
        }

        public void Win()
        {
            if (State != RunState.Playing)
            {
                return;
            }

            State = RunState.Victory;
            Time.timeScale = 0f;
            SetCursorForGameplay(false);
            player?.SetInputEnabled(false);
            hud?.ShowVictory(RunElapsed);
            audioManager?.PlayWin();
        }

        public void Lose()
        {
            if (State == RunState.Victory || State == RunState.Defeat)
            {
                return;
            }

            State = RunState.Defeat;
            Time.timeScale = 0f;
            SetCursorForGameplay(false);
            player?.SetInputEnabled(false);
            hud?.ShowDefeat();
            audioManager?.PlayLose();
        }

        private void HandlePlayerDied()
        {
            Lose();
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameplayScene);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }

        public void SetCursorForGameplay(bool playing)
        {
            if (!lockCursorDuringPlay)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                return;
            }

            Cursor.visible = !playing;
            Cursor.lockState = playing ? CursorLockMode.Confined : CursorLockMode.None;
        }

        private void OnDestroy()
        {
            if (_subscribed && playerHealth != null)
            {
                playerHealth.Died -= HandlePlayerDied;
            }

            if (Instance == this)
            {
                Instance = null;
            }

            Time.timeScale = 1f;
        }
    }
}
