using System;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DefaultExecutionOrder(-900)]
    [DisallowMultipleComponent]
    public sealed class StoreScheduleEventDispatcher : MonoBehaviour
    {
        [SerializeField] private StorePhaseDirector _director;
        [SerializeField] private StoreScheduleDefinition _schedule;

        private bool[] _announcementFired = Array.Empty<bool>();
        private bool[] _lightingFired = Array.Empty<bool>();
        private bool[] _deviceFired = Array.Empty<bool>();
        private bool[] _aiFired = Array.Empty<bool>();
        private int[] _announcementOrder = Array.Empty<int>();
        private int[] _lightingOrder = Array.Empty<int>();
        private int[] _deviceOrder = Array.Empty<int>();
        private int[] _aiOrder = Array.Empty<int>();
        private StorePhaseDirector _subscribedDirector;
        private bool _hasStarted;

        public event Action<StoreAnnouncementCueDefinition> AnnouncementCueTriggered;
        public event Action<StoreLightingCueDefinition> LightingCueTriggered;
        public event Action<StoreDeviceCueDefinition> DeviceCueTriggered;
        public event Action<StoreAiActivationCueDefinition> AiActivationCueTriggered;

        public StorePhaseDirector Director => _director;
        public StoreScheduleDefinition Schedule => _schedule;

        private void OnEnable()
        {
            Subscribe();
            if (Application.isPlaying && _hasStarted)
            {
                ResetAndReplayCurrentState();
            }
        }

        private void Start()
        {
            _hasStarted = true;
            ResetAndReplayCurrentState();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(StorePhaseDirector director, StoreScheduleDefinition schedule)
        {
            if (director == null)
            {
                throw new ArgumentNullException(nameof(director));
            }

            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            Unsubscribe();
            _director = director;
            _schedule = schedule;
            ResizeFiredState();
            Subscribe();

            if (Application.isPlaying)
            {
                ResetAndReplayCurrentState();
            }
        }

        public void ResetAndReplayCurrentState()
        {
            if (_director == null || _schedule == null)
            {
                return;
            }

            ResizeFiredState();
            ClearFiredState();
            EvaluateAt(_director.CurrentPhase, _director.ElapsedInPhase);
        }

        public bool TryGetDeviceState(string channel, out bool active)
        {
            active = false;
            if (_director == null || _schedule == null || string.IsNullOrWhiteSpace(channel))
            {
                return false;
            }

            bool found = false;
            for (int orderIndex = 0; orderIndex < _deviceOrder.Length; orderIndex++)
            {
                int i = _deviceOrder[orderIndex];
                StoreDeviceCueDefinition cue = _schedule.DeviceCues[i];
                if (cue == null || cue.Phase != _director.CurrentPhase ||
                    cue.TimeFromPhaseStart > _director.ElapsedInPhase ||
                    !string.Equals(cue.Channel, channel, StringComparison.Ordinal))
                {
                    continue;
                }

                active = cue.Active;
                found = true;
            }

            return found;
        }

        public bool TryGetLatestLightingCue(out StoreLightingCueDefinition result)
        {
            result = null;
            if (_director == null || _schedule == null)
            {
                return false;
            }

            for (int orderIndex = 0; orderIndex < _lightingOrder.Length; orderIndex++)
            {
                int i = _lightingOrder[orderIndex];
                StoreLightingCueDefinition cue = _schedule.LightingCues[i];
                if (cue != null && cue.Phase == _director.CurrentPhase &&
                    cue.TimeFromPhaseStart <= _director.ElapsedInPhase)
                {
                    result = cue;
                }
            }

            return result != null;
        }

        public bool TryGetAiState(string channel, out bool active)
        {
            active = false;
            if (_director == null || _schedule == null || string.IsNullOrWhiteSpace(channel))
            {
                return false;
            }

            bool found = false;
            for (int orderIndex = 0; orderIndex < _aiOrder.Length; orderIndex++)
            {
                int i = _aiOrder[orderIndex];
                StoreAiActivationCueDefinition cue = _schedule.AiActivationCues[i];
                if (cue == null || cue.Phase != _director.CurrentPhase ||
                    cue.TimeFromPhaseStart > _director.ElapsedInPhase ||
                    !string.Equals(cue.Channel, channel, StringComparison.Ordinal))
                {
                    continue;
                }

                active = cue.Active;
                found = true;
            }

            return found;
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _director == null || _subscribedDirector == _director)
            {
                return;
            }

            Unsubscribe();
            _director.PhaseChanged += HandlePhaseChanged;
            _director.PhaseProgressed += HandlePhaseProgressed;
            _director.PhaseReapplied += HandlePhaseReapplied;
            _subscribedDirector = _director;
        }

        private void Unsubscribe()
        {
            if (_subscribedDirector == null)
            {
                return;
            }

            _subscribedDirector.PhaseChanged -= HandlePhaseChanged;
            _subscribedDirector.PhaseProgressed -= HandlePhaseProgressed;
            _subscribedDirector.PhaseReapplied -= HandlePhaseReapplied;
            _subscribedDirector = null;
        }

        private void HandlePhaseChanged(StorePhaseChange change)
        {
            if (change.WasForced)
            {
                ClearFiredState();
            }

            EvaluateAt(change.CurrentPhase, 0d);
        }

        private void HandlePhaseProgressed(StorePhaseProgress progress)
        {
            EvaluateRange(progress);
        }

        private void HandlePhaseReapplied(StoreClockSnapshot snapshot)
        {
            ClearFiredState();
            EvaluateAt(snapshot.Phase, snapshot.ElapsedInPhase);
        }

        private void EvaluateAt(StorePhase phase, double elapsed)
        {
            EvaluateAnnouncements(phase, 0d, elapsed);
            EvaluateLighting(phase, 0d, elapsed);
            EvaluateDevices(phase, 0d, elapsed);
            EvaluateAi(phase, 0d, elapsed);
        }

        private void EvaluateRange(StorePhaseProgress progress)
        {
            EvaluateAnnouncements(progress.Phase, progress.PreviousElapsed, progress.CurrentElapsed);
            EvaluateLighting(progress.Phase, progress.PreviousElapsed, progress.CurrentElapsed);
            EvaluateDevices(progress.Phase, progress.PreviousElapsed, progress.CurrentElapsed);
            EvaluateAi(progress.Phase, progress.PreviousElapsed, progress.CurrentElapsed);
        }

        private void EvaluateAnnouncements(StorePhase phase, double from, double to)
        {
            for (int orderIndex = 0; orderIndex < _announcementOrder.Length; orderIndex++)
            {
                int i = _announcementOrder[orderIndex];
                StoreAnnouncementCueDefinition cue = _schedule.AnnouncementCues[i];
                if (_announcementFired[i] || cue == null || cue.Phase != phase ||
                    cue.TimeFromPhaseStart < from - 0.000001d ||
                    cue.TimeFromPhaseStart > to + 0.000001d)
                {
                    continue;
                }

                _announcementFired[i] = true;
                AnnouncementCueTriggered?.Invoke(cue);
            }
        }

        private void EvaluateLighting(StorePhase phase, double from, double to)
        {
            for (int orderIndex = 0; orderIndex < _lightingOrder.Length; orderIndex++)
            {
                int i = _lightingOrder[orderIndex];
                StoreLightingCueDefinition cue = _schedule.LightingCues[i];
                if (_lightingFired[i] || cue == null || cue.Phase != phase ||
                    cue.TimeFromPhaseStart < from - 0.000001d ||
                    cue.TimeFromPhaseStart > to + 0.000001d)
                {
                    continue;
                }

                _lightingFired[i] = true;
                LightingCueTriggered?.Invoke(cue);
            }
        }

        private void EvaluateDevices(StorePhase phase, double from, double to)
        {
            for (int orderIndex = 0; orderIndex < _deviceOrder.Length; orderIndex++)
            {
                int i = _deviceOrder[orderIndex];
                StoreDeviceCueDefinition cue = _schedule.DeviceCues[i];
                if (_deviceFired[i] || cue == null || cue.Phase != phase ||
                    cue.TimeFromPhaseStart < from - 0.000001d ||
                    cue.TimeFromPhaseStart > to + 0.000001d)
                {
                    continue;
                }

                _deviceFired[i] = true;
                DeviceCueTriggered?.Invoke(cue);
            }
        }

        private void EvaluateAi(StorePhase phase, double from, double to)
        {
            for (int orderIndex = 0; orderIndex < _aiOrder.Length; orderIndex++)
            {
                int i = _aiOrder[orderIndex];
                StoreAiActivationCueDefinition cue = _schedule.AiActivationCues[i];
                if (_aiFired[i] || cue == null || cue.Phase != phase ||
                    cue.TimeFromPhaseStart < from - 0.000001d ||
                    cue.TimeFromPhaseStart > to + 0.000001d)
                {
                    continue;
                }

                _aiFired[i] = true;
                AiActivationCueTriggered?.Invoke(cue);
            }
        }

        private void ResizeFiredState()
        {
            if (_schedule == null)
            {
                _announcementFired = Array.Empty<bool>();
                _lightingFired = Array.Empty<bool>();
                _deviceFired = Array.Empty<bool>();
                _aiFired = Array.Empty<bool>();
                _announcementOrder = Array.Empty<int>();
                _lightingOrder = Array.Empty<int>();
                _deviceOrder = Array.Empty<int>();
                _aiOrder = Array.Empty<int>();
                return;
            }

            _announcementFired = new bool[_schedule.AnnouncementCues.Count];
            _lightingFired = new bool[_schedule.LightingCues.Count];
            _deviceFired = new bool[_schedule.DeviceCues.Count];
            _aiFired = new bool[_schedule.AiActivationCues.Count];
            _announcementOrder = CreateIndexOrder(_schedule.AnnouncementCues.Count);
            _lightingOrder = CreateIndexOrder(_schedule.LightingCues.Count);
            _deviceOrder = CreateIndexOrder(_schedule.DeviceCues.Count);
            _aiOrder = CreateIndexOrder(_schedule.AiActivationCues.Count);
            Array.Sort(_announcementOrder, CompareAnnouncementIndices);
            Array.Sort(_lightingOrder, CompareLightingIndices);
            Array.Sort(_deviceOrder, CompareDeviceIndices);
            Array.Sort(_aiOrder, CompareAiIndices);
        }

        private void ClearFiredState()
        {
            Array.Clear(_announcementFired, 0, _announcementFired.Length);
            Array.Clear(_lightingFired, 0, _lightingFired.Length);
            Array.Clear(_deviceFired, 0, _deviceFired.Length);
            Array.Clear(_aiFired, 0, _aiFired.Length);
        }

        private int CompareAnnouncementIndices(int left, int right)
        {
            StoreAnnouncementCueDefinition a = _schedule.AnnouncementCues[left];
            StoreAnnouncementCueDefinition b = _schedule.AnnouncementCues[right];
            return CompareCueOrder(
                a == null ? StorePhase.Open : a.Phase,
                a == null ? 0f : a.TimeFromPhaseStart,
                left,
                b == null ? StorePhase.Open : b.Phase,
                b == null ? 0f : b.TimeFromPhaseStart,
                right);
        }

        private int CompareLightingIndices(int left, int right)
        {
            StoreLightingCueDefinition a = _schedule.LightingCues[left];
            StoreLightingCueDefinition b = _schedule.LightingCues[right];
            return CompareCueOrder(
                a == null ? StorePhase.Open : a.Phase,
                a == null ? 0f : a.TimeFromPhaseStart,
                left,
                b == null ? StorePhase.Open : b.Phase,
                b == null ? 0f : b.TimeFromPhaseStart,
                right);
        }

        private int CompareDeviceIndices(int left, int right)
        {
            StoreDeviceCueDefinition a = _schedule.DeviceCues[left];
            StoreDeviceCueDefinition b = _schedule.DeviceCues[right];
            return CompareCueOrder(
                a == null ? StorePhase.Open : a.Phase,
                a == null ? 0f : a.TimeFromPhaseStart,
                left,
                b == null ? StorePhase.Open : b.Phase,
                b == null ? 0f : b.TimeFromPhaseStart,
                right);
        }

        private int CompareAiIndices(int left, int right)
        {
            StoreAiActivationCueDefinition a = _schedule.AiActivationCues[left];
            StoreAiActivationCueDefinition b = _schedule.AiActivationCues[right];
            return CompareCueOrder(
                a == null ? StorePhase.Open : a.Phase,
                a == null ? 0f : a.TimeFromPhaseStart,
                left,
                b == null ? StorePhase.Open : b.Phase,
                b == null ? 0f : b.TimeFromPhaseStart,
                right);
        }

        private static int CompareCueOrder(
            StorePhase phaseA,
            float timeA,
            int indexA,
            StorePhase phaseB,
            float timeB,
            int indexB)
        {
            int phaseComparison = phaseA.CompareTo(phaseB);
            if (phaseComparison != 0)
            {
                return phaseComparison;
            }

            int timeComparison = timeA.CompareTo(timeB);
            return timeComparison != 0 ? timeComparison : indexA.CompareTo(indexB);
        }

        private static int[] CreateIndexOrder(int count)
        {
            var result = new int[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = i;
            }

            return result;
        }
    }
}
