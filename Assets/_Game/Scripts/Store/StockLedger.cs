using System;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    public sealed class StockLedger : MonoBehaviour
    {
        [SerializeField] private StockSlot[] _slots = Array.Empty<StockSlot>();
        [SerializeField] private StorePhaseDirector _phaseDirector;
        [SerializeField] private bool _automaticTick = true;

        private ITimeSource _timeSource;
        private StockLedgerModel _model;
        private bool _subscribed;

        public event Action<StockSlot, StockSlotEvaluation> SlotEvaluated;
        public event Action<int> MismatchCountChanged;

        public int SlotCount => _slots == null ? 0 : _slots.Length;
        public int ActiveMismatchCount { get; private set; }
        public bool IsInitialized => _model != null;
        public StorePhaseDirector PhaseDirector => _phaseDirector;

        private void Awake()
        {
            if (_model == null)
            {
                Initialize(new UnityTimeSource(), _automaticTick);
            }
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (!_automaticTick || _timeSource == null || _timeSource.IsPaused)
            {
                return;
            }

            EvaluateAll(_timeSource.ElapsedTime);
        }

        public void Configure(
            StockSlot[] slots,
            ITimeSource timeSource = null,
            bool automaticTick = true,
            StorePhaseDirector phaseDirector = null)
        {
            Unsubscribe();
            _slots = slots ?? Array.Empty<StockSlot>();
            _phaseDirector = phaseDirector;
            Initialize(timeSource ?? new UnityTimeSource(), automaticTick);
            Subscribe();
        }

        public void EvaluateNow()
        {
            EnsureInitialized();
            EvaluateAll(_timeSource.ElapsedTime);
        }

        public void EvaluateAll(double elapsedTime)
        {
            EnsureInitialized();
            int previousMismatchCount = ActiveMismatchCount;
            int mismatchCount = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                StockSlot slot = _slots[i];
                if (slot == null)
                {
                    continue;
                }

                string sourceId = slot.SourceId;
                if (!_model.Contains(sourceId))
                {
                    _model.Register(sourceId, slot.GraceDuration);
                }

                StockSlotEvaluation evaluation = _model.Evaluate(
                    sourceId,
                    slot.CreateObservation(),
                    elapsedTime);
                slot.ApplyEvaluation(evaluation);
                ReconcileAlert(slot, evaluation);
                if (evaluation.CurrentState == StockEntryState.Mismatched)
                {
                    mismatchCount++;
                }
                SlotEvaluated?.Invoke(slot, evaluation);
            }

            ActiveMismatchCount = mismatchCount;
            if (previousMismatchCount != ActiveMismatchCount)
            {
                MismatchCountChanged?.Invoke(ActiveMismatchCount);
            }
        }

        public StockEntryState GetState(StockSlot slot)
        {
            EnsureInitialized();
            return slot == null || !_model.TryGetState(slot.SourceId, out StockEntryState state)
                ? StockEntryState.InSlot
                : state;
        }

        private void Initialize(ITimeSource timeSource, bool automaticTick)
        {
            _timeSource = timeSource ?? throw new ArgumentNullException(nameof(timeSource));
            _automaticTick = automaticTick;
            _model = new StockLedgerModel();
            ActiveMismatchCount = 0;
            if (_slots == null)
            {
                _slots = Array.Empty<StockSlot>();
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                StockSlot slot = _slots[i];
                if (slot != null)
                {
                    _model.Register(slot.SourceId, slot.GraceDuration);
                }
            }
        }

        private void EnsureInitialized()
        {
            if (_model == null)
            {
                Initialize(new UnityTimeSource(), _automaticTick);
            }
        }

        private void Subscribe()
        {
            if (_subscribed || _phaseDirector == null)
            {
                return;
            }

            _phaseDirector.PhaseChanged += HandlePhaseChanged;
            _phaseDirector.PhaseReapplied += HandlePhaseReapplied;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            if (_phaseDirector != null)
            {
                _phaseDirector.PhaseChanged -= HandlePhaseChanged;
                _phaseDirector.PhaseReapplied -= HandlePhaseReapplied;
            }
            _subscribed = false;
        }

        private void HandlePhaseChanged(StorePhaseChange change)
        {
            EvaluateNow();
        }

        private void HandlePhaseReapplied(StoreClockSnapshot snapshot)
        {
            EvaluateNow();
        }

        private bool IsSettlementActive()
        {
            if (_phaseDirector == null)
            {
                return false;
            }

            StorePhase phase = _phaseDirector.CurrentPhase;
            return phase == StorePhase.Closed || phase == StorePhase.Settlement;
        }

        private void ReconcileAlert(StockSlot slot, StockSlotEvaluation evaluation)
        {
            ZoneAlertController alert = slot.AlertController;
            if (alert == null)
            {
                return;
            }

            bool shouldBeOpen = IsSettlementActive() &&
                evaluation.CurrentState == StockEntryState.Mismatched;
            bool isOpen = alert.IsIncidentOpen(evaluation.SourceId);
            if (shouldBeOpen && !isOpen)
            {
                alert.OpenIncident(evaluation.SourceId, slot.MismatchAlertScore);
            }
            else if (!shouldBeOpen && isOpen)
            {
                alert.CloseIncident(evaluation.SourceId);
            }
        }
    }
}
