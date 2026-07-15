using AfterClosing.Gameplay.Interaction;
using TMPro;
using UnityEngine;

namespace AfterClosing.UI
{
    [DisallowMultipleComponent]
    public sealed class InteractionPromptPresenter : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private TMP_Text _label;

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(PlayerInteractor interactor, TMP_Text label)
        {
            Unsubscribe();
            _interactor = interactor;
            _label = label;
            Subscribe();
        }

        private void Subscribe()
        {
            if (_interactor == null)
            {
                SetPrompt(default);
                return;
            }

            _interactor.PromptChanged -= SetPrompt;
            _interactor.PromptChanged += SetPrompt;
            SetPrompt(_interactor.CurrentPrompt);
        }

        private void Unsubscribe()
        {
            if (_interactor != null)
            {
                _interactor.PromptChanged -= SetPrompt;
            }
        }

        private void SetPrompt(InteractionPrompt prompt)
        {
            if (_label == null)
            {
                return;
            }

            _label.text = prompt.IsVisible ? prompt.DisplayText : string.Empty;
            _label.gameObject.SetActive(prompt.IsVisible);
        }
    }
}
