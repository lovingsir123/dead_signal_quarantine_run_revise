using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadSignal
{
    /// <summary>
    /// Trigger volume past the gate. Owns the locked gate visuals and opens on relay activation.
    /// </summary>
    public class ExtractionZone : MonoBehaviour
    {
        public ObjectiveManager objectives;
        public AudioManager audioManager;
        public BoxCollider2D barrierCollider;
        public Collider2D extractionTrigger;
        public Transform leftDoor;
        public Transform rightDoor;
        public SpriteRenderer glowRenderer;
        public Light2D statusLight;
        public TextMesh worldLabel;

        public bool IsUnlocked { get; private set; }
        public Color lockedColor = new Color(1f, 0.26f, 0.16f);
        public Color unlockedColor = new Color(0.32f, 1f, 0.5f);

        private Vector3 _leftClosed;
        private Vector3 _rightClosed;
        private float _nextLockedMessageTime;

        private void Awake()
        {
            if (leftDoor != null) _leftClosed = leftDoor.localPosition;
            if (rightDoor != null) _rightClosed = rightDoor.localPosition;
        }

        private void Start()
        {
            ApplyVisuals(false);
        }

        public void Unlock()
        {
            if (IsUnlocked)
            {
                return;
            }

            IsUnlocked = true;
            if (barrierCollider != null)
            {
                barrierCollider.enabled = false;
            }

            ApplyVisuals(true);
            audioManager?.PlayGate();
            StartCoroutine(OpenDoorsRoutine());
        }

        private IEnumerator OpenDoorsRoutine()
        {
            float t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f));
                if (leftDoor != null)
                {
                    leftDoor.localPosition = Vector3.Lerp(_leftClosed, _leftClosed + Vector3.up * 1.85f, k);
                }
                if (rightDoor != null)
                {
                    rightDoor.localPosition = Vector3.Lerp(_rightClosed, _rightClosed + Vector3.down * 1.85f, k);
                }
                yield return null;
            }
        }

        private void ApplyVisuals(bool open)
        {
            Color color = open ? unlockedColor : lockedColor;
            if (statusLight != null)
            {
                statusLight.color = color;
                statusLight.intensity = open ? 2.3f : 1.25f;
            }

            if (glowRenderer != null)
            {
                glowRenderer.color = new Color(color.r, color.g, color.b, open ? 0.35f : 0.5f);
            }

            if (worldLabel != null)
            {
                worldLabel.text = open ? "EXTRACTION GATE // OPEN" : "EXTRACTION GATE // SEALED";
                worldLabel.color = color;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerHealth>() == null)
            {
                return;
            }

            if (objectives == null)
            {
                return;
            }

            if (objectives.ExtractionUnlocked)
            {
                objectives.TryExtract();
            }
            else if (Time.time >= _nextLockedMessageTime)
            {
                _nextLockedMessageTime = Time.time + 2f;
                objectives.TryExtract();
            }
        }
    }
}
