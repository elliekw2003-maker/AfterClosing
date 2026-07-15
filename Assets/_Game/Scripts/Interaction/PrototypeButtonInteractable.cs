using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PrototypeButtonInteractable : InteractableBehaviour
    {
        [SerializeField] private Renderer _indicatorRenderer;
        [SerializeField] private Color _inactiveColor = new Color(0.75f, 0.15f, 0.1f);
        [SerializeField] private Color _activeColor = new Color(0.15f, 0.9f, 0.35f);

        private bool _isActive;
        private int _interactionCount;

        public bool IsActive => _isActive;

        public int InteractionCount => _interactionCount;

        private void Awake()
        {
            RefreshVisual();
        }

        public void Configure(Renderer indicatorRenderer)
        {
            _indicatorRenderer = indicatorRenderer;
            RefreshVisual();
        }

        public override bool CanInteract(InteractionContext context)
        {
            return enabled && gameObject.activeInHierarchy;
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            return new InteractionPrompt(_isActive ? "Deactivate test button" : "Activate test button");
        }

        public override void Interact(InteractionContext context)
        {
            _isActive = !_isActive;
            _interactionCount++;
            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (_indicatorRenderer == null)
            {
                return;
            }

            var block = new MaterialPropertyBlock();
            _indicatorRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", _isActive ? _activeColor : _inactiveColor);
            block.SetColor("_Color", _isActive ? _activeColor : _inactiveColor);
            _indicatorRenderer.SetPropertyBlock(block);
        }
    }
}
