using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadSignal
{
    public class RelayTerminal : InteractableBase
    {
        public ObjectiveManager objectives;
        public AudioManager audioManager;
        public SpriteRenderer consoleRenderer;
        public Light2D statusLight;
        public TextMesh worldLabel;
        public Color lockedColor = new Color(1f, 0.22f, 0.15f);
        public Color unlockedColor = new Color(0.3f, 1f, 0.45f);

        private bool _activated;

        public override bool CanInteract => !_activated && isActiveAndEnabled;

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (objectives != null && !objectives.HasKeycard)
            {
                return "RELAY LOCKED  //  FIND THE SECURITY KEYCARD";
            }

            return "[E]  ACTIVATE EVACUATION RELAY";
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (_activated || objectives == null)
            {
                return;
            }

            if (objectives.TryActivateRelay())
            {
                _activated = true;
                ApplyVisuals(true);
            }
        }

        private void Start()
        {
            ApplyVisuals(false);
            if (objectives != null)
            {
                objectives.RelayActivatedEvent += HandleRelayActivated;
            }
        }

        private void HandleRelayActivated()
        {
            _activated = true;
            ApplyVisuals(true);
        }

        private void ApplyVisuals(bool open)
        {
            Color color = open ? unlockedColor : lockedColor;
            if (consoleRenderer != null)
            {
                consoleRenderer.color = Color.Lerp(Color.white, color, open ? 0.35f : 0.12f);
            }

            if (statusLight != null)
            {
                statusLight.color = color;
                statusLight.intensity = open ? 2.1f : 1.05f;
            }

            if (worldLabel != null)
            {
                worldLabel.text = open ? "EVAC RELAY // ONLINE" : "EVAC RELAY // OFFLINE";
                worldLabel.color = color;
            }
        }

        private void OnDestroy()
        {
            if (objectives != null)
            {
                objectives.RelayActivatedEvent -= HandleRelayActivated;
            }
        }
    }
}
