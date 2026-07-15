using System;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Items;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class StockSlot : MonoBehaviour
    {
        [SerializeField] private string _slotId = string.Empty;
        [SerializeField] private ItemDefinition _expectedDefinition;
        [SerializeField] private WorldItem _trackedItem;
        [SerializeField] private WorldItemClassificationController _itemClassification;
        [SerializeField] private BoxCollider _trigger;
        [SerializeField, Min(0f)] private float _graceDuration = 10f;
        [SerializeField, Min(0f)] private float _mismatchAlertScore = 50f;
        [SerializeField] private ZoneAlertController _alertController;

        public event Action<StockSlotEvaluation> EvaluationChanged;

        public string SlotId => _slotId;
        public string SourceId => "stock_slot_" + _slotId + "_" +
            (_trackedItem == null ? "missing" : _trackedItem.InstanceId);
        public ItemDefinition ExpectedDefinition => _expectedDefinition;
        public WorldItem TrackedItem => _trackedItem;
        public WorldItemClassificationController ItemClassification => _itemClassification;
        public BoxCollider Trigger => _trigger;
        public float GraceDuration => _graceDuration;
        public float MismatchAlertScore => _mismatchAlertScore;
        public ZoneAlertController AlertController => _alertController;
        public StockSlotEvaluation LastEvaluation { get; private set; }

        private void Reset()
        {
            _trigger = GetComponent<BoxCollider>();
            _trigger.isTrigger = true;
        }

        private void OnValidate()
        {
            _slotId = (_slotId ?? string.Empty).Trim();
            _graceDuration = Mathf.Max(0f, _graceDuration);
            _mismatchAlertScore = Mathf.Max(0f, _mismatchAlertScore);
            if (_trigger == null)
            {
                _trigger = GetComponent<BoxCollider>();
            }
            if (_trigger != null)
            {
                _trigger.isTrigger = true;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_trigger == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = _trigger.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(_trigger.center, _trigger.size);
            Gizmos.matrix = previous;
        }

        public void Configure(
            string slotId,
            ItemDefinition expectedDefinition,
            WorldItem trackedItem,
            WorldItemClassificationController itemClassification,
            BoxCollider trigger,
            float graceDuration,
            float mismatchAlertScore,
            ZoneAlertController alertController)
        {
            _slotId = (slotId ?? string.Empty).Trim();
            _expectedDefinition = expectedDefinition;
            _trackedItem = trackedItem;
            _itemClassification = itemClassification;
            _trigger = trigger == null ? GetComponent<BoxCollider>() : trigger;
            _graceDuration = Mathf.Max(0f, graceDuration);
            _mismatchAlertScore = Mathf.Max(0f, mismatchAlertScore);
            _alertController = alertController;
            if (_trigger != null)
            {
                _trigger.isTrigger = true;
            }
        }

        public StockObservation CreateObservation()
        {
            if (_trackedItem == null)
            {
                return StockObservation.Unauthorized;
            }

            bool expectedInstance = _expectedDefinition == null ||
                ReferenceEquals(_trackedItem.Definition, _expectedDefinition);
            bool inside = expectedInstance && IsPointInsideTrigger(_trackedItem.transform.position);
            bool authorizedReturn = _itemClassification != null &&
                _itemClassification.IsAuthorizedReturn;
            return new StockObservation(inside, authorizedReturn, _trackedItem.IsInstalled);
        }

        public bool IsPointInsideTrigger(Vector3 worldPosition)
        {
            if (_trigger == null || !_trigger.enabled || !_trigger.gameObject.activeInHierarchy)
            {
                return false;
            }

            Vector3 closest = _trigger.ClosestPoint(worldPosition);
            return (closest - worldPosition).sqrMagnitude <= 0.000001f;
        }

        public void ApplyEvaluation(StockSlotEvaluation evaluation)
        {
            if (evaluation.SourceId != SourceId)
            {
                return;
            }

            StockSlotEvaluation previous = LastEvaluation;
            LastEvaluation = evaluation;
            if (previous.CurrentState != evaluation.CurrentState ||
                evaluation.MismatchOpened || evaluation.MismatchClosed)
            {
                EvaluationChanged?.Invoke(evaluation);
            }
        }
    }
}
