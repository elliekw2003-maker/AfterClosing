using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Vehicles
{
    [DisallowMultipleComponent]
    public sealed class CartLoadAnchor : InteractableBehaviour
    {
        [SerializeField] private MiniCart _cart;

        public MiniCart Cart => _cart;

        public void Configure(MiniCart cart, Transform interactionPoint = null)
        {
            _cart = cart;
            SetInteractionPoint(interactionPoint == null ? transform : interactionPoint);
        }

        public override bool CanInteract(InteractionContext context)
        {
            if (_cart == null)
            {
                return false;
            }
            if (_cart.IsOverturned)
            {
                return true;
            }

            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            if (controller == null)
            {
                return false;
            }

            return _cart.HasLoad
                ? !controller.IsCarrying
                : _cart.CanLoad(controller.CurrentCarryable);
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            if (_cart != null && _cart.IsOverturned)
            {
                return new InteractionPrompt("Right the cart");
            }
            if (_cart != null && _cart.HasLoad)
            {
                return new InteractionPrompt("Unload " + _cart.LoadedItem.DisplayName);
            }

            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            return new InteractionPrompt(
                "Load " + (controller == null || controller.CurrentCarryable == null
                    ? "item"
                    : controller.CurrentCarryable.DisplayName));
        }

        public override void Interact(InteractionContext context)
        {
            if (_cart == null)
            {
                return;
            }
            if (_cart.IsOverturned)
            {
                _cart.RecoverUpright();
                return;
            }

            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            if (controller == null)
            {
                return;
            }

            if (_cart.HasLoad)
            {
                _cart.TryUnload();
            }
            else
            {
                _cart.TryLoad(controller.CurrentCarryable);
            }
        }
    }
}
