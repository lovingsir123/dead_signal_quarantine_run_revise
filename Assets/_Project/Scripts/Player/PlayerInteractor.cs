using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadSignal
{
    /// <summary>
    /// Finds nearby interactables, displays a prompt and forwards the E key.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float interactRange = 1.8f;
        public LayerMask interactableMask;
        public LayerMask wallMask;
        public HUDController hud;
        public Transform probeOrigin;

        private InteractableBase _current;
        private string _currentPrompt;

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                SetCurrent(null);
                return;
            }

            InteractableBase best = FindBestInteractable();
            SetCurrent(best);

            if (_current != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                _current.Interact(this);
                // The object may have been destroyed; force a prompt refresh this frame.
                SetCurrent(FindBestInteractable());
            }
        }

        private InteractableBase FindBestInteractable()
        {
            Vector2 origin = probeOrigin != null ? probeOrigin.position : transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, interactRange, interactableMask);
            InteractableBase best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null)
                {
                    continue;
                }

                InteractableBase candidate = hit.GetComponent<InteractableBase>();
                if (candidate == null)
                {
                    candidate = hit.GetComponentInParent<InteractableBase>();
                }

                if (candidate == null || !candidate.CanInteract)
                {
                    continue;
                }

                Vector2 target = hit.bounds.center;
                if (Physics2D.Linecast(origin, target, wallMask))
                {
                    continue;
                }

                float distance = Vector2.SqrMagnitude(target - origin);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }

        private void SetCurrent(InteractableBase interactable)
        {
            _current = interactable;
            string prompt = interactable != null ? interactable.GetPrompt(this) : null;

            if (prompt == _currentPrompt)
            {
                return;
            }

            _currentPrompt = prompt;
            hud?.SetInteractionPrompt(prompt);
        }

        private void OnDisable()
        {
            SetCurrent(null);
        }
    }
}
