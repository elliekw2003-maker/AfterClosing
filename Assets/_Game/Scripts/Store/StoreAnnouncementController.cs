using System;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct StoreAnnouncementMessage
    {
        public StoreAnnouncementMessage(StoreAnnouncementCueDefinition cue)
        {
            Id = cue == null ? string.Empty : cue.Id;
            Subtitle = cue == null ? string.Empty : cue.Subtitle;
            DisplayDuration = cue == null ? 0f : cue.DisplayDuration;
            Phase = cue == null ? StorePhase.Open : cue.Phase;
        }

        public string Id { get; }
        public string Subtitle { get; }
        public float DisplayDuration { get; }
        public StorePhase Phase { get; }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class StoreAnnouncementController : MonoBehaviour
    {
        [SerializeField] private StoreScheduleEventDispatcher _dispatcher;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private bool _useGeneratedTone = true;
        [SerializeField, Range(0f, 1f)] private float _generatedToneVolume = 0.16f;

        private StoreScheduleEventDispatcher _subscribedDispatcher;
        private AudioClip _generatedTone;

        public event Action<StoreAnnouncementMessage> AnnouncementRaised;

        public StoreAnnouncementMessage LastAnnouncement { get; private set; }

        private void Reset()
        {
            _audioSource = GetComponent<AudioSource>();
        }

        private void Awake()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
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
            if (_generatedTone != null)
            {
                Destroy(_generatedTone);
                _generatedTone = null;
            }
        }

        public void Configure(
            StoreScheduleEventDispatcher dispatcher,
            AudioSource audioSource = null,
            bool useGeneratedTone = true)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            Unsubscribe();
            _dispatcher = dispatcher;
            _audioSource = audioSource == null ? GetComponent<AudioSource>() : audioSource;
            _useGeneratedTone = useGeneratedTone;
            Subscribe();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _dispatcher == null ||
                _subscribedDispatcher == _dispatcher)
            {
                return;
            }

            Unsubscribe();
            _dispatcher.AnnouncementCueTriggered += HandleAnnouncementCue;
            _subscribedDispatcher = _dispatcher;
        }

        private void Unsubscribe()
        {
            if (_subscribedDispatcher == null)
            {
                return;
            }

            _subscribedDispatcher.AnnouncementCueTriggered -= HandleAnnouncementCue;
            _subscribedDispatcher = null;
        }

        private void HandleAnnouncementCue(StoreAnnouncementCueDefinition cue)
        {
            if (cue == null)
            {
                return;
            }

            if (_audioSource != null)
            {
                AudioClip clip = cue.AudioClip;
                if (clip == null && _useGeneratedTone)
                {
                    clip = GetOrCreateGeneratedTone();
                }

                if (clip != null)
                {
                    _audioSource.PlayOneShot(clip, _generatedToneVolume);
                }
            }

            LastAnnouncement = new StoreAnnouncementMessage(cue);
            AnnouncementRaised?.Invoke(LastAnnouncement);
        }

        private AudioClip GetOrCreateGeneratedTone()
        {
            if (_generatedTone != null)
            {
                return _generatedTone;
            }

            const int sampleRate = 22050;
            const float duration = 0.12f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = 1f - i / (float)sampleCount;
                samples[i] = Mathf.Sin(time * 2f * Mathf.PI * 880f) * envelope * 0.35f;
            }

            _generatedTone = AudioClip.Create(
                "Prototype Announcement Tone",
                sampleCount,
                1,
                sampleRate,
                false);
            _generatedTone.SetData(samples, 0);
            return _generatedTone;
        }
    }
}
