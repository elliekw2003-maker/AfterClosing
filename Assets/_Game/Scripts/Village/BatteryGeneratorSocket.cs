using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Village
{
    [DisallowMultipleComponent]
    public sealed class BatteryGeneratorSocket : InteractableBehaviour
    {
        [SerializeField] private ItemDefinition _acceptedItem;
        [SerializeField] private Transform _installationPose;
        [SerializeField] private string _locationId = "village_generator";

        public event Action<CarryableObject> ItemInstalled;

        public ItemDefinition AcceptedItem => _acceptedItem;
        public string AcceptedItemId => _acceptedItem == null ? string.Empty : _acceptedItem.Id;
        public CarryableObject InstalledItem { get; private set; }
        public bool IsOccupied => InstalledItem != null;

        public void Configure(
            ItemDefinition acceptedItem,
            Transform installationPose,
            string locationId = "village_generator",
            Transform interactionPoint = null)
        {
            _acceptedItem = acceptedItem;
            _installationPose = installationPose;
            _locationId = (locationId ?? string.Empty).Trim();
            SetInteractionPoint(interactionPoint == null ? transform : interactionPoint);
        }

        public bool CanAccept(CarryableObject item)
        {
            return !IsOccupied &&
                item != null &&
                item.WorldItem != null &&
                item.WorldItem.Definition != null &&
                !item.IsAttached &&
                item.WorldItem.LifecycleState == ItemLifecycleState.Carried &&
                _acceptedItem != null &&
                _installationPose != null &&
                string.Equals(
                    item.WorldItem.Definition.Id,
                    _acceptedItem.Id,
                    StringComparison.Ordinal);
        }

        public bool TryInstall(CarryableObject item)
        {
            if (!CanAccept(item) || !item.TryInstallAt(_installationPose, _locationId))
            {
                return false;
            }

            InstalledItem = item;
            ItemInstalled?.Invoke(item);
            return true;
        }

        public override bool CanInteract(InteractionContext context)
        {
            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            return controller != null && CanAccept(controller.CurrentCarryable);
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            return new InteractionPrompt("Install battery");
        }

        public override void Interact(InteractionContext context)
        {
            PlayerCarryController controller = context.Actor == null
                ? null
                : context.Actor.GetComponent<PlayerCarryController>();
            if (controller != null)
            {
                TryInstall(controller.CurrentCarryable);
            }
        }
    }
}
