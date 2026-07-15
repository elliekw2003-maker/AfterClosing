using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class MantleAnchor : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Feet position where the player finishes the mantle.")]
        private Transform _destination;

        [SerializeField, Range(-1f, 1f)]
        [Tooltip("Minimum facing dot required to use this anchor.")]
        private float _minimumFacingDot = 0.2f;

        public Vector3 Destination => _destination == null
            ? transform.position
            : _destination.position;

        public void Configure(Transform destination, float minimumFacingDot = 0.2f)
        {
            _destination = destination;
            _minimumFacingDot = Mathf.Clamp(minimumFacingDot, -1f, 1f);
        }

        public bool IsFacingAnchor(Transform actor)
        {
            if (actor == null)
            {
                return false;
            }

            Vector3 toAnchor = Vector3.ProjectOnPlane(
                transform.position - actor.position,
                Vector3.up);
            if (toAnchor.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            return Vector3.Dot(actor.forward, toAnchor.normalized) >= _minimumFacingDot;
        }
    }
}
