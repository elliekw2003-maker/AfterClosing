using UnityEngine;

namespace AfterClosing.Gameplay.Items
{
    public readonly struct CarryPoseSample
    {
        public CarryPoseSample(
            Vector3 localHandlePosition,
            Vector3 worldAnchorPosition,
            Quaternion worldAnchorRotation)
        {
            LocalHandlePosition = localHandlePosition;
            WorldAnchorPosition = worldAnchorPosition;
            WorldAnchorRotation = worldAnchorRotation;
        }

        public Vector3 LocalHandlePosition { get; }
        public Vector3 WorldAnchorPosition { get; }
        public Quaternion WorldAnchorRotation { get; }
    }
}
