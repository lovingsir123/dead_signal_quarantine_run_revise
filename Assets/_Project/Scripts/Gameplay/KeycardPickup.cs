using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadSignal
{
    public class KeycardPickup : InteractableBase
    {
        public ObjectiveManager objectives;
        public AudioManager audioManager;
        public GameObject visualRoot;
        public SpriteRenderer cardRenderer;
        public Light2D glow;
        public TextMesh worldLabel;

        private bool _collected;

        public override bool CanInteract => !_collected && isActiveAndEnabled;

        public override string GetPrompt(PlayerInteractor interactor)
        {
            return "[E]  COLLECT SECURITY KEYCARD";
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (_collected || objectives == null)
            {
                return;
            }

            if (!objectives.TryCollectKeycard())
            {
                return;
            }

            _collected = true;
            var collider = GetComponent<Collider2D>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            StartCoroutine(CollectAnimation());
        }

        private IEnumerator CollectAnimation()
        {
            if (worldLabel != null)
            {
                worldLabel.gameObject.SetActive(false);
            }

            float t = 0f;
            Vector3 startScale = visualRoot != null ? visualRoot.transform.localScale : transform.localScale;
            Vector3 startPosition = visualRoot != null ? visualRoot.transform.localPosition : transform.localPosition;

            while (t < 0.45f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                if (visualRoot != null)
                {
                    visualRoot.transform.localScale = startScale * (1f + k * 0.5f);
                    visualRoot.transform.localPosition = startPosition + Vector3.up * (k * 1.1f);
                }

                if (cardRenderer != null)
                {
                    Color c = cardRenderer.color;
                    c.a = 1f - k;
                    cardRenderer.color = c;
                }

                if (glow != null)
                {
                    glow.intensity = Mathf.Lerp(glow.intensity, 0f, k);
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
