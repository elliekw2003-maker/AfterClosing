using System;

namespace AfterClosing.Gameplay.Classification
{
    [Flags]
    public enum ClassificationFailureReason
    {
        None = 0,
        LabelInactive = 1 << 0,
        UnregisteredAfterClosing = 1 << 1,
        OutsideDisplayZone = 1 << 2,
        DisplayCategoryMismatch = 1 << 3,
        MovingTooFast = 1 << 4,
        Airborne = 1 << 5,
        Jumping = 1 << 6,
        Interacting = 1 << 7,
        CarryingObject = 1 << 8,
        OutsideReturnRoute = 1 << 9,
        ReturnRouteRejected = 1 << 10,
        UnsupportedClassification = 1 << 11
    }
}
