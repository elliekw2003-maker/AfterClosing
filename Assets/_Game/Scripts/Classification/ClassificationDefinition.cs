using AfterClosing.Core.Identification;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Classification
{
    [CreateAssetMenu(
        fileName = "ClassificationDefinition",
        menuName = "After Closing/Classification/Classification Definition")]
    public sealed class ClassificationDefinition : ScriptableObject, IIdentifiedAsset
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private ClassificationType _type = ClassificationType.Unregistered;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] private Sprite _icon;
        [SerializeField, Min(0f)] private float _defaultDuration;
        [SerializeField] private StoreMerchandiseCategory _category =
            StoreMerchandiseCategory.Any;
        [SerializeField] private bool _allowsEmployeeArea;
        [SerializeField] private bool _canBeCollectedByRecoveryCart;
        [SerializeField] private bool _canBePlacedOnDisplay;
        [SerializeField, Min(0f)] private float _invalidSuspicionAmount = 1f;
        [SerializeField] private ClassificationDestinationType _destination =
            ClassificationDestinationType.None;

        public string Id => _id;
        public ClassificationType Type => _type;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public float DefaultDuration => _defaultDuration;
        public StoreMerchandiseCategory Category => _category;
        public bool AllowsEmployeeArea => _allowsEmployeeArea;
        public bool CanBeCollectedByRecoveryCart => _canBeCollectedByRecoveryCart;
        public bool CanBePlacedOnDisplay => _canBePlacedOnDisplay;
        public float InvalidSuspicionAmount => _invalidSuspicionAmount;
        public ClassificationDestinationType Destination => _destination;
        public bool HasFiniteDuration => _defaultDuration > 0f &&
            _type != ClassificationType.Unregistered;

        private void OnValidate()
        {
            _id = (_id ?? string.Empty).Trim();
            _displayName = (_displayName ?? string.Empty).Trim();
            _defaultDuration = Mathf.Max(0f, _defaultDuration);
            _invalidSuspicionAmount = Mathf.Max(0f, _invalidSuspicionAmount);
        }

        public void Configure(
            string id,
            ClassificationType type,
            string displayName,
            float defaultDuration,
            StoreMerchandiseCategory category,
            bool allowsEmployeeArea,
            bool canBeCollectedByRecoveryCart,
            bool canBePlacedOnDisplay,
            float invalidSuspicionAmount,
            ClassificationDestinationType destination,
            Sprite icon = null)
        {
            _id = (id ?? string.Empty).Trim();
            _type = type;
            _displayName = (displayName ?? string.Empty).Trim();
            _defaultDuration = Mathf.Max(0f, defaultDuration);
            _category = category;
            _allowsEmployeeArea = allowsEmployeeArea;
            _canBeCollectedByRecoveryCart = canBeCollectedByRecoveryCart;
            _canBePlacedOnDisplay = canBePlacedOnDisplay;
            _invalidSuspicionAmount = Mathf.Max(0f, invalidSuspicionAmount);
            _destination = destination;
            _icon = icon;
        }
    }
}
