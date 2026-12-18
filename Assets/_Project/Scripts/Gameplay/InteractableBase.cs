using UnityEngine;

namespace DeadSignal
{
    public abstract class InteractableBase : MonoBehaviour
    {
        public virtual bool CanInteract => isActiveAndEnabled;

        public abstract string GetPrompt(PlayerInteractor interactor);

        public abstract void Interact(PlayerInteractor interactor);
    }
}
