using UnityEngine;

namespace DeadSignal
{
    public class ZoneTrigger : MonoBehaviour
    {
        public string zoneName = "ABANDONED STREET";
        public string zoneSubtitle = "Keep moving. Stay quiet.";
        public HUDController hud;

        private bool _shown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_shown || other.GetComponent<PlayerHealth>() == null)
            {
                return;
            }

            _shown = true;
            hud?.ShowZone(zoneName, zoneSubtitle);
        }
    }
}
