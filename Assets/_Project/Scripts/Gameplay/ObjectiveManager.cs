using System;
using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// The complete objective chain: keycard -> relay -> extraction.
    /// </summary>
    public class ObjectiveManager : MonoBehaviour
    {
        [Header("References")]
        public KeycardPickup keycard;
        public RelayTerminal relay;
        public ExtractionZone extractionZone;
        public HUDController hud;
        public AudioManager audioManager;

        public bool HasKeycard { get; private set; }
        public bool RelayActivated { get; private set; }
        public bool ExtractionUnlocked { get; private set; }

        public string CurrentObjective
        {
            get
            {
                if (!HasKeycard)
                {
                    return "Find the security keycard in the Security Office (north-west).";
                }

                if (!RelayActivated)
                {
                    return "Reach the Control Room (north-east) and activate the evacuation relay.";
                }

                if (!ExtractionUnlocked)
                {
                    return "Evacuation relay online. Reach the extraction gate.";
                }

                return "Extraction gate open. Get out through the south-east gate.";
            }
        }

        public Vector2 TargetPosition
        {
            get
            {
                if (!HasKeycard && keycard != null)
                {
                    return keycard.transform.position;
                }

                if (!RelayActivated && relay != null)
                {
                    return relay.transform.position;
                }

                if (extractionZone != null)
                {
                    return extractionZone.transform.position;
                }

                return Vector2.zero;
            }
        }

        public event Action<string> ObjectiveChanged;
        public event Action KeycardCollected;
        public event Action RelayActivatedEvent;
        public event Action ExtractionUnlockedEvent;

        public bool TryCollectKeycard()
        {
            if (HasKeycard)
            {
                return false;
            }

            HasKeycard = true;
            KeycardCollected?.Invoke();
            ObjectiveChanged?.Invoke(CurrentObjective);
            hud?.ShowMessage("SECURITY KEYCARD ACQUIRED  //  RELAY ACCESS GRANTED", new Color(0.45f, 0.95f, 0.7f), 4f);
            audioManager?.PlayKeycard();
            NoiseSystem.Emit(GameManager.Instance != null && GameManager.Instance.player != null
                ? (Vector2)GameManager.Instance.player.transform.position
                : (Vector2)transform.position, 5f, "keycard pickup");
            return true;
        }

        public bool TryActivateRelay()
        {
            if (RelayActivated)
            {
                return false;
            }

            if (!HasKeycard)
            {
                hud?.ShowMessage("RELAY LOCKED  //  SECURITY KEYCARD REQUIRED", new Color(1f, 0.38f, 0.28f), 3f);
                audioManager?.PlayLocked();
                return false;
            }

            RelayActivated = true;
            ExtractionUnlocked = true;
            RelayActivatedEvent?.Invoke();
            ExtractionUnlockedEvent?.Invoke();
            extractionZone?.Unlock();
            ObjectiveChanged?.Invoke(CurrentObjective);
            hud?.ShowMessage("EVACUATION RELAY ONLINE  //  EXTRACTION GATE UNLOCKED", new Color(0.4f, 1f, 0.62f), 5f);
            audioManager?.PlayRelay();
            NoiseSystem.Emit(relay != null ? (Vector2)relay.transform.position : (Vector2)transform.position, 16f, "relay activation");
            return true;
        }

        public bool TryExtract()
        {
            if (!ExtractionUnlocked)
            {
                hud?.ShowMessage("GATE SEALED  //  ACTIVATE THE EVACUATION RELAY", new Color(1f, 0.4f, 0.28f), 3f);
                audioManager?.PlayLocked();
                return false;
            }

            GameManager.Instance?.Win();
            return true;
        }
    }
}
