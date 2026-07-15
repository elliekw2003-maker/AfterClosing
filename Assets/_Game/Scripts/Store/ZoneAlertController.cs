using System;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    public sealed class ZoneAlertController : MonoBehaviour
    {
        [Header("Thresholds")]
        [SerializeField, Min(0.01f)] private float _verificationThreshold = 10f;
        [SerializeField, Min(0.02f)] private float _aisleLockdownThreshold = 25f;
        [SerializeField, Min(0.03f)] private float _inventoryMismatchThreshold = 50f;
        [SerializeField, Min(0.04f)] private float _fullSettlementThreshold = 100f;
        [SerializeField, Min(0f)] private float _hysteresis = 2f;
        [SerializeField, Min(0.04f)] private float _maximumScore = 120f;
        [SerializeField, Min(0f)] private float _decayPerSecond = 0.35f;
        [SerializeField] private bool _automaticTick = true;

        private ITimeSource _timeSource;
        private ZoneAlertModel _model;

        public event Action<ZoneAlertChange> AlertChanged;
        public event Action<AlertLevel> LevelChanged;
        public event Action<float> ScoreChanged;

        public bool IsInitialized => _model != null;
        public float Score => _model == null ? 0f : _model.Score;
        public AlertLevel Level => _model == null ? AlertLevel.Clear : _model.Level;
        public int ActiveIncidentCount => _model == null ? 0 : _model.ActiveIncidentCount;

        private void Awake()
        {
            if (_model == null)
            {
                Initialize(new UnityTimeSource(), _automaticTick);
            }
        }

        private void Update()
        {
            if (!_automaticTick || _timeSource == null || _timeSource.IsPaused)
            {
                return;
            }

            Publish(_model.AdvanceTo(_timeSource.ElapsedTime));
        }

        private void OnValidate()
        {
            _verificationThreshold = Mathf.Max(0.01f, _verificationThreshold);
            _aisleLockdownThreshold = Mathf.Max(
                _verificationThreshold + 0.01f,
                _aisleLockdownThreshold);
            _inventoryMismatchThreshold = Mathf.Max(
                _aisleLockdownThreshold + 0.01f,
                _inventoryMismatchThreshold);
            _fullSettlementThreshold = Mathf.Max(
                _inventoryMismatchThreshold + 0.01f,
                _fullSettlementThreshold);
            float smallestGap = Mathf.Min(
                _verificationThreshold,
                _aisleLockdownThreshold - _verificationThreshold,
                _inventoryMismatchThreshold - _aisleLockdownThreshold,
                _fullSettlementThreshold - _inventoryMismatchThreshold);
            _hysteresis = Mathf.Clamp(_hysteresis, 0f, Mathf.Max(0f, smallestGap - 0.001f));
            _maximumScore = Mathf.Max(_fullSettlementThreshold, _maximumScore);
            _decayPerSecond = Mathf.Max(0f, _decayPerSecond);
        }

        public void Configure(
            float verificationThreshold,
            float aisleLockdownThreshold,
            float inventoryMismatchThreshold,
            float fullSettlementThreshold,
            float hysteresis,
            float maximumScore,
            float decayPerSecond,
            ITimeSource timeSource = null,
            bool automaticTick = true)
        {
            _verificationThreshold = verificationThreshold;
            _aisleLockdownThreshold = aisleLockdownThreshold;
            _inventoryMismatchThreshold = inventoryMismatchThreshold;
            _fullSettlementThreshold = fullSettlementThreshold;
            _hysteresis = hysteresis;
            _maximumScore = maximumScore;
            _decayPerSecond = decayPerSecond;
            _automaticTick = automaticTick;
            OnValidate();
            Initialize(timeSource ?? new UnityTimeSource(), automaticTick);
        }

        public ZoneAlertChange AddSuspicion(float amount)
        {
            EnsureInitialized();
            ZoneAlertChange change = _model.AddScore(amount);
            Publish(change);
            return change;
        }

        public ZoneAlertChange OpenIncident(string sourceId, float scoreAmount)
        {
            EnsureInitialized();
            ZoneAlertChange change = _model.OpenIncident(sourceId, scoreAmount);
            Publish(change);
            return change;
        }

        public ZoneAlertChange CloseIncident(string sourceId)
        {
            EnsureInitialized();
            ZoneAlertChange change = _model.CloseIncident(sourceId);
            Publish(change);
            return change;
        }

        public bool IsIncidentOpen(string sourceId)
        {
            return _model != null && _model.IsIncidentOpen(sourceId);
        }

        public void AdvanceTo(double elapsedTime)
        {
            EnsureInitialized();
            Publish(_model.AdvanceTo(elapsedTime));
        }

        public void ForceLevel(AlertLevel level)
        {
            EnsureInitialized();
            double now = _timeSource == null ? 0d : _timeSource.ElapsedTime;
            _model.Reset(now);
            if (level != AlertLevel.Clear)
            {
                var thresholds = CreateThresholds();
                Publish(_model.AddScore(thresholds.GetEntryThreshold(level)));
            }
            else
            {
                AlertChanged?.Invoke(new ZoneAlertChange(
                    "debug_reset",
                    0f,
                    0f,
                    AlertLevel.Clear,
                    AlertLevel.Clear,
                    false,
                    false));
                ScoreChanged?.Invoke(0f);
                LevelChanged?.Invoke(AlertLevel.Clear);
            }
        }

        public void ResetAlert()
        {
            EnsureInitialized();
            AlertLevel previousLevel = _model.Level;
            float previousScore = _model.Score;
            double now = _timeSource == null ? 0d : _timeSource.ElapsedTime;
            _model.Reset(now);
            Publish(new ZoneAlertChange(
                "reset",
                previousScore,
                0f,
                previousLevel,
                AlertLevel.Clear,
                false,
                false));
        }

        private void Initialize(ITimeSource timeSource, bool automaticTick)
        {
            _timeSource = timeSource ?? throw new ArgumentNullException(nameof(timeSource));
            _automaticTick = automaticTick;
            _model = new ZoneAlertModel(
                CreateThresholds(),
                _maximumScore,
                _decayPerSecond,
                _timeSource.ElapsedTime);
        }

        private ZoneAlertThresholds CreateThresholds()
        {
            return new ZoneAlertThresholds(
                _verificationThreshold,
                _aisleLockdownThreshold,
                _inventoryMismatchThreshold,
                _fullSettlementThreshold,
                _hysteresis);
        }

        private void EnsureInitialized()
        {
            if (_model == null)
            {
                Initialize(new UnityTimeSource(), _automaticTick);
            }
        }

        private void Publish(ZoneAlertChange change)
        {
            if (!change.ScoreChanged && !change.LevelChanged &&
                !change.IncidentOpened && !change.IncidentClosed)
            {
                return;
            }

            AlertChanged?.Invoke(change);
            if (change.ScoreChanged)
            {
                ScoreChanged?.Invoke(change.CurrentScore);
            }
            if (change.LevelChanged)
            {
                LevelChanged?.Invoke(change.CurrentLevel);
            }
        }
    }
}
