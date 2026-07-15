using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    public abstract class InteractableBehaviour : MonoBehaviour, IInteractable
    {
        [SerializeField]
        [Tooltip("Optional point used for distance, aim and obstruction checks.")]
        private Transform _interactionPoint;

        public Vector3 InteractionPosition => _interactionPoint == null
            ? transform.position
            : _interactionPoint.position;

        public abstract bool CanInteract(InteractionContext context);

        public abstract InteractionPrompt GetPrompt(InteractionContext context);

        public abstract void Interact(InteractionContext context);

        public void SetInteractionPoint(Transform interactionPoint)
        {
            _interactionPoint = interactionPoint;
        }
    }
}
