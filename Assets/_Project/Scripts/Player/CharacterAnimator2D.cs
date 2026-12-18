using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// Lightweight top-down character animation shared by the player and the infected.
    /// Uses a two-frame walk cycle (stand/hold sprites), a footstep squash, a directional
    /// lean so diagonal movement reads clearly, idle breathing and shadow response.
    /// </summary>
    public class CharacterAnimator2D : MonoBehaviour
    {
        [Header("Frames")]
        public SpriteRenderer spriteRenderer;
        public Sprite idleSprite;
        public Sprite walkSprite;

        [Header("Motion")]
        public float rotationStep = 45f;
        public float rotationSpeed = 14f;
        [Tooltip("Facing must move this many degrees before the next 45-degree snap fires. Stops sprites flickering between two directions near a boundary.")]
        public float angleHysteresis = 12f;
        public float bobAmount = 0.035f;
        public float bobSpeed = 11f;
        public float stepPulseScale = 0.07f;
        public float walkFrameInterval = 0.16f;
        public bool footstepDriven;

        [Header("Shadow")]
        public Transform shadow;

        /// <summary>Explicit facing supplied by input or AI. Once supplied, physics jitter is ignored.</summary>
        public Vector2 Facing
        {
            get => _facing;
            set
            {
                if (value.sqrMagnitude > 0.0001f)
                {
                    _facing = value.normalized;
                    _hasExternalFacing = true;
                }
            }
        }

        public bool IsMoving { get; private set; }
        public float CurrentSpeed { get; private set; }

        private Rigidbody2D _rb;
        private Transform _visual;
        private Vector3 _basePosition;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private Vector3 _shadowBaseScale;
        private Vector2 _facing = Vector2.right;
        private float _frameTimer;
        private bool _walkFrame;
        private float _stepPulse;
        private float _currentAngle;
        private float _targetAngle;
        private bool _hasExternalFacing;

        private void Awake()
        {
            _rb = GetComponentInParent<Rigidbody2D>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                _visual = spriteRenderer.transform;
                _basePosition = _visual.localPosition;
                _baseScale = _visual.localScale;
                _baseRotation = _visual.localRotation;
                _currentAngle = _baseRotation.eulerAngles.z;
                _targetAngle = _currentAngle;
                if (idleSprite == null)
                {
                    idleSprite = spriteRenderer.sprite;
                }
            }

            if (shadow != null)
            {
                _shadowBaseScale = shadow.localScale;
            }
        }

        /// <summary>Alternates the walk frame and triggers a short landing squash.</summary>
        public void PulseStep()
        {
            _walkFrame = !_walkFrame;
            _stepPulse = 1f;
        }

        private void Update()
        {
            if (spriteRenderer == null || _visual == null)
            {
                return;
            }

            CurrentSpeed = _rb != null ? _rb.linearVelocity.magnitude : 0f;
            IsMoving = CurrentSpeed > 0.18f;

            // Input/AI facing wins. Velocity is only a fallback for objects that never
            // supply facing, so sliding along a wall cannot spin the sprite around.
            if (!_hasExternalFacing && IsMoving && _rb != null && _rb.linearVelocity.sqrMagnitude > 0.01f)
            {
                _facing = _rb.linearVelocity.normalized;
            }

            if (IsMoving && !footstepDriven)
            {
                _frameTimer += Time.deltaTime;
                float speedFactor = Mathf.Clamp(4.5f / Mathf.Max(0.5f, CurrentSpeed), 0.62f, 1.35f);
                if (_frameTimer >= walkFrameInterval * speedFactor)
                {
                    _frameTimer = 0f;
                    _walkFrame = !_walkFrame;
                }
            }
            else if (!IsMoving)
            {
                _frameTimer = 0f;
                _walkFrame = false;
            }

            Sprite target = IsMoving && _walkFrame && walkSprite != null ? walkSprite : idleSprite;
            if (target != null && spriteRenderer.sprite != target)
            {
                spriteRenderer.sprite = target;
            }

            _stepPulse = Mathf.MoveTowards(_stepPulse, 0f, Time.deltaTime * 7f);
            float pulse = _stepPulse * _stepPulse;

            float bob;
            if (IsMoving)
            {
                float rate = bobSpeed * Mathf.Clamp(CurrentSpeed / 4f, 0.55f, 1.35f);
                bob = Mathf.Sin(Time.time * rate) * bobAmount;
            }
            else
            {
                bob = Mathf.Sin(Time.time * 2.1f) * bobAmount * 0.18f;
            }

            _visual.localPosition = _basePosition + new Vector3(0f, bob, 0f) + (Vector3)(_facing * 0.012f);

            // Kenney's top-down character faces right at 0 degrees. Snap the target to the
            // nearest 45-degree step so right/left are 0/180, up/down are 90/270 and
            // diagonals land exactly on 45-degree increments.
            float rawAngle = Mathf.Atan2(_facing.y, _facing.x) * Mathf.Rad2Deg;
            if (rotationStep > 0.01f)
            {
                rawAngle = Mathf.Round(rawAngle / rotationStep) * rotationStep;
            }

            float candidateAngle = _baseRotation.eulerAngles.z + rawAngle;
            if (Mathf.Abs(Mathf.DeltaAngle(_targetAngle, candidateAngle)) >= angleHysteresis)
            {
                _targetAngle = candidateAngle;
            }

            _currentAngle = Mathf.LerpAngle(_currentAngle, _targetAngle, Time.deltaTime * rotationSpeed);
            _visual.localRotation = Quaternion.Euler(0f, 0f, _currentAngle);

            float stretch = pulse * stepPulseScale;
            Vector3 scale = _baseScale;
            scale.x = Mathf.Abs(scale.x) * (1f + stretch);
            scale.y = Mathf.Abs(scale.y) * (1f - stretch);
            _visual.localScale = scale;

            if (shadow != null)
            {
                shadow.localScale = new Vector3(
                    _shadowBaseScale.x * (1f - pulse * 0.06f),
                    _shadowBaseScale.y * (1f + pulse * 0.04f),
                    _shadowBaseScale.z);
            }
        }
    }
}
