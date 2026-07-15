using AfterClosing.Core.State;
using AfterClosing.Gameplay.Classification;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class ClassificationResolverTests
    {
        [Test]
        public void Resolve_UnregisteredDuringOpen_IsValid()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Open,
                    ClassificationType.Unregistered,
                    hasActiveLabel: false));

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.SuspicionAmount, Is.Zero);
            Assert.That(result.FailureReasons, Is.EqualTo(ClassificationFailureReason.None));
        }

        [TestCase(StorePhase.Closed)]
        [TestCase(StorePhase.Settlement)]
        public void Resolve_UnregisteredDuringSettlement_IsSuspicious(StorePhase phase)
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    phase,
                    ClassificationType.Unregistered,
                    hasActiveLabel: false,
                    invalidSuspicionAmount: 2.5f));

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.SuspicionAmount, Is.EqualTo(2.5f));
            Assert.That(
                result.HasFailure(ClassificationFailureReason.UnregisteredAfterClosing),
                Is.True);
        }

        [Test]
        public void Resolve_StationaryDisplayItemInMatchingZone_IsValid()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.DisplayItem,
                    appliedCategory: StoreMerchandiseCategory.Toys,
                    displayZoneCategory: StoreMerchandiseCategory.Toys));

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Destination, Is.EqualTo(ClassificationDestinationType.DisplayZone));
        }

        [Test]
        public void Resolve_DisplayItemMovingAboveThreshold_IsInvalid()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.DisplayItem,
                    movementSpeed: 0.26f,
                    maximumDisplayMovementSpeed: 0.25f));

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.HasFailure(ClassificationFailureReason.MovingTooFast), Is.True);
        }

        [Test]
        public void Resolve_DisplayItemAtThreshold_IsValid()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.DisplayItem,
                    movementSpeed: 0.25f,
                    maximumDisplayMovementSpeed: 0.25f));

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public void Resolve_DisplayItemInWrongCategory_ReportsCategoryMismatch()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.DisplayItem,
                    appliedCategory: StoreMerchandiseCategory.Toys,
                    displayZoneCategory: StoreMerchandiseCategory.Food));

            Assert.That(result.IsValid, Is.False);
            Assert.That(
                result.HasFailure(ClassificationFailureReason.DisplayCategoryMismatch),
                Is.True);
            Assert.That(
                result.HasFailure(ClassificationFailureReason.OutsideDisplayZone),
                Is.False);
        }

        [Test]
        public void Resolve_DisplayItemWithInvalidActivity_AccumulatesReasons()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.DisplayItem,
                    isGrounded: false,
                    isJumping: true,
                    isInteracting: true,
                    isCarrying: true));

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.HasFailure(ClassificationFailureReason.Airborne), Is.True);
            Assert.That(result.HasFailure(ClassificationFailureReason.Jumping), Is.True);
            Assert.That(result.HasFailure(ClassificationFailureReason.Interacting), Is.True);
            Assert.That(result.HasFailure(ClassificationFailureReason.CarryingObject), Is.True);
        }

        [Test]
        public void Resolve_ReturnItemInsideAcceptedRoute_IsValidAndHasDestination()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.ReturnItem,
                    isInsideReturnRoute: true,
                    returnRouteAcceptsClassification: true));

            Assert.That(result.IsValid, Is.True);
            Assert.That(
                result.Destination,
                Is.EqualTo(ClassificationDestinationType.CustomerServiceReturnCage));
        }

        [Test]
        public void Resolve_ReturnItemOutsideRoute_IsInvalidButKeepsDestination()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.ReturnItem,
                    isInsideReturnRoute: false));

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.HasFailure(ClassificationFailureReason.OutsideReturnRoute), Is.True);
            Assert.That(
                result.Destination,
                Is.EqualTo(ClassificationDestinationType.CustomerServiceReturnCage));
        }

        [Test]
        public void Resolve_TimedClassificationWithoutActiveLabel_IsInvalid()
        {
            ClassificationScanResult result = ClassificationResolver.Resolve(
                CreateContext(
                    StorePhase.Closed,
                    ClassificationType.DisplayItem,
                    hasActiveLabel: false));

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.HasFailure(ClassificationFailureReason.LabelInactive), Is.True);
        }

        private static ClassificationScanContext CreateContext(
            StorePhase phase,
            ClassificationType type,
            StoreMerchandiseCategory appliedCategory = StoreMerchandiseCategory.Toys,
            bool hasActiveLabel = true,
            bool isInsideDisplayZone = true,
            StoreMerchandiseCategory displayZoneCategory = StoreMerchandiseCategory.Toys,
            float movementSpeed = 0f,
            float maximumDisplayMovementSpeed = 0.25f,
            bool isGrounded = true,
            bool isJumping = false,
            bool isInteracting = false,
            bool isCarrying = false,
            bool isInsideReturnRoute = true,
            bool returnRouteAcceptsClassification = true,
            float invalidSuspicionAmount = 1f)
        {
            return new ClassificationScanContext(
                phase,
                type,
                appliedCategory,
                hasActiveLabel,
                isInsideDisplayZone,
                displayZoneCategory,
                movementSpeed,
                maximumDisplayMovementSpeed,
                isGrounded,
                isJumping,
                isInteracting,
                isCarrying,
                isInsideReturnRoute,
                returnRouteAcceptsClassification,
                invalidSuspicionAmount);
        }
    }
}
