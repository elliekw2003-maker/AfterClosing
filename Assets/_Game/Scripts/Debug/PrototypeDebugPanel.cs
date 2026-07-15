using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Store;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterClosing.Gameplay.Debugging
{
    [DisallowMultipleComponent]
    public sealed class PrototypeDebugPanel : MonoBehaviour
    {
        private const int EventCapacity = 8;

        [SerializeField] private StorePhaseDirector _director;
        [SerializeField] private StoreAnnouncementController _announcementController;
        [SerializeField] private bool _visible = true;
        [SerializeField] private PlayerClassificationController _classificationController;
        [SerializeField] private LabelApplicator _labelApplicator;
        [SerializeField] private ZoneAlertController _alertController;
        [SerializeField] private StockLedger _stockLedger;

        private readonly string[] _recentEvents = new string[EventCapacity];
        private StorePhaseDirector _subscribedDirector;
        private StoreAnnouncementController _subscribedAnnouncements;
        private int _eventCount;
        private int _eventWriteIndex;

        public bool Visible => _visible;
        public int RecentEventCount => _eventCount;

        private void OnEnable()
        {
            Subscribe();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                _visible = !_visible;
            }
#endif
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(
            StorePhaseDirector director,
            StoreAnnouncementController announcementController)
        {
            if (director == null)
            {
                throw new ArgumentNullException(nameof(director));
            }

            Unsubscribe();
            _director = director;
            _announcementController = announcementController;
            Subscribe();
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
        }

        public void ConfigureRules(
            PlayerClassificationController classificationController,
            LabelApplicator labelApplicator,
            ZoneAlertController alertController,
            StockLedger stockLedger)
        {
            _classificationController = classificationController;
            _labelApplicator = labelApplicator;
            _alertController = alertController;
            _stockLedger = stockLedger;
        }

        public void ForcePhase(StorePhase phase)
        {
            _director?.ForcePhase(phase);
        }

        public void RestartSchedule()
        {
            _director?.RestartSchedule();
        }

        public void SetClockMultiplier(float multiplier)
        {
            _director?.SetDebugTimeMultiplier(multiplier);
            AddEvent("Clock multiplier: " + multiplier.ToString("0.#") + "x");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!_visible || _director == null)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(16f, 110f, 285f, 310f), GUI.skin.box);
            GUILayout.Label("After Closing — Store Debug (F1)");
            StoreClockSnapshot snapshot = _director.Snapshot;
            GUILayout.Label(
                snapshot.Phase + "  " +
                snapshot.RemainingInPhase.ToString("0.0") + "s  " +
                _director.DebugTimeMultiplier.ToString("0.#") + "x");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Open"))
            {
                ForcePhase(StorePhase.Open);
            }

            if (GUILayout.Button("Warning"))
            {
                ForcePhase(StorePhase.ClosingWarning);
            }

            if (GUILayout.Button("Closed"))
            {
                ForcePhase(StorePhase.Closed);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1x"))
            {
                SetClockMultiplier(1f);
            }

            if (GUILayout.Button("5x"))
            {
                SetClockMultiplier(5f);
            }

            if (GUILayout.Button("20x"))
            {
                SetClockMultiplier(20f);
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Restart Schedule"))
            {
                RestartSchedule();
            }

            GUILayout.Space(6f);
            GUILayout.Label("Recent events");
            for (int i = 0; i < _eventCount; i++)
            {
                int index = (_eventWriteIndex - _eventCount + i + EventCapacity) % EventCapacity;
                GUILayout.Label("• " + _recentEvents[index]);
            }

            GUILayout.EndArea();

            if (_classificationController != null || _alertController != null)
            {
                GUILayout.BeginArea(new Rect(310f, 110f, 330f, 310f), GUI.skin.box);
                GUILayout.Label("After Closing — Rules Debug");
                if (_classificationController != null)
                {
                    GUILayout.Label(
                        "Classification: " +
                        _classificationController.CurrentClassification.Type +
                        " / " +
                        (_classificationController.CurrentScanResult.IsValid
                            ? "VALID"
                            : _classificationController.CurrentScanResult.FailureReasons.ToString()));
                    GUILayout.Label(
                        "Selected: " +
                        (_labelApplicator == null || _labelApplicator.SelectedDefinition == null
                            ? "None"
                            : _labelApplicator.SelectedDefinition.DisplayName));
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Cycle Label"))
                    {
                        _labelApplicator?.CycleSelection();
                    }
                    if (GUILayout.Button("Apply"))
                    {
                        _labelApplicator?.TryApplySelected();
                    }
                    if (GUILayout.Button("Clear"))
                    {
                        _classificationController.ClearClassification();
                    }
                    GUILayout.EndHorizontal();
                }

                if (_alertController != null)
                {
                    GUILayout.Label(
                        "Alert: " + _alertController.Level + " / " +
                        _alertController.Score.ToString("0.0") +
                        "  Incidents: " + _alertController.ActiveIncidentCount);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("+12"))
                    {
                        _alertController.AddSuspicion(12f);
                    }
                    if (GUILayout.Button("Mismatch"))
                    {
                        _alertController.ForceLevel(AlertLevel.InventoryMismatch);
                    }
                    if (GUILayout.Button("Reset Alert"))
                    {
                        _alertController.ResetAlert();
                    }
                    GUILayout.EndHorizontal();
                }

                if (_stockLedger != null)
                {
                    GUILayout.Label("Stock mismatches: " + _stockLedger.ActiveMismatchCount);
                    if (GUILayout.Button("Recheck Ledger"))
                    {
                        _stockLedger.EvaluateNow();
                    }
                }
                GUILayout.EndArea();
            }
        }
#endif

        private void Subscribe()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_director != null && _subscribedDirector != _director)
            {
                if (_subscribedDirector != null)
                {
                    _subscribedDirector.PhaseChanged -= HandlePhaseChanged;
                }

                _director.PhaseChanged += HandlePhaseChanged;
                _subscribedDirector = _director;
            }

            if (_announcementController != null &&
                _subscribedAnnouncements != _announcementController)
            {
                if (_subscribedAnnouncements != null)
                {
                    _subscribedAnnouncements.AnnouncementRaised -= HandleAnnouncement;
                }

                _announcementController.AnnouncementRaised += HandleAnnouncement;
                _subscribedAnnouncements = _announcementController;
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedDirector != null)
            {
                _subscribedDirector.PhaseChanged -= HandlePhaseChanged;
                _subscribedDirector = null;
            }

            if (_subscribedAnnouncements != null)
            {
                _subscribedAnnouncements.AnnouncementRaised -= HandleAnnouncement;
                _subscribedAnnouncements = null;
            }
        }

        private void HandlePhaseChanged(StorePhaseChange change)
        {
            AddEvent(change.PreviousPhase + " → " + change.CurrentPhase);
        }

        private void HandleAnnouncement(StoreAnnouncementMessage message)
        {
            AddEvent("Announcement: " + message.Id);
        }

        private void AddEvent(string message)
        {
            _recentEvents[_eventWriteIndex] = message ?? string.Empty;
            _eventWriteIndex = (_eventWriteIndex + 1) % EventCapacity;
            _eventCount = Mathf.Min(_eventCount + 1, EventCapacity);
        }
    }
}
