using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Classification
{
    public static class ClassificationResolver
    {
        public static ClassificationScanResult Resolve(
            in ClassificationScanContext context)
        {
            switch (context.AppliedClassificationType)
            {
                case ClassificationType.Unregistered:
                    return ResolveUnregistered(context);
                case ClassificationType.DisplayItem:
                    return ResolveDisplayItem(context);
                case ClassificationType.ReturnItem:
                    return ResolveReturnItem(context);
                default:
                    return Invalid(
                        context,
                        ClassificationDestinationType.None,
                        ClassificationFailureReason.UnsupportedClassification);
            }
        }

        public static bool CategoriesMatch(
            StoreMerchandiseCategory appliedCategory,
            StoreMerchandiseCategory zoneCategory)
        {
            if (appliedCategory == StoreMerchandiseCategory.None ||
                zoneCategory == StoreMerchandiseCategory.None)
            {
                return false;
            }

            return appliedCategory == StoreMerchandiseCategory.Any ||
                zoneCategory == StoreMerchandiseCategory.Any ||
                appliedCategory == zoneCategory;
        }

        private static ClassificationScanResult ResolveUnregistered(
            in ClassificationScanContext context)
        {
            bool settlementActive = context.StorePhase == StorePhase.Closed ||
                context.StorePhase == StorePhase.Settlement;
            return settlementActive
                ? Invalid(
                    context,
                    ClassificationDestinationType.None,
                    ClassificationFailureReason.UnregisteredAfterClosing)
                : Valid(context, ClassificationDestinationType.None);
        }

        private static ClassificationScanResult ResolveDisplayItem(
            in ClassificationScanContext context)
        {
            ClassificationFailureReason reasons = ClassificationFailureReason.None;
            if (!context.HasActiveLabel)
            {
                reasons |= ClassificationFailureReason.LabelInactive;
            }
            if (!context.IsInsideDisplayZone)
            {
                reasons |= ClassificationFailureReason.OutsideDisplayZone;
            }
            else if (!CategoriesMatch(context.AppliedCategory, context.DisplayZoneCategory))
            {
                reasons |= ClassificationFailureReason.DisplayCategoryMismatch;
            }
            if (context.MovementSpeed > context.MaximumDisplayMovementSpeed)
            {
                reasons |= ClassificationFailureReason.MovingTooFast;
            }
            if (!context.IsGrounded)
            {
                reasons |= ClassificationFailureReason.Airborne;
            }
            if (context.IsJumping)
            {
                reasons |= ClassificationFailureReason.Jumping;
            }
            if (context.IsInteracting)
            {
                reasons |= ClassificationFailureReason.Interacting;
            }
            if (context.IsCarrying)
            {
                reasons |= ClassificationFailureReason.CarryingObject;
            }

            return reasons == ClassificationFailureReason.None
                ? Valid(context, ClassificationDestinationType.DisplayZone)
                : Invalid(context, ClassificationDestinationType.DisplayZone, reasons);
        }

        private static ClassificationScanResult ResolveReturnItem(
            in ClassificationScanContext context)
        {
            ClassificationFailureReason reasons = ClassificationFailureReason.None;
            if (!context.HasActiveLabel)
            {
                reasons |= ClassificationFailureReason.LabelInactive;
            }
            if (!context.IsInsideReturnRoute)
            {
                reasons |= ClassificationFailureReason.OutsideReturnRoute;
            }
            else if (!context.ReturnRouteAcceptsClassification)
            {
                reasons |= ClassificationFailureReason.ReturnRouteRejected;
            }

            return reasons == ClassificationFailureReason.None
                ? Valid(context, ClassificationDestinationType.CustomerServiceReturnCage)
                : Invalid(
                    context,
                    ClassificationDestinationType.CustomerServiceReturnCage,
                    reasons);
        }

        private static ClassificationScanResult Valid(
            in ClassificationScanContext context,
            ClassificationDestinationType destination)
        {
            return new ClassificationScanResult(
                true,
                context.AppliedClassificationType,
                0f,
                destination,
                ClassificationFailureReason.None);
        }

        private static ClassificationScanResult Invalid(
            in ClassificationScanContext context,
            ClassificationDestinationType destination,
            ClassificationFailureReason reasons)
        {
            return new ClassificationScanResult(
                false,
                context.AppliedClassificationType,
                context.InvalidSuspicionAmount,
                destination,
                reasons);
        }
    }
}
