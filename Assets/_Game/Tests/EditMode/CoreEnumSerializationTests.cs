using System;
using AfterClosing.Core.State;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class CoreEnumSerializationTests
    {
        [Serializable]
        private sealed class CoreEnumSnapshot
        {
            public StorePhase storePhase;
            public ClassificationType classificationType;
            public AlertLevel alertLevel;
            public ItemLifecycleState itemLifecycleState;
            public PlayerCaptureState playerCaptureState;
        }

        [Test]
        public void CoreEnums_RoundTripThroughUnityJson()
        {
            var expected = new CoreEnumSnapshot
            {
                storePhase = StorePhase.MissionFailed,
                classificationType = ClassificationType.SoldItem,
                alertLevel = AlertLevel.FullSettlement,
                itemLifecycleState = ItemLifecycleState.Installed,
                playerCaptureState = PlayerCaptureState.Rescued
            };

            string json = JsonUtility.ToJson(expected);
            CoreEnumSnapshot actual = JsonUtility.FromJson<CoreEnumSnapshot>(json);

            Assert.That(actual, Is.Not.Null);
            Assert.That(actual.storePhase, Is.EqualTo(expected.storePhase));
            Assert.That(actual.classificationType, Is.EqualTo(expected.classificationType));
            Assert.That(actual.alertLevel, Is.EqualTo(expected.alertLevel));
            Assert.That(actual.itemLifecycleState, Is.EqualTo(expected.itemLifecycleState));
            Assert.That(actual.playerCaptureState, Is.EqualTo(expected.playerCaptureState));
        }

        [Test]
        public void CoreEnums_KeepStableNumericContracts()
        {
            AssertEnumContract<StorePhase>(
                new[] { "Open", "ClosingWarning", "Closed", "Settlement", "MissionComplete", "MissionFailed" },
                new[] { 0, 1, 2, 3, 4, 5 });
            AssertEnumContract<ClassificationType>(
                new[] { "Unregistered", "DisplayItem", "ReturnItem", "UtilityItem", "LostProperty", "Waste", "SoldItem" },
                new[] { 0, 1, 2, 3, 4, 5, 6 });
            AssertEnumContract<AlertLevel>(
                new[] { "Clear", "Verification", "AisleLockdown", "InventoryMismatch", "FullSettlement" },
                new[] { 0, 1, 2, 3, 4 });
            AssertEnumContract<ItemLifecycleState>(
                new[] { "OnShelf", "Loose", "Carried", "OnCart", "Tagged", "InTransit", "Installed" },
                new[] { 0, 1, 2, 3, 4, 5, 6 });
            AssertEnumContract<PlayerCaptureState>(
                new[] { "Free", "BeingCaptured", "Packaged", "InTransit", "AwaitingRescue", "Escaping", "Rescued" },
                new[] { 0, 1, 2, 3, 4, 5, 6 });
        }

        private static void AssertEnumContract<TEnum>(string[] expectedNames, int[] expectedValues)
            where TEnum : Enum
        {
            string[] actualNames = Enum.GetNames(typeof(TEnum));
            Array rawValues = Enum.GetValues(typeof(TEnum));
            var actualValues = new int[rawValues.Length];
            for (int i = 0; i < rawValues.Length; i++)
            {
                actualValues[i] = Convert.ToInt32(rawValues.GetValue(i));
            }

            Assert.That(actualNames, Is.EqualTo(expectedNames));
            Assert.That(actualValues, Is.EqualTo(expectedValues));
        }
    }
}
