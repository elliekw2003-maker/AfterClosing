using UnityEngine;

namespace AfterClosing.Gameplay.Input
{
    public readonly struct PlayerInputFrame
    {
        public PlayerInputFrame(
            Vector2 move,
            Vector2 look,
            bool jumpPressed,
            bool sprintHeld,
            bool crouchPressed,
            bool interactPressed,
            bool dropPressed,
            bool cycleLabelPressed,
            bool applyLabelPressed,
            LookInputDeviceKind lookDeviceKind)
        {
            Move = move;
            Look = look;
            JumpPressed = jumpPressed;
            SprintHeld = sprintHeld;
            CrouchPressed = crouchPressed;
            InteractPressed = interactPressed;
            DropPressed = dropPressed;
            CycleLabelPressed = cycleLabelPressed;
            ApplyLabelPressed = applyLabelPressed;
            LookDeviceKind = lookDeviceKind;
        }

        public Vector2 Move { get; }

        public Vector2 Look { get; }

        public bool JumpPressed { get; }

        public bool SprintHeld { get; }

        public bool CrouchPressed { get; }

        public bool InteractPressed { get; }

        public bool DropPressed { get; }

        public bool CycleLabelPressed { get; }

        public bool ApplyLabelPressed { get; }

        public LookInputDeviceKind LookDeviceKind { get; }
    }
}
