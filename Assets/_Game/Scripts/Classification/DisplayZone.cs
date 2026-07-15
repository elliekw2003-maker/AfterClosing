using AfterClosing.Gameplay.Store;
using UnityEngine;

namespace AfterClosing.Gameplay.Classification
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class DisplayZone : MonoBehaviour
    {
        [SerializeField] private string _zoneId = string.Empty;
        [SerializeField] private StoreMerchandiseCategory _acceptedCategory =
            StoreMerchandiseCategory.Any;
        [SerializeField, Min(0f)] private float _maximumMovementSpeed = 0.08f;
        [SerializeField] private int _priority;
        [SerializeField] private BoxCollider _trigger;

        private readonly TriggerMembershipRegistry<PlayerClassificationController> _members =
            new TriggerMembershipRegistry<PlayerClassificationController>();

        public string ZoneId => _zoneId;
        public StoreMerchandiseCategory AcceptedCategory => _acceptedCategory;
        public float MaximumMovementSpeed => _maximumMovementSpeed;
        public int Priority => _priority;
        public BoxCollider Trigger => _trigger;

        private void Reset()
        {
            _trigger = GetComponent<BoxCollider>();
            _trigger.isTrigger = true;
        }

        private void OnValidate()
        {
            _zoneId = (_zoneId ?? string.Empty).Trim();
            _maximumMovementSpeed = Mathf.Max(0f, _maximumMovementSpeed);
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
            _members.Clear(target => target.ExitDisplayZone(this));
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerClassificationController target =
                other.GetComponentInParent<PlayerClassificationController>();
            if (target != null && _members.Enter(target, other.GetInstanceID()))
            {
                target.EnterDisplayZone(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerClassificationController target =
                other.GetComponentInParent<PlayerClassificationController>();
            if (target != null && _members.Exit(target, other.GetInstanceID()))
            {
                target.ExitDisplayZone(this);
            }
        }

        public void Configure(
            string zoneId,
            StoreMerchandiseCategory acceptedCategory,
            float maximumMovementSpeed,
            int priority,
            BoxCollider trigger)
        {
            _zoneId = (zoneId ?? string.Empty).Trim();
            _acceptedCategory = acceptedCategory;
            _maximumMovementSpeed = Mathf.Max(0f, maximumMovementSpeed);
            _priority = priority;
            _trigger = trigger == null ? GetComponent<BoxCollider>() : trigger;
            if (_trigger != null)
            {
                _trigger.isTrigger = true;
            }
        }
    }
}
