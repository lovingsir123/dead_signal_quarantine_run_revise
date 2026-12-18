using System;
using System.Collections;
using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// HP, damage cooldown and damage feedback. Values are deliberately Inspector-configurable.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        public int maxHealth = 100;
        public int startingHealth = 100;
        [Tooltip("Seconds of immunity after taking a bite.")]
        public float damageCooldown = 0.65f;

        [Header("Feedback")]
        public SpriteRenderer bodyRenderer;
        public CameraShake2D cameraShake;
        public AudioManager audioManager;

        public int CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }
        public float HealthFraction => maxHealth <= 0 ? 0f : Mathf.Clamp01((float)CurrentHealth / maxHealth);

        public event Action<int, int> HealthChanged;
        public event Action<int> Damaged;
        public event Action Died;

        private float _nextDamageTime;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            CurrentHealth = Mathf.Clamp(startingHealth, 1, maxHealth);
        }

        private void Start()
        {
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void TakeDamage(int amount, Vector2 sourcePosition)
        {
            if (IsDead || amount <= 0 || Time.time < _nextDamageTime)
            {
                return;
            }

            _nextDamageTime = Time.time + damageCooldown;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);

            Vector2 away = ((Vector2)transform.position - sourcePosition).normalized;
            NoiseSystem.Emit(transform.position, 6f, "player hurt");
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            Damaged?.Invoke(amount);

            cameraShake?.Shake(0.28f, 0.2f);
            audioManager?.PlayDamage();

            if (bodyRenderer != null)
            {
                if (_flashRoutine != null)
                {
                    StopCoroutine(_flashRoutine);
                }
                _flashRoutine = StartCoroutine(DamageFlash());
            }

            // Small nudge, applied through the existing rigidbody without overriding input for long.
            var rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity += away * 1.4f;
            }

            if (CurrentHealth <= 0)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }

        private IEnumerator DamageFlash()
        {
            Color original = bodyRenderer.color;
            for (int i = 0; i < 3; i++)
            {
                bodyRenderer.color = new Color(1f, 0.28f, 0.24f, 1f);
                yield return new WaitForSeconds(0.07f);
                bodyRenderer.color = original;
                yield return new WaitForSeconds(0.07f);
            }

            _flashRoutine = null;
        }

        private void OnDisable()
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
        }
    }
}
