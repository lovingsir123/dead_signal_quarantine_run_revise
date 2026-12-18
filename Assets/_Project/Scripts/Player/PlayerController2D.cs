using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadSignal
{
    /// <summary>
    /// Top-down movement with walk/run speeds, noise emission and footstep timing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 4.2f;
        public float runSpeed = 7.0f;
        public float acceleration = 80f;

        [Header("Noise")]
        public float walkNoiseRadius = 3.8f;
        public float runNoiseRadius = 9.5f;
        public float walkStepInterval = 0.38f;
        public float runStepInterval = 0.25f;

        [Header("Stamina")]
        public float maxStamina = 100f;
        public float staminaDrainPerSecond = 22f;
        public float staminaRecoveryPerSecond = 12f;
        [Range(0f, 1f)] public float runResumeFraction = 0.3f;

        [Header("Visuals")]
        public Transform visual;
        public SpriteRenderer visualRenderer;
        public CharacterAnimator2D animator;

        [Header("Audio")]
        public AudioManager audioManager;

        public bool IsRunning { get; private set; }
        public bool IsMoving { get; private set; }
        public Vector2 MoveDirection { get; private set; }
        public bool InputEnabled { get; private set; } = true;
        public float Stamina { get; private set; }
        public float StaminaFraction => maxStamina <= 0f ? 0f : Mathf.Clamp01(Stamina / maxStamina);
        public bool IsExhausted { get; private set; }

        private Rigidbody2D _rb;
        private Vector3 _visualBasePosition;
        private float _stepTimer;
        private float _bobTime;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            Stamina = maxStamina;
            if (visual == null && visualRenderer != null)
            {
                visual = visualRenderer.transform;
            }

            if (visual != null)
            {
                _visualBasePosition = visual.localPosition;
            }
        }

        private void Update()
        {
            if (!InputEnabled || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                MoveDirection = Vector2.zero;
                IsMoving = false;
                IsRunning = false;
                UpdateVisual(0f);
                return;
            }

            ReadInput();
            UpdateStamina();
            if (animator != null && IsMoving)
            {
                animator.Facing = MoveDirection;
            }

            UpdateFootsteps();
            UpdateVisual(_rb.linearVelocity.magnitude);
        }

        private void FixedUpdate()
        {
            if (!InputEnabled || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero, acceleration * Time.fixedDeltaTime);
                return;
            }

            float speed = IsRunning ? runSpeed : walkSpeed;
            Vector2 targetVelocity = MoveDirection * speed;
            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
        }

        private void ReadInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                MoveDirection = Vector2.zero;
                IsMoving = false;
                IsRunning = false;
                return;
            }

            float x = 0f;
            float y = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;

            Vector2 raw = new Vector2(x, y);
            MoveDirection = raw.sqrMagnitude > 1f ? raw.normalized : raw;
            IsMoving = MoveDirection.sqrMagnitude > 0.001f;
            IsRunning = IsMoving && !IsExhausted &&
                        (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }

        private void UpdateStamina()
        {
            if (IsRunning)
            {
                Stamina = Mathf.Max(0f, Stamina - staminaDrainPerSecond * Time.deltaTime);
                if (Stamina <= 0f)
                {
                    IsExhausted = true;
                    IsRunning = false;
                }

                return;
            }

            Stamina = Mathf.Min(maxStamina, Stamina + staminaRecoveryPerSecond * Time.deltaTime);
            if (IsExhausted && Stamina >= maxStamina * runResumeFraction)
            {
                IsExhausted = false;
            }
        }

        private void UpdateFootsteps()
        {
            if (!IsMoving)
            {
                _stepTimer = 0.05f;
                return;
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f)
            {
                return;
            }

            _stepTimer = IsRunning ? runStepInterval : walkStepInterval;
            float radius = IsRunning ? runNoiseRadius : walkNoiseRadius;
            NoiseSystem.Emit(transform.position, radius, IsRunning ? "running footsteps" : "footsteps");
            audioManager?.PlayFootstep(IsRunning);

            if (animator != null)
            {
                animator.PulseStep();
            }
            else if (visualRenderer != null)
            {
                visualRenderer.transform.localPosition = _visualBasePosition + new Vector3(0f, 0.035f, 0f);
            }
        }

        private void UpdateVisual(float speed)
        {
            if (animator != null)
            {
                // CharacterAnimator2D owns the walk cycle, lean, bob and flip.
                return;
            }

            if (visual == null)
            {
                return;
            }

            if (MoveDirection.x > 0.1f && visualRenderer != null)
            {
                visualRenderer.flipX = false;
            }
            else if (MoveDirection.x < -0.1f && visualRenderer != null)
            {
                visualRenderer.flipX = true;
            }

            float bobAmount = speed > 0.15f ? 0.022f : 0.008f;
            float bobSpeed = speed > 3.8f ? 13f : 8f;
            _bobTime += Time.deltaTime * bobSpeed;

            Vector3 bob = new Vector3(0f, Mathf.Sin(_bobTime) * bobAmount, 0f);
            visual.localPosition = Vector3.Lerp(visual.localPosition, _visualBasePosition + bob, Time.deltaTime * 18f);
        }

        public void SetInputEnabled(bool enabled)
        {
            InputEnabled = enabled;
            if (!enabled)
            {
                MoveDirection = Vector2.zero;
                IsMoving = false;
                IsRunning = false;
                if (_rb != null)
                {
                    _rb.linearVelocity = Vector2.zero;
                }
            }
        }
    }
}
