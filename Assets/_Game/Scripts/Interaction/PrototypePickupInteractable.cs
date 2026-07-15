using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PrototypePickupInteractable : InteractableBehaviour
    {
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Collider[] _colliders;
        private bool _isPickedUp;

        public bool IsPickedUp => _isPickedUp;

        private void Reset()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _colliders = GetComponentsInChildren<Collider>();
        }

        public void Configure(Renderer targetRenderer, Collider[] colliders)
        {
            _renderer = targetRenderer;
            _colliders = colliders;
        }

        public override bool CanInteract(InteractionContext context)
        {
            return !_isPickedUp && enabled && gameObject.activeInHierarchy;
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            return new InteractionPrompt("Pick up prototype cube");
        }

        public override void Interact(InteractionContext context)
        {
            if (_isPickedUp)
            {
                return;
            }

            _isPickedUp = true;
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }

            if (_colliders == null)
            {
                return;
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = false;
                }
            }
        }
    }
}
