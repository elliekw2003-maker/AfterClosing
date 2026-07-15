using System;
using AfterClosing.Gameplay.Store;
using TMPro;
using UnityEngine;

namespace AfterClosing.UI
{
    [DisallowMultipleComponent]
    public sealed class StoreSubtitlePresenter : MonoBehaviour
    {
        [SerializeField] private StoreAnnouncementController _announcementController;
        [SerializeField] private TMP_Text _subtitleLabel;

        private StoreAnnouncementController _subscribedController;
        private float _remainingDisplayTime;

        public bool IsShowing => _subtitleLabel != null && _subtitleLabel.gameObject.activeSelf;
        public string CurrentText => _subtitleLabel == null ? string.Empty : _subtitleLabel.text;

        private void Awake()
        {
            Hide();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(
            StoreAnnouncementController announcementController,
            TMP_Text subtitleLabel)
        {
            if (announcementController == null)
            {
                throw new ArgumentNullException(nameof(announcementController));
            }

            Unsubscribe();
            _announcementController = announcementController;
            _subtitleLabel = subtitleLabel;
            Subscribe();

            if (Application.isPlaying)
            {
                Hide();
            }
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (!IsShowing || unscaledDeltaTime <= 0f)
            {
                return;
            }

            _remainingDisplayTime -= unscaledDeltaTime;
            if (_remainingDisplayTime <= 0f)
            {
                Hide();
            }
        }

        public void Show(StoreAnnouncementMessage message)
        {
            if (_subtitleLabel == null)
            {
                return;
            }

            _subtitleLabel.text = message.Subtitle;
            _remainingDisplayTime = Mathf.Max(0.1f, message.DisplayDuration);
            _subtitleLabel.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _remainingDisplayTime = 0f;
            if (_subtitleLabel != null)
            {
                _subtitleLabel.text = string.Empty;
                _subtitleLabel.gameObject.SetActive(false);
            }
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _announcementController == null ||
                _subscribedController == _announcementController)
            {
                return;
            }

            Unsubscribe();
            _announcementController.AnnouncementRaised += Show;
            _subscribedController = _announcementController;
        }

        private void Unsubscribe()
        {
            if (_subscribedController == null)
            {
                return;
            }

            _subscribedController.AnnouncementRaised -= Show;
            _subscribedController = null;
        }
    }
}
