using AfterClosing.Core.State;
using AfterClosing.Gameplay.Store;
using UnityEngine;

namespace AfterClosing.Gameplay.Classification
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ReturnRoute : MonoBehaviour
    {
        [SerializeField] private string _routeId = string.Empty;
        [SerializeField] private string _destinationId = string.Empty;
        [SerializeField] private Transform _destination;
        [SerializeField] private StoreMerchandiseCategory _acceptedCategory =
            StoreMerchandiseCategory.Any;
        [SerializeField] private int _priority;
        [SerializeField] private BoxCollider _trigger;

        private readonly TriggerMembershipRegistry<PlayerClassificationController>
            _playerMembers = new TriggerMembershipRegistry<PlayerClassificationController>();
        private readonly TriggerMembershipRegistry<WorldItemClassificationController>
            _itemMembers = new TriggerMembershipRegistry<WorldItemClassificationController>();

        public string RouteId => _routeId;
        public string DestinationId => _destinationId;
        public Transform Destination => _destination;
        public StoreMerchandiseCategory AcceptedCategory => _acceptedCategory;
        public int Priority => _priority;
        public BoxCollider Trigger => _trigger;

        private void Reset()
        {
            _trigger = GetComponent<BoxCollider>();
            _trigger.isTrigger = true;
        }

        private void OnValidate()
        {
            _routeId = (_routeId ?? string.Empty).Trim();
            _destinationId = (_destinationId ?? string.Empty).Trim();
            if (_trigger == null)
            {
                _trigger = GetComponent<BoxCollider>();
            }
            if (_trigger != null)
            {
                _trigger.isTrigger = true;
            }
        }

        private void OnDisable()
        {
            _playerMembers.Clear(target => target.ExitReturnRoute(this));
            _itemMembers.Clear(target => target.ExitReturnRoute(this));
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerClassificationController player =
                other.GetComponentInParent<PlayerClassificationController>();
            if (player != null && _playerMembers.Enter(player, other.GetInstanceID()))
            {
                player.EnterReturnRoute(this);
            }

            WorldItemClassificationController item =
                other.GetComponentInParent<WorldItemClassificationController>();
            if (item != null && _itemMembers.Enter(item, other.GetInstanceID()))
            {
                item.EnterReturnRoute(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerClassificationController player =
                other.GetComponentInParent<PlayerClassificationController>();
            if (player != null && _playerMembers.Exit(player, other.GetInstanceID()))
            {
                player.ExitReturnRoute(this);
            }

            WorldItemClassificationController item =
                other.GetComponentInParent<WorldItemClassificationController>();
            if (item != null && _itemMembers.Exit(item, other.GetInstanceID()))
            {
                item.ExitReturnRoute(this);
            }
        }

        public bool Accepts(ClassificationType type, StoreMerchandiseCategory category)
        {
            return type == ClassificationType.ReturnItem &&
                ClassificationResolver.CategoriesMatch(category, _acceptedCategory);
        }

        public void Configure(
            string routeId,
            string destinationId,
            Transform destination,
            StoreMerchandiseCategory acceptedCategory,
            int priority,
            BoxCollider trigger)
        {
            _routeId = (routeId ?? string.Empty).Trim();
            _destinationId = (destinationId ?? string.Empty).Trim();
            _destination = destination;
            _acceptedCategory = acceptedCategory;
            _priority = priority;
            _trigger = trigger == null ? GetComponent<BoxCollider>() : trigger;
            if (_trigger != null)
            {
                _trigger.isTrigger = true;
            }
        }
    }
}
