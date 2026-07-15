using AfterClosing.Core.Identification;
using UnityEngine;

namespace AfterClosing.Gameplay.Items
{
    [CreateAssetMenu(
        fileName = "ItemDefinition",
        menuName = "After Closing/Items/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject, IIdentifiedAsset
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] private Sprite _icon;
        [SerializeField] private ItemSizeClass _sizeClass = ItemSizeClass.Small;
        [SerializeField, Min(0f)] private float _visualMass = 1f;
        [SerializeField] private ItemCategory _category = ItemCategory.Miscellaneous;
        [SerializeField] private bool _canEnterInventory = true;
        [SerializeField] private bool _canReceiveLabel = true;
        [SerializeField] private bool _isMissionItem;
        [SerializeField] private GameObject _worldPrefab;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public ItemSizeClass SizeClass => _sizeClass;
        public float VisualMass => _visualMass;
        public ItemCategory Category => _category;
        public bool CanEnterInventory => _canEnterInventory;
        public bool CanReceiveLabel => _canReceiveLabel;
        public bool IsMissionItem => _isMissionItem;
        public GameObject WorldPrefab => _worldPrefab;

        private void OnValidate()
        {
            _id = (_id ?? string.Empty).Trim();
            _displayName = (_displayName ?? string.Empty).Trim();
            _visualMass = Mathf.Max(0f, _visualMass);
        }

        public void Configure(
            string id,
            string displayName,
            ItemSizeClass sizeClass,
            float visualMass,
            ItemCategory category,
            bool canEnterInventory,
            bool canReceiveLabel,
            bool isMissionItem,
            GameObject worldPrefab = null)
        {
            _id = (id ?? string.Empty).Trim();
            _displayName = (displayName ?? string.Empty).Trim();
            _sizeClass = sizeClass;
            _visualMass = Mathf.Max(0f, visualMass);
            _category = category;
            _canEnterInventory = canEnterInventory;
            _canReceiveLabel = canReceiveLabel;
            _isMissionItem = isMissionItem;
            _worldPrefab = worldPrefab;
        }

        public void AssignWorldPrefab(GameObject worldPrefab)
        {
            _worldPrefab = worldPrefab;
        }
    }
}
