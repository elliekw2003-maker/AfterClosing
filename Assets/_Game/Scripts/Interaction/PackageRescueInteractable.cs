using System;
using System.Collections;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PackageRescueInteractable : InteractableBehaviour
    {
        [SerializeField] private PlayerPackage _package;
        [SerializeField, Min(0f)] private float _rescueDuration;
        [SerializeField, Min(0.25f)] private float _maximumRescueDistance = 3f;
        [SerializeField] private string _prompt = "Rescue teammate";

        private Coroutine _rescueRoutine;
        private GameObject _activeRescuer;

        public event Action<GameObject> RescueStarted;
        public event Action<GameObject, bool> RescueFinished;

        public bool IsRescueInProgress => _rescueRoutine != null;

        public float RescueDuration => _rescueDuration;

        public PlayerPackage Package => _package;

        public float MaximumRescueDistance => _maximumRescueDistance;

        private void OnDisable()
        {
            CancelPendingRescue();
        }

        private void OnValidate()
        {
            _rescueDuration = Mathf.Max(0f, _rescueDuration);
            _maximumRescueDistance = Mathf.Max(0.25f, _maximumRescueDistance);
            if (string.IsNullOrWhiteSpace(_prompt))
            {
                _prompt = "Rescue teammate";
            }
        }

        public void Configure(
            PlayerPackage package,
            float rescueDuration = 0f,
            float maximumRescueDistance = 3f)
        {
            CancelPendingRescue();
            _package = package;
            _rescueDuration = Mathf.Max(0f, rescueDuration);
            _maximumRescueDistance = Mathf.Max(0.25f, maximumRescueDistance);
        }

        public override bool CanInteract(InteractionContext context)
        {
            PlayerCaptureController occupant = _package == null
                ? null
                : _package.Occupant;
            if (_rescueRoutine != null || occupant == null || !occupant.CanBeRescued ||
                context.Actor == null)
            {
                return false;
            }

            return IsEligibleRescuer(context.Actor, occupant);
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            return CanInteract(context)
                ? new InteractionPrompt(_prompt)
                : default;
        }

        public override void Interact(InteractionContext context)
        {
            if (!CanInteract(context))
            {
                return;
            }

            _activeRescuer = context.Actor;
            RescueStarted?.Invoke(_activeRescuer);
            if (_rescueDuration <= 0f)
            {
                CompleteRescue();
                return;
            }

            _rescueRoutine = StartCoroutine(CompleteAfterDelay(_rescueDuration));
        }

        public void CancelPendingRescue()
        {
            if (_rescueRoutine != null)
            {
                StopCoroutine(_rescueRoutine);
                _rescueRoutine = null;
            }
            _activeRescuer = null;
        }

        private IEnumerator CompleteAfterDelay(float duration)
        {
            yield return new WaitForSeconds(duration);
            _rescueRoutine = null;
            CompleteRescue();
        }

        private void CompleteRescue()
        {
            GameObject rescuer = _activeRescuer;
            _activeRescuer = null;
            PlayerCaptureController occupant = _package == null
                ? null
                : _package.Occupant;
            bool succeeded = IsEligibleRescuer(rescuer, occupant) &&
                occupant.TryRescue(rescuer);
            RescueFinished?.Invoke(rescuer, succeeded);
        }

        private bool IsEligibleRescuer(
            GameObject rescuer,
            PlayerCaptureController occupant)
        {
            if (rescuer == null || !rescuer.activeInHierarchy || occupant == null ||
                !occupant.CanBeRescued || _package == null)
            {
                return false;
            }

            PlayerCaptureController rescuerCapture =
                rescuer.GetComponentInParent<PlayerCaptureController>();
            if (rescuerCapture == occupant ||
                (rescuerCapture != null && rescuerCapture.IsCaptured))
            {
                return false;
            }

            return Vector3.Distance(
                rescuer.transform.position,
                _package.transform.position) <= _maximumRescueDistance;
        }
    }
}
