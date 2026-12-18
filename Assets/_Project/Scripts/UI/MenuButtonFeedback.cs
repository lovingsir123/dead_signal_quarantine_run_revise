using UnityEngine;
using UnityEngine.EventSystems;

namespace DeadSignal
{
    /// <summary>
    /// Adds audio feedback to any uGUI button without extra wiring in the scene.
    /// </summary>
    public class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler
    {
        private bool _lastWasSelected;

        public void OnPointerEnter(PointerEventData eventData)
        {
            AudioManager.Instance?.PlayUiHover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            AudioManager.Instance?.PlayUiClick();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!_lastWasSelected)
            {
                _lastWasSelected = true;
                AudioManager.Instance?.PlayUiHover();
            }
        }
    }
}
