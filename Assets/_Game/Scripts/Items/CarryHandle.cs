using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Items
{
    [DisallowMultipleComponent]
    public sealed class CarryHandle : InteractableBehaviour
    {
        [SerializeField] private CarryableObject _owner;
        [SerializeField, Min(0)] private int _handleIndex;

        public CarryableObject Owner => _owner;
        public int HandleIndex => _handleIndex;
        public PlayerCarryController Occupant { get; private set; }
        public bool IsOccupied => Occupant != null;
        public Vector3 LocalHandlePosition => _owner == null
            ? transform.localPosition
            : _owner.transform.InverseTransformPoint(transform.position);

        public void Configure(CarryableObject owner, int handleIndex, Transform interactionPoint = null)
        {
            _owner = owner;
            _handleIndex = Mathf.Max(0, handleIndex);
            SetInteractionPoint(interactionPoint == null ? transform : interactionPoint);
        }

        public override bool CanInteract(InteractionContext context)
        {
            if (_owner == null || !_owner.CanBeginCarry)
            {
                return false;
            }

            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            if (controller == null)
            {
                return false;
            }

            return Occupant == null && controller.CurrentHandle == null;
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            if (controller != null && Occupant == controller)
            {
                return new InteractionPrompt("Release " + _owner.DisplayName);
            }

            return new InteractionPrompt("Grab " + (_owner == null ? "item" : _owner.DisplayName));
        }

        public override void Interact(InteractionContext context)
        {
            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            if (controller == null)
            {
                return;
            }

            if (Occupant == controller)
            {
                controller.ReleaseCurrent();
                return;
            }

            controller.TryGrab(this);
        }

        internal void AssignOccupant(PlayerCarryController controller)
        {
            Occupant = controller;
        }

        internal void ClearOccupant(PlayerCarryController controller)
        {
            if (Occupant == controller)
            {
                Occupant = null;
            }
        }
    }
}
