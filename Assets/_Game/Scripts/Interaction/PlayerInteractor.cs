using System;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        private const int CandidateBufferSize = 32;
        private const int ObstructionBufferSize = 16;

        [SerializeField] private Transform _interactionOrigin;
        [SerializeField, Min(0.1f)] private float _maximumDistance = 2.5f;
        [SerializeField, Range(-1f, 1f)] private float _minimumForwardDot = 0.45f;
        [SerializeField] private LayerMask _interactableLayers = ~0;
        [SerializeField] private LayerMask _obstructionLayers = ~0;

        private readonly Collider[] _candidateBuffer = new Collider[CandidateBufferSize];
        private readonly RaycastHit[] _obstructionBuffer = new RaycastHit[ObstructionBufferSize];
        private InteractableBehaviour _currentTarget;
        private InteractionPrompt _currentPrompt;
        private int _lastInteractionFrame = -1;
        private bool _interactionEnabled = true;

        public event Action<InteractionPrompt> PromptChanged;
        public event Action<InteractableBehaviour> InteractionPerformed;

        public InteractableBehaviour CurrentTarget => _currentTarget;

        public InteractionPrompt CurrentPrompt => _currentPrompt;

        public float MaximumDistance => _maximumDistance;

        public bool IsInteractionEnabled => _interactionEnabled;

        private void OnDisable()
        {
            SetCurrentTarget(null, default);
        }

        private void OnValidate()
        {
            _maximumDistance = Mathf.Max(0.1f, _maximumDistance);
            _minimumForwardDot = Mathf.Clamp(_minimumForwardDot, -1f, 1f);
        }

        public void Configure(
            Transform interactionOrigin,
            float maximumDistance,
            LayerMask interactableLayers,
            LayerMask obstructionLayers,
            float minimumForwardDot = 0.45f)
        {
            _interactionOrigin = interactionOrigin;
            _maximumDistance = Mathf.Max(0.1f, maximumDistance);
            _interactableLayers = interactableLayers;
            _obstructionLayers = obstructionLayers;
            _minimumForwardDot = Mathf.Clamp(minimumForwardDot, -1f, 1f);
        }

        public void Tick(bool interactPressed)
        {
            if (!_interactionEnabled || !isActiveAndEnabled)
            {
                SetCurrentTarget(null, default);
                return;
            }

            ScanNow();
            if (interactPressed)
            {
                TryInteract();
            }
        }

        public InteractableBehaviour ScanNow()
        {
            if (!_interactionEnabled || _interactionOrigin == null)
            {
                SetCurrentTarget(null, default);
                return null;
            }

            Vector3 origin = _interactionOrigin.position;
            Vector3 forward = _interactionOrigin.forward;
            int count = Physics.OverlapSphereNonAlloc(
                origin,
                _maximumDistance,
                _candidateBuffer,
                _interactableLayers,
                QueryTriggerInteraction.Collide);

            InteractableBehaviour bestTarget = null;
            InteractionPrompt bestPrompt = default;
            float bestScore = InteractionCandidateEvaluator.InvalidScore;
            var context = new InteractionContext(gameObject, this);

            for (int i = 0; i < count; i++)
            {
                Collider candidateCollider = _candidateBuffer[i];
                InteractableBehaviour candidate = candidateCollider == null
                    ? null
                    : candidateCollider.GetComponentInParent<InteractableBehaviour>();
                if (candidate == null || !candidate.isActiveAndEnabled || !candidate.CanInteract(context))
                {
                    continue;
                }

                Vector3 targetPosition = candidate.InteractionPosition;
                float score = InteractionCandidateEvaluator.CalculateScore(
                    origin,
                    forward,
                    targetPosition,
                    _maximumDistance,
                    _minimumForwardDot);
                if (score < 0f || score <= bestScore || IsObstructed(origin, targetPosition, candidate))
                {
                    continue;
                }

                bestTarget = candidate;
                bestPrompt = candidate.GetPrompt(context);
                bestScore = score;
            }

            SetCurrentTarget(bestTarget, bestPrompt);
            return _currentTarget;
        }

        public bool TryInteract()
        {
            if (_currentTarget == null || _lastInteractionFrame == Time.frameCount)
            {
                return false;
            }

            var context = new InteractionContext(gameObject, this);
            if (!_currentTarget.CanInteract(context))
            {
                ScanNow();
                return false;
            }

            _lastInteractionFrame = Time.frameCount;
            InteractableBehaviour interactedTarget = _currentTarget;
            interactedTarget.Interact(context);
            InteractionPerformed?.Invoke(interactedTarget);
            ScanNow();
            return true;
        }

        public void SetInteractionEnabled(bool isEnabled)
        {
            _interactionEnabled = isEnabled;
            if (!isEnabled)
            {
                SetCurrentTarget(null, default);
            }
        }

        private bool IsObstructed(
            Vector3 origin,
            Vector3 targetPosition,
            InteractableBehaviour target)
        {
            Vector3 direction = targetPosition - origin;
            float distance = direction.magnitude;
            if (distance <= 0.0001f)
            {
                return false;
            }

            int count = Physics.RaycastNonAlloc(
                    origin,
                    direction / distance,
                    _obstructionBuffer,
                    distance,
                    _obstructionLayers,
                    QueryTriggerInteraction.Ignore);
            CarryableObject targetCarryable = target is CarryHandle carryHandle
                ? carryHandle.Owner
                : target.GetComponentInParent<CarryableObject>();
            PlayerCarryController carryController = GetComponent<PlayerCarryController>();
            CarryableObject carriedObject = carryController == null
                ? null
                : carryController.CurrentCarryable;

            for (int i = 0; i < count; i++)
            {
                Collider hitCollider = _obstructionBuffer[i].collider;
                if (hitCollider == null)
                {
                    continue;
                }

                InteractableBehaviour hitInteractable =
                    hitCollider.GetComponentInParent<InteractableBehaviour>();
                if (hitInteractable == target)
                {
                    continue;
                }

                CarryableObject hitCarryable =
                    hitCollider.GetComponentInParent<CarryableObject>();
                if (hitCarryable != null &&
                    (hitCarryable == targetCarryable || hitCarryable == carriedObject))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void SetCurrentTarget(
            InteractableBehaviour target,
            InteractionPrompt prompt)
        {
            if (_currentTarget == target && _currentPrompt == prompt)
            {
                return;
            }

            _currentTarget = target;
            _currentPrompt = target == null ? default : prompt;
            PromptChanged?.Invoke(_currentPrompt);
        }
    }
}
