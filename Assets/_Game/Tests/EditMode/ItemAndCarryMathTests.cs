using AfterClosing.Core.Identification;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Items;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class ItemAndCarryMathTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void ItemDefinition_ConfigureSanitizesValuesAndPreservesContract()
        {
            ItemDefinition definition = ScriptableObject.CreateInstance<ItemDefinition>();
            try
            {
                definition.Configure(
                    "  battery_9v_large  ",
                    "  Large 9V Battery  ",
                    ItemSizeClass.Heavy,
                    -14f,
                    ItemCategory.Power,
                    false,
                    true,
                    true);

                Assert.That(definition, Is.InstanceOf<IIdentifiedAsset>());
                Assert.That(definition.Id, Is.EqualTo("battery_9v_large"));
                Assert.That(definition.DisplayName, Is.EqualTo("Large 9V Battery"));
                Assert.That(definition.SizeClass, Is.EqualTo(ItemSizeClass.Heavy));
                Assert.That(definition.VisualMass, Is.Zero);
                Assert.That(definition.Category, Is.EqualTo(ItemCategory.Power));
                Assert.That(definition.CanEnterInventory, Is.False);
                Assert.That(definition.CanReceiveLabel, Is.True);
                Assert.That(definition.IsMissionItem, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void WorldItem_LifecycleRaisesOneEventPerActualChangeAndInstalledIsTerminal()
        {
            var itemObject = new GameObject("WorldItemTest");
            ItemDefinition definition = ScriptableObject.CreateInstance<ItemDefinition>();
            try
            {
                definition.Configure(
                    "test_item",
                    "Test Item",
                    ItemSizeClass.Medium,
                    2f,
                    ItemCategory.Miscellaneous,
                    false,
                    true,
                    false);
                WorldItem item = itemObject.AddComponent<WorldItem>();
                item.Configure(definition, ItemLifecycleState.OnShelf, " shelf_a ");

                int eventCount = 0;
                ItemLifecycleState observedPrevious = default;
                ItemLifecycleState observedNext = default;
                item.LifecycleStateChanged += (previous, next) =>
                {
                    eventCount++;
                    observedPrevious = previous;
                    observedNext = next;
                };

                Assert.That(item.Definition, Is.SameAs(definition));
                Assert.That(item.LocationId, Is.EqualTo("shelf_a"));
                Assert.That(item.TrySetLifecycleState(ItemLifecycleState.Carried), Is.True);
                Assert.That(item.TrySetLifecycleState(ItemLifecycleState.Carried), Is.True);
                Assert.That(eventCount, Is.EqualTo(1));
                Assert.That(observedPrevious, Is.EqualTo(ItemLifecycleState.OnShelf));
                Assert.That(observedNext, Is.EqualTo(ItemLifecycleState.Carried));

                Assert.That(
                    item.TrySetLifecycleState(ItemLifecycleState.Installed, " generator "),
                    Is.True);
                Assert.That(item.IsInstalled, Is.True);
                Assert.That(item.LocationId, Is.EqualTo("generator"));
                Assert.That(eventCount, Is.EqualTo(2));
                Assert.That(item.TrySetLifecycleState(ItemLifecycleState.Loose), Is.False);
                Assert.That(item.LifecycleState, Is.EqualTo(ItemLifecycleState.Installed));
                Assert.That(eventCount, Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(itemObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void WorldItem_SameDefinitionInstancesKeepDistinctStableIds()
        {
            var firstObject = new GameObject("SharedName");
            var secondObject = new GameObject("SharedName");
            ItemDefinition definition = ScriptableObject.CreateInstance<ItemDefinition>();
            try
            {
                definition.Configure(
                    "shared_definition",
                    "Shared Definition",
                    ItemSizeClass.Medium,
                    2f,
                    ItemCategory.Miscellaneous,
                    false,
                    true,
                    false);
                WorldItem first = firstObject.AddComponent<WorldItem>();
                WorldItem second = secondObject.AddComponent<WorldItem>();
                first.Configure(definition, ItemLifecycleState.Loose);
                second.Configure(definition, ItemLifecycleState.Loose);

                string firstId = first.InstanceId;
                string secondId = second.InstanceId;

                Assert.That(firstId, Is.Not.Empty);
                Assert.That(secondId, Is.Not.Empty);
                Assert.That(secondId, Is.Not.EqualTo(firstId));

                firstObject.name = "RenamedFirst";
                secondObject.name = "RenamedSecond";
                definition.Configure(
                    "renamed_definition",
                    "Renamed Definition",
                    ItemSizeClass.Medium,
                    2f,
                    ItemCategory.Miscellaneous,
                    false,
                    true,
                    false);

                Assert.That(first.InstanceId, Is.EqualTo(firstId));
                Assert.That(second.InstanceId, Is.EqualTo(secondId));
            }
            finally
            {
                Object.DestroyImmediate(firstObject);
                Object.DestroyImmediate(secondObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void WorldItem_ExplicitInstanceIdIsTrimmedAndBlankAssignmentPreservesIdentity()
        {
            var itemObject = new GameObject("ExplicitWorldItem");
            ItemDefinition definition = ScriptableObject.CreateInstance<ItemDefinition>();
            try
            {
                definition.Configure(
                    "explicit_definition",
                    "Explicit Definition",
                    ItemSizeClass.Small,
                    1f,
                    ItemCategory.Miscellaneous,
                    false,
                    true,
                    false);
                WorldItem item = itemObject.AddComponent<WorldItem>();
                item.Configure(
                    definition,
                    ItemLifecycleState.OnShelf,
                    " shelf_a ",
                    " scene_battery_01 ");

                Assert.That(item.InstanceId, Is.EqualTo("scene_battery_01"));
                Assert.That(item.LocationId, Is.EqualTo("shelf_a"));

                item.AssignInstanceId("  reassigned_item_02  ");
                Assert.That(item.InstanceId, Is.EqualTo("reassigned_item_02"));

                item.AssignInstanceId(" \t ");
                Assert.That(item.InstanceId, Is.EqualTo("reassigned_item_02"));
            }
            finally
            {
                Object.DestroyImmediate(itemObject);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void CarryPoseSolver_OneSampleAlignsLocalHandleToWorldAnchor()
        {
            var sample = new CarryPoseSample(
                new Vector3(0.75f, 0.2f, -0.4f),
                new Vector3(4f, 2f, -3f),
                Quaternion.Euler(0f, 67f, 0f));

            bool solved = CarryPoseSolver.TrySolve(
                new[] { sample },
                1,
                Quaternion.identity,
                out Vector3 position,
                out Quaternion rotation);

            Assert.That(solved, Is.True);
            AssertVector(position + rotation * sample.LocalHandlePosition,
                sample.WorldAnchorPosition);
            Assert.That(Vector3.Dot(rotation * Vector3.up, Vector3.up),
                Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void CarryPoseSolver_TwoSamplesAlignsBothHandlesAndIgnoresSampleOrder()
        {
            var first = new CarryPoseSample(
                new Vector3(-1f, 0f, 0f),
                new Vector3(2f, 1f, -2f),
                Quaternion.identity);
            var second = new CarryPoseSample(
                new Vector3(1f, 0f, 0f),
                new Vector3(2f, 1f, 0f),
                Quaternion.identity);

            Assert.That(
                CarryPoseSolver.TrySolve(
                    new[] { first, second },
                    2,
                    Quaternion.identity,
                    out Vector3 position,
                    out Quaternion rotation),
                Is.True);
            AssertVector(position + rotation * first.LocalHandlePosition,
                first.WorldAnchorPosition);
            AssertVector(position + rotation * second.LocalHandlePosition,
                second.WorldAnchorPosition);

            Assert.That(
                CarryPoseSolver.TrySolve(
                    new[] { second, first },
                    2,
                    Quaternion.identity,
                    out Vector3 reversedPosition,
                    out Quaternion reversedRotation),
                Is.True);
            AssertVector(reversedPosition, position);
            Assert.That(
                Mathf.Abs(Quaternion.Dot(reversedRotation, rotation)),
                Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void CarryPoseSolver_DegenerateSpanUsesFiniteFallbackRotation()
        {
            Quaternion fallback = Quaternion.Euler(0f, 31f, 0f);
            var samples = new[]
            {
                new CarryPoseSample(Vector3.zero, new Vector3(1f, 2f, 3f), Quaternion.identity),
                new CarryPoseSample(Vector3.zero, new Vector3(1f, 2f, 3f), Quaternion.identity)
            };

            bool solved = CarryPoseSolver.TrySolve(
                samples,
                samples.Length,
                fallback,
                out Vector3 position,
                out Quaternion rotation);

            Assert.That(solved, Is.True);
            AssertVector(position, new Vector3(1f, 2f, 3f));
            Assert.That(float.IsFinite(rotation.x), Is.True);
            Assert.That(float.IsFinite(rotation.y), Is.True);
            Assert.That(float.IsFinite(rotation.z), Is.True);
            Assert.That(float.IsFinite(rotation.w), Is.True);
            Assert.That(
                Mathf.Abs(Quaternion.Dot(rotation, fallback.normalized)),
                Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void CarryPoseSolver_RejectsInvalidSampleCount()
        {
            var samples = new[]
            {
                new CarryPoseSample(Vector3.zero, Vector3.zero, Quaternion.identity)
            };

            Assert.That(
                CarryPoseSolver.TrySolve(
                    null,
                    1,
                    Quaternion.identity,
                    out _,
                    out _),
                Is.False);
            Assert.That(
                CarryPoseSolver.TrySolve(
                    samples,
                    0,
                    Quaternion.identity,
                    out _,
                    out _),
                Is.False);
            Assert.That(
                CarryPoseSolver.TrySolve(
                    samples,
                    2,
                    Quaternion.identity,
                    out _,
                    out _),
                Is.False);
        }

        private static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance));
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(Tolerance));
        }
    }
}
