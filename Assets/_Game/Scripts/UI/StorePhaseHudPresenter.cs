using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Store;
using TMPro;
using UnityEngine;

namespace AfterClosing.UI
{
    [DisallowMultipleComponent]
    public sealed class StorePhaseHudPresenter : MonoBehaviour
    {
        [SerializeField] private StorePhaseDirector _director;
        [SerializeField] private TMP_Text _phaseLabel;
        [SerializeField] private TMP_Text _timerLabel;

        private StorePhaseDirector _subscribedDirector;
        private int _lastDisplayedSeconds = -1;
        private StorePhase _lastDisplayedPhase = (StorePhase)(-1);

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            Refresh(_director == null
                ? new StoreClockSnapshot(StorePhase.Open, 0d, 0d)
                : _director.Snapshot,
                true);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(
            StorePhaseDirector director,
            TMP_Text phaseLabel,
            TMP_Text timerLabel)
        {
            if (director == null)
            {
                throw new ArgumentNullException(nameof(director));
            }

            Unsubscribe();
            _director = director;
            _phaseLabel = phaseLabel;
            _timerLabel = timerLabel;
            Subscribe();

            if (Application.isPlaying)
            {
                Refresh(_director.Snapshot, true);
            }
        }

        public void Refresh(StoreClockSnapshot snapshot, bool force = false)
        {
            if (_phaseLabel != null && (force || snapshot.Phase != _lastDisplayedPhase))
            {
                _phaseLabel.text = GetPhaseText(snapshot.Phase);
                _lastDisplayedPhase = snapshot.Phase;
            }

            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)snapshot.RemainingInPhase));
            if (_timerLabel != null && (force || seconds != _lastDisplayedSeconds))
            {
                int minutes = seconds / 60;
                int remainder = seconds % 60;
                _timerLabel.text = minutes.ToString("00") + ":" + remainder.ToString("00");
                _lastDisplayedSeconds = seconds;
            }
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _director == null || _subscribedDirector == _director)
            {
                return;
            }

            Unsubscribe();
            _director.ClockUpdated += HandleClockUpdated;
            _director.PhaseChanged += HandlePhaseChanged;
            _director.PhaseReapplied += HandlePhaseReapplied;
            _subscribedDirector = _director;
        }

        private void Unsubscribe()
        {
            if (_subscribedDirector == null)
            {
                return;
            }

            _subscribedDirector.ClockUpdated -= HandleClockUpdated;
            _subscribedDirector.PhaseChanged -= HandlePhaseChanged;
            _subscribedDirector.PhaseReapplied -= HandlePhaseReapplied;
            _subscribedDirector = null;
        }

        private void HandleClockUpdated(StoreClockSnapshot snapshot)
        {
            Refresh(snapshot);
        }

        private void HandlePhaseChanged(StorePhaseChange change)
        {
            if (_director != null)
            {
                Refresh(_director.Snapshot, true);
            }
        }

        private void HandlePhaseReapplied(StoreClockSnapshot snapshot)
        {
            Refresh(snapshot, true);
        }

        private static string GetPhaseText(StorePhase phase)
        {
            switch (phase)
            {
                case StorePhase.Open:
                    return "STORE OPEN";
                case StorePhase.ClosingWarning:
                    return "CLOSING SOON";
                case StorePhase.Closed:
                    return "STORE CLOSED";
                case StorePhase.Settlement:
                    return "NIGHT SETTLEMENT";
                case StorePhase.MissionComplete:
                    return "MISSION COMPLETE";
                case StorePhase.MissionFailed:
                    return "MISSION FAILED";
                default:
                    return phase.ToString();
            }
        }
    }
}
