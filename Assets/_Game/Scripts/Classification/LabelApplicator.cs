using System;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Classification
{
    [DisallowMultipleComponent]
    public sealed class LabelApplicator : MonoBehaviour
    {
        [SerializeField] private PlayerClassificationController _playerTarget;
        [SerializeField] private PlayerCarryController _carryController;
        [SerializeField] private ClassificationDefinition[] _availableLabels =
            Array.Empty<ClassificationDefinition>();
        [SerializeField] private int _selectedIndex;

        public event Action<ClassificationDefinition> SelectedLabelChanged;
        public event Action<IClassificationTarget, ClassificationDefinition, bool> LabelApplied;

        public ClassificationDefinition SelectedDefinition =>
            _availableLabels == null || _availableLabels.Length == 0
                ? null
                : _availableLabels[Mathf.Clamp(_selectedIndex, 0, _availableLabels.Length - 1)];
        public int SelectedIndex => _selectedIndex;
        public int AvailableLabelCount => _availableLabels == null ? 0 : _availableLabels.Length;

        private void OnValidate()
        {
            ClampSelection();
        }

        public void Configure(
            PlayerClassificationController playerTarget,
            PlayerCarryController carryController,
            ClassificationDefinition[] availableLabels,
            int selectedIndex = 0)
        {
            _playerTarget = playerTarget;
            _carryController = carryController;
            _availableLabels = availableLabels ?? Array.Empty<ClassificationDefinition>();
            _selectedIndex = selectedIndex;
            ClampSelection();
            SelectedLabelChanged?.Invoke(SelectedDefinition);
        }

        public ClassificationDefinition CycleSelection(int direction = 1)
        {
            if (_availableLabels == null || _availableLabels.Length == 0)
            {
                return null;
            }

            int step = direction < 0 ? -1 : 1;
            _selectedIndex = (_selectedIndex + step + _availableLabels.Length) %
                _availableLabels.Length;
            ClassificationDefinition selected = SelectedDefinition;
            SelectedLabelChanged?.Invoke(selected);
            return selected;
        }

        public bool TryApplySelected()
        {
            ClassificationDefinition definition = SelectedDefinition;
            IClassificationTarget target = ResolveTarget();
            bool applied = definition != null && target != null &&
                target.CanApplyClassification(definition) &&
                target.TryApplyClassification(definition);
            LabelApplied?.Invoke(target, definition, applied);
            return applied;
        }

        public IClassificationTarget ResolveTarget()
        {
            if (_carryController != null && _carryController.CurrentCarryable != null)
            {
                WorldItemClassificationController itemTarget =
                    _carryController.CurrentCarryable.GetComponent<WorldItemClassificationController>();
                if (itemTarget != null)
                {
                    return itemTarget;
                }
            }

            return _playerTarget;
        }

        private void ClampSelection()
        {
            int count = _availableLabels == null ? 0 : _availableLabels.Length;
            _selectedIndex = count == 0 ? 0 : Mathf.Clamp(_selectedIndex, 0, count - 1);
        }
    }
}
