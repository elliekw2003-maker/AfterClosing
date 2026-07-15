using AfterClosing.Gameplay.Classification;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class StoreZone : MonoBehaviour
    {
        [SerializeField] private string _zoneId = string.Empty;
        [SerializeField] private StoreMerchandiseCategory _category =
            StoreMerchandiseCategory.Any;
        [SerializeField] private int _priority;
        [SerializeField] private BoxCollider _trigger;
        [SerializeField] private ZoneAlertController _alertController;

        private readonly TriggerMembershipRegistry<PlayerClassificationController> _members =
            new TriggerMembershipRegistry<PlayerClassificationController>();

        public string ZoneId => _zoneId;
        public StoreMerchandiseCategory Category => _category;
        public int Priority => _priority;
        public BoxCollider Trigger => _trigger;
        public ZoneAlertController AlertController => _alertController;

        private void Reset()
        {
            _trigger = GetComponent<BoxCollider>();
            _trigger.isTrigger = true;
            _alertController = GetComponent<ZoneAlertController>();
        }

        private void OnValidate()
        {
            _zoneId = (_zoneId ?? string.Empty).Trim();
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
            _members.Clear(target => target.ExitStoreZone(this));
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerClassificationController target =
                other.GetComponentInParent<PlayerClassificationController>();
            if (target != null && _members.Enter(target, other.GetInstanceID()))
            {
                target.EnterStoreZone(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerClassificationController target =
                other.GetComponentInParent<PlayerClassificationController>();
            if (target != null && _members.Exit(target, other.GetInstanceID()))
            {
                target.ExitStoreZone(this);
            }
        }

        public void Configure(
            string zoneId,
            StoreMerchandiseCategory category,
            int priority,
            BoxCollider trigger,
            ZoneAlertController alertController)
        {
            _zoneId = (zoneId ?? string.Empty).Trim();
            _category = category;
            _priority = priority;
            _trigger = trigger == null ? GetComponent<BoxCollider>() : trigger;
            _alertController = alertController;
            if (_trigger != null)
            {
                _trigger.isTrigger = true;
            }
        }
    }
}
