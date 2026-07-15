using System;
using System.Collections.Generic;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [Serializable]
    public sealed class StoreAnnouncementCueDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private StorePhase _phase = StorePhase.Open;
        [SerializeField, Min(0f)] private float _timeFromPhaseStart;
        [SerializeField, TextArea(2, 4)] private string _subtitle = string.Empty;
        [SerializeField, Min(0.1f)] private float _displayDuration = 3f;
        [SerializeField] private AudioClip _audioClip;

        public string Id => _id;
        public StorePhase Phase => _phase;
        public float TimeFromPhaseStart => _timeFromPhaseStart;
        public string Subtitle => _subtitle;
        public float DisplayDuration => _displayDuration;
        public AudioClip AudioClip => _audioClip;

        public void Configure(
            string id,
            StorePhase phase,
            float timeFromPhaseStart,
            string subtitle,
            float displayDuration,
            AudioClip audioClip = null)
        {
            _id = id == null ? string.Empty : id.Trim();
            _phase = phase;
            _timeFromPhaseStart = timeFromPhaseStart;
            _subtitle = subtitle ?? string.Empty;
            _displayDuration = displayDuration;
            _audioClip = audioClip;
            Sanitize(float.PositiveInfinity);
        }

        internal void Sanitize(float maximumTime)
        {
            _id = _id == null ? string.Empty : _id.Trim();
            _subtitle = _subtitle ?? string.Empty;
            _timeFromPhaseStart = Mathf.Clamp(
                SanitizeFinite(_timeFromPhaseStart, 0f),
                0f,
                maximumTime);
            _displayDuration = Mathf.Max(0.1f, SanitizeFinite(_displayDuration, 3f));
        }

        private static float SanitizeFinite(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }
    }

    [Serializable]
    public sealed class StoreLightingCueDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private StorePhase _phase = StorePhase.Open;
        [SerializeField, Min(0f)] private float _timeFromPhaseStart;
        [SerializeField, Min(0f)] private float _keyLightMultiplier = 1f;
        [SerializeField, Min(0f)] private float _aisleLightMultiplier = 1f;
        [SerializeField] private bool _emergencyLightsActive;
        [SerializeField, Min(0f)] private float _transitionDuration = 1f;
        [SerializeField] private Color _ambientSky = new Color(0.25f, 0.32f, 0.42f);
        [SerializeField] private Color _ambientEquator = new Color(0.16f, 0.18f, 0.22f);
        [SerializeField] private Color _ambientGround = new Color(0.08f, 0.09f, 0.11f);

        public string Id => _id;
        public StorePhase Phase => _phase;
        public float TimeFromPhaseStart => _timeFromPhaseStart;
        public float KeyLightMultiplier => _keyLightMultiplier;
        public float AisleLightMultiplier => _aisleLightMultiplier;
        public bool EmergencyLightsActive => _emergencyLightsActive;
        public float TransitionDuration => _transitionDuration;
        public Color AmbientSky => _ambientSky;
        public Color AmbientEquator => _ambientEquator;
        public Color AmbientGround => _ambientGround;

        public void Configure(
            string id,
            StorePhase phase,
            float timeFromPhaseStart,
            float keyLightMultiplier,
            float aisleLightMultiplier,
            bool emergencyLightsActive,
            float transitionDuration,
            Color ambientSky,
            Color ambientEquator,
            Color ambientGround)
        {
            _id = id == null ? string.Empty : id.Trim();
            _phase = phase;
            _timeFromPhaseStart = timeFromPhaseStart;
            _keyLightMultiplier = keyLightMultiplier;
            _aisleLightMultiplier = aisleLightMultiplier;
            _emergencyLightsActive = emergencyLightsActive;
            _transitionDuration = transitionDuration;
            _ambientSky = ambientSky;
            _ambientEquator = ambientEquator;
            _ambientGround = ambientGround;
            Sanitize(float.PositiveInfinity);
        }

        internal void Sanitize(float maximumTime)
        {
            _id = _id == null ? string.Empty : _id.Trim();
            _timeFromPhaseStart = Mathf.Clamp(
                SanitizeFinite(_timeFromPhaseStart, 0f),
                0f,
                maximumTime);
            _keyLightMultiplier = Mathf.Max(0f, SanitizeFinite(_keyLightMultiplier, 1f));
            _aisleLightMultiplier = Mathf.Max(0f, SanitizeFinite(_aisleLightMultiplier, 1f));
            _transitionDuration = Mathf.Max(0f, SanitizeFinite(_transitionDuration, 1f));
        }

        private static float SanitizeFinite(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }
    }

    [Serializable]
    public sealed class StoreDeviceCueDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _channel = string.Empty;
        [SerializeField] private StorePhase _phase = StorePhase.Open;
        [SerializeField, Min(0f)] private float _timeFromPhaseStart;
        [SerializeField] private bool _active;

        public string Id => _id;
        public string Channel => _channel;
        public StorePhase Phase => _phase;
        public float TimeFromPhaseStart => _timeFromPhaseStart;
        public bool Active => _active;

        public void Configure(
            string id,
            string channel,
            StorePhase phase,
            float timeFromPhaseStart,
            bool active)
        {
            _id = id == null ? string.Empty : id.Trim();
            _channel = channel == null ? string.Empty : channel.Trim();
            _phase = phase;
            _timeFromPhaseStart = timeFromPhaseStart;
            _active = active;
            Sanitize(float.PositiveInfinity);
        }

        internal void Sanitize(float maximumTime)
        {
            _id = _id == null ? string.Empty : _id.Trim();
            _channel = _channel == null ? string.Empty : _channel.Trim();
            _timeFromPhaseStart = Mathf.Clamp(
                float.IsNaN(_timeFromPhaseStart) || float.IsInfinity(_timeFromPhaseStart)
                    ? 0f
                    : _timeFromPhaseStart,
                0f,
                maximumTime);
        }
    }

    [Serializable]
    public sealed class StoreAiActivationCueDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _channel = string.Empty;
        [SerializeField] private StorePhase _phase = StorePhase.Open;
        [SerializeField, Min(0f)] private float _timeFromPhaseStart;
        [SerializeField] private bool _active;

        public string Id => _id;
        public string Channel => _channel;
        public StorePhase Phase => _phase;
        public float TimeFromPhaseStart => _timeFromPhaseStart;
        public bool Active => _active;

        public void Configure(
            string id,
            string channel,
            StorePhase phase,
            float timeFromPhaseStart,
            bool active)
        {
            _id = id == null ? string.Empty : id.Trim();
            _channel = channel == null ? string.Empty : channel.Trim();
            _phase = phase;
            _timeFromPhaseStart = timeFromPhaseStart;
            _active = active;
            Sanitize(float.PositiveInfinity);
        }

        internal void Sanitize(float maximumTime)
        {
            _id = _id == null ? string.Empty : _id.Trim();
            _channel = _channel == null ? string.Empty : _channel.Trim();
            _timeFromPhaseStart = Mathf.Clamp(
                float.IsNaN(_timeFromPhaseStart) || float.IsInfinity(_timeFromPhaseStart)
                    ? 0f
                    : _timeFromPhaseStart,
                0f,
                maximumTime);
        }
    }

    [CreateAssetMenu(
        fileName = "StoreSchedule",
        menuName = "After Closing/Store Schedule")]
    public sealed class StoreScheduleDefinition : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float _openDuration = 360f;
        [SerializeField, Min(0.01f)] private float _closingWarningDuration = 90f;
        [SerializeField, Min(0.01f)] private float _closedDuration = 480f;
        [SerializeField] private StoreAnnouncementCueDefinition[] _announcementCues =
            Array.Empty<StoreAnnouncementCueDefinition>();
        [SerializeField] private StoreLightingCueDefinition[] _lightingCues =
            Array.Empty<StoreLightingCueDefinition>();
        [SerializeField] private StoreDeviceCueDefinition[] _deviceCues =
            Array.Empty<StoreDeviceCueDefinition>();
        [SerializeField] private StoreAiActivationCueDefinition[] _aiActivationCues =
            Array.Empty<StoreAiActivationCueDefinition>();

        public float OpenDuration => _openDuration;
        public float ClosingWarningDuration => _closingWarningDuration;
        public float ClosedDuration => _closedDuration;
        public IReadOnlyList<StoreAnnouncementCueDefinition> AnnouncementCues => _announcementCues;
        public IReadOnlyList<StoreLightingCueDefinition> LightingCues => _lightingCues;
        public IReadOnlyList<StoreDeviceCueDefinition> DeviceCues => _deviceCues;
        public IReadOnlyList<StoreAiActivationCueDefinition> AiActivationCues => _aiActivationCues;

        public StoreSchedule CreateRuntimeSchedule()
        {
            Sanitize();
            return new StoreSchedule(
                _openDuration,
                _closingWarningDuration,
                _closedDuration);
        }

        public void Configure(
            float openDuration,
            float closingWarningDuration,
            float closedDuration,
            StoreAnnouncementCueDefinition[] announcementCues,
            StoreLightingCueDefinition[] lightingCues,
            StoreDeviceCueDefinition[] deviceCues,
            StoreAiActivationCueDefinition[] aiActivationCues)
        {
            _openDuration = openDuration;
            _closingWarningDuration = closingWarningDuration;
            _closedDuration = closedDuration;
            _announcementCues = announcementCues ??
                Array.Empty<StoreAnnouncementCueDefinition>();
            _lightingCues = lightingCues ?? Array.Empty<StoreLightingCueDefinition>();
            _deviceCues = deviceCues ?? Array.Empty<StoreDeviceCueDefinition>();
            _aiActivationCues = aiActivationCues ??
                Array.Empty<StoreAiActivationCueDefinition>();
            Sanitize();
        }

        public float GetDuration(StorePhase phase)
        {
            switch (phase)
            {
                case StorePhase.Open:
                    return _openDuration;
                case StorePhase.ClosingWarning:
                    return _closingWarningDuration;
                case StorePhase.Closed:
                    return _closedDuration;
                default:
                    return 0f;
            }
        }

        public void ConfigurePrototypeDefaults()
        {
            _openDuration = 360f;
            _closingWarningDuration = 90f;
            _closedDuration = 480f;

            _announcementCues = new[]
            {
                CreateAnnouncement(
                    "open_welcome",
                    StorePhase.Open,
                    0f,
                    "STARWAY MARKET is now open.",
                    3f),
                CreateAnnouncement(
                    "closing_warning",
                    StorePhase.ClosingWarning,
                    0f,
                    "The store closes in 90 seconds. Please proceed to checkout.",
                    4f),
                CreateAnnouncement(
                    "closing_final",
                    StorePhase.ClosingWarning,
                    60f,
                    "All public aisles will close shortly.",
                    3.5f),
                CreateAnnouncement(
                    "closed",
                    StorePhase.Closed,
                    0f,
                    "The store is closed. Night settlement is now in progress.",
                    4f)
            };

            _lightingCues = new[]
            {
                CreateLighting(
                    "lighting_open",
                    StorePhase.Open,
                    0f,
                    1f,
                    1f,
                    false,
                    0.2f,
                    new Color(0.25f, 0.32f, 0.42f),
                    new Color(0.16f, 0.18f, 0.22f),
                    new Color(0.08f, 0.09f, 0.11f)),
                CreateLighting(
                    "lighting_warning",
                    StorePhase.ClosingWarning,
                    0f,
                    0.72f,
                    0.32f,
                    false,
                    6f,
                    new Color(0.16f, 0.19f, 0.25f),
                    new Color(0.09f, 0.1f, 0.14f),
                    new Color(0.035f, 0.04f, 0.055f)),
                CreateLighting(
                    "lighting_closed",
                    StorePhase.Closed,
                    0f,
                    0.18f,
                    0f,
                    true,
                    2.5f,
                    new Color(0.035f, 0.055f, 0.08f),
                    new Color(0.025f, 0.03f, 0.045f),
                    new Color(0.008f, 0.012f, 0.02f))
            };

            _deviceCues = new[]
            {
                CreateDevice("door_open", StoreScheduleChannels.StaffDoor, StorePhase.Open, false),
                CreateDevice("door_warning", StoreScheduleChannels.StaffDoor, StorePhase.ClosingWarning, false),
                CreateDevice("door_closed", StoreScheduleChannels.StaffDoor, StorePhase.Closed, true),
                CreateDevice("foot_open", StoreScheduleChannels.HumanFootTraffic, StorePhase.Open, true),
                CreateDevice("foot_warning", StoreScheduleChannels.HumanFootTraffic, StorePhase.ClosingWarning, true),
                CreateDevice("foot_closed", StoreScheduleChannels.HumanFootTraffic, StorePhase.Closed, false),
                CreateDevice("cart_open", StoreScheduleChannels.ShoppingCartTraffic, StorePhase.Open, true),
                CreateDevice("cart_warning", StoreScheduleChannels.ShoppingCartTraffic, StorePhase.ClosingWarning, true),
                CreateDevice("cart_closed", StoreScheduleChannels.ShoppingCartTraffic, StorePhase.Closed, false),
                CreateDevice("toy_open", StoreScheduleChannels.ToyDemo, StorePhase.Open, true),
                CreateDevice("toy_warning", StoreScheduleChannels.ToyDemo, StorePhase.ClosingWarning, false),
                CreateDevice("toy_closed", StoreScheduleChannels.ToyDemo, StorePhase.Closed, false)
            };

            _aiActivationCues = new[]
            {
                CreateAi("ai_open", StorePhase.Open, false),
                CreateAi("ai_warning", StorePhase.ClosingWarning, false),
                CreateAi("ai_closed", StorePhase.Closed, true)
            };

            Sanitize();
        }

        private void OnValidate()
        {
            Sanitize();
        }

        private void Sanitize()
        {
            _openDuration = SanitizeDuration(_openDuration, 360f);
            _closingWarningDuration = SanitizeDuration(_closingWarningDuration, 90f);
            _closedDuration = SanitizeDuration(_closedDuration, 480f);
            _announcementCues = _announcementCues ?? Array.Empty<StoreAnnouncementCueDefinition>();
            _lightingCues = _lightingCues ?? Array.Empty<StoreLightingCueDefinition>();
            _deviceCues = _deviceCues ?? Array.Empty<StoreDeviceCueDefinition>();
            _aiActivationCues = _aiActivationCues ?? Array.Empty<StoreAiActivationCueDefinition>();

            for (int i = 0; i < _announcementCues.Length; i++)
            {
                _announcementCues[i]?.Sanitize(GetDuration(_announcementCues[i].Phase));
            }

            for (int i = 0; i < _lightingCues.Length; i++)
            {
                _lightingCues[i]?.Sanitize(GetDuration(_lightingCues[i].Phase));
            }

            for (int i = 0; i < _deviceCues.Length; i++)
            {
                _deviceCues[i]?.Sanitize(GetDuration(_deviceCues[i].Phase));
            }

            for (int i = 0; i < _aiActivationCues.Length; i++)
            {
                _aiActivationCues[i]?.Sanitize(GetDuration(_aiActivationCues[i].Phase));
            }
        }

        private static float SanitizeDuration(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? fallback
                : Mathf.Max(0.01f, value);
        }

        private static StoreAnnouncementCueDefinition CreateAnnouncement(
            string id,
            StorePhase phase,
            float time,
            string subtitle,
            float duration)
        {
            var cue = new StoreAnnouncementCueDefinition();
            cue.Configure(id, phase, time, subtitle, duration);
            return cue;
        }

        private static StoreLightingCueDefinition CreateLighting(
            string id,
            StorePhase phase,
            float time,
            float keyMultiplier,
            float aisleMultiplier,
            bool emergency,
            float transitionDuration,
            Color sky,
            Color equator,
            Color ground)
        {
            var cue = new StoreLightingCueDefinition();
            cue.Configure(
                id,
                phase,
                time,
                keyMultiplier,
                aisleMultiplier,
                emergency,
                transitionDuration,
                sky,
                equator,
                ground);
            return cue;
        }

        private static StoreDeviceCueDefinition CreateDevice(
            string id,
            string channel,
            StorePhase phase,
            bool active)
        {
            var cue = new StoreDeviceCueDefinition();
            cue.Configure(id, channel, phase, 0f, active);
            return cue;
        }

        private static StoreAiActivationCueDefinition CreateAi(
            string id,
            StorePhase phase,
            bool active)
        {
            var cue = new StoreAiActivationCueDefinition();
            cue.Configure(id, StoreScheduleChannels.StoreAi, phase, 0f, active);
            return cue;
        }
    }
}
