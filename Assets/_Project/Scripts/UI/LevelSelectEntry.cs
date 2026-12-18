using UnityEngine;
using UnityEngine.UI;

namespace DeadSignal
{
    /// <summary>
    /// Forwards a level-select row click to the main menu's scene loader.
    /// Scene names come from the editor-generated row, so adding a level needs no runtime edits.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class LevelSelectEntry : MonoBehaviour
    {
        public MainMenuController menu;
        public Button button;
        public string sceneName;

        private void Awake()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void HandleClick()
        {
            if (menu != null && !string.IsNullOrEmpty(sceneName))
            {
                menu.StartLevel(sceneName);
            }
        }
    }
}
