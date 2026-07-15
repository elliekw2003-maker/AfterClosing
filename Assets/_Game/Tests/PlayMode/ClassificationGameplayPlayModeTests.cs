using System;
using System.Collections;
using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class ClassificationGameplayPlayModeTests
    {
        private readonly List<UnityEngine.Object> _createdObjects =
            new List<UnityEngine.Object>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.Destroy(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator UnregisteredPlayer_IsInvalidAfterClosing()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector director = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                12f,
                ClassificationDestinationType.None);
            PlayerClassificationController player = CreatePlayerClassification(
                "Unregistered Player",
                unregistered,
                director,
                time);

            ClassificationScanResult result = player.PerformScan(false);

            Assert.That(result.IsValid, Is.False);
            Assert.That(
                result.DetectedClassification,
                Is.EqualTo(ClassificationType.Unregistered));
            Assert.That(
                result.HasFailure(ClassificationFailureReason.UnregisteredAfterClosing),
                Is.True);
            Assert.That(result.SuspicionAmount, Is.EqualTo(12f).Within(0.0001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisplayLabel_IsValidWhileStationaryInsideZoneAndInvalidAfterExit()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector director = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                12f,
                ClassificationDestinationType.None);
            ClassificationDefinition display = CreateClassification(
                "display_power",
                ClassificationType.DisplayItem,
                StoreMerchandiseCategory.Power,
                15f,
                ClassificationDestinationType.DisplayZone,
                canBePlacedOnDisplay: true);
            PlayerClassificationController player = CreatePlayerClassification(
                "Display Player",
                unregistered,
                director,
                time);
            LabelApplicator applicator = player.gameObject.AddComponent<LabelApplicator>();
            applicator.Configure(player, null, new[] { display });
            DisplayZone zone = CreateDisplayZone(
                "power_display",
                StoreMerchandiseCategory.Power,
                0.08f);

            Assert.That(applicator.TryApplySelected(), Is.True);
            player.EnterDisplayZone(zone);
            ClassificationScanResult valid = player.PerformScan(false);

            Assert.That(valid.IsValid, Is.True);
            Assert.That(valid.Destination, Is.EqualTo(ClassificationDestinationType.DisplayZone));
            Assert.That(player.CurrentClassification.Type, Is.EqualTo(ClassificationType.DisplayItem));

            player.ExitDisplayZone(zone);
            ClassificationScanResult outside = player.PerformScan(false);

            Assert.That(outside.IsValid, Is.False);
            Assert.That(
                outside.HasFailure(ClassificationFailureReason.OutsideDisplayZone),
                Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReturnLabel_AuthorizesPlayerAndWorldItemInsideReturnRoute()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector director = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                12f,
                ClassificationDestinationType.None);
            ClassificationDefinition returnLabel = CreateClassification(
                "return_power",
                ClassificationType.ReturnItem,
                StoreMerchandiseCategory.Power,
                10f,
                ClassificationDestinationType.CustomerServiceReturnCage,
                canBeCollectedByRecoveryCart: true);
            ReturnRoute route = CreateReturnRoute(
                "power_return",
                StoreMerchandiseCategory.Power);
            PlayerClassificationController player = CreatePlayerClassification(
                "Return Player",
                unregistered,
                director,
                time);
            ItemFixture item = CreateItemFixture(time, unregistered);

            Assert.That(player.TryApplyClassification(returnLabel), Is.True);
            player.EnterReturnRoute(route);
            ClassificationScanResult playerResult = player.PerformScan(false);

            Assert.That(playerResult.IsValid, Is.True);
            Assert.That(
                playerResult.Destination,
                Is.EqualTo(ClassificationDestinationType.CustomerServiceReturnCage));

            Assert.That(item.Classification.TryApplyClassification(returnLabel), Is.True);
            item.Classification.EnterReturnRoute(route);

            Assert.That(item.Classification.IsAuthorizedReturn, Is.True);
            Assert.That(item.Classification.ActiveReturnRoute, Is.SameAs(route));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExpiredWorldItemReturnLabel_IsRejectedBeforeComponentUpdate()
        {
            var time = new ManualTimeSource();
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                12f,
                ClassificationDestinationType.None);
            ClassificationDefinition returnLabel = CreateClassification(
                "short_return_power",
                ClassificationType.ReturnItem,
                StoreMerchandiseCategory.Power,
                10f,
                ClassificationDestinationType.CustomerServiceReturnCage,
                canBeCollectedByRecoveryCart: true,
                defaultDuration: 1f);
            ReturnRoute route = CreateReturnRoute(
                "power_return",
                StoreMerchandiseCategory.Power);
            ItemFixture item = CreateItemFixture(time, unregistered);

            Assert.That(item.Classification.TryApplyClassification(returnLabel), Is.True);
            item.Classification.EnterReturnRoute(route);
            Assert.That(item.Classification.IsAuthorizedReturn, Is.True);

            time.Advance(1f);

            Assert.That(
                item.Classification.IsAuthorizedReturn,
                Is.False,
                "Ledger-facing reads must reject expiry without waiting for Update.");
            Assert.That(
                item.Classification.CurrentClassification.Type,
                Is.EqualTo(ClassificationType.ReturnItem),
                "The read remains side-effect free; Update publishes the transition.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StockLeavingSlot_OpensOneMismatchAfterGraceAndRaisesAlertOnce()
        {
            var time = new ManualTimeSource();
            StockFixture fixture = CreateStockFixture(time, graceDuration: 5f);
            int mismatchOpenedCount = 0;
            int alertIncidentOpenedCount = 0;
            fixture.Slot.EvaluationChanged += evaluation =>
            {
                if (evaluation.MismatchOpened)
                {
                    mismatchOpenedCount++;
                }
            };
            fixture.Alert.AlertChanged += change =>
            {
                if (change.IncidentOpened)
                {
                    alertIncidentOpenedCount++;
                }
            };

            fixture.Ledger.EvaluateNow();
            Assert.That(fixture.Ledger.GetState(fixture.Slot), Is.EqualTo(StockEntryState.InSlot));

            fixture.Item.WorldItem.transform.position = Vector3.right * 10f;
            Physics.SyncTransforms();
            fixture.Ledger.EvaluateNow();

            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.GracePeriod));
            Assert.That(fixture.Alert.ActiveIncidentCount, Is.Zero);

            time.Advance(5f);
            fixture.Ledger.EvaluateNow();
            float scoreAfterOpening = fixture.Alert.Score;
            fixture.Ledger.EvaluateNow();

            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.Mismatched));
            Assert.That(fixture.Ledger.ActiveMismatchCount, Is.EqualTo(1));
            Assert.That(fixture.Alert.ActiveIncidentCount, Is.EqualTo(1));
            Assert.That(fixture.Alert.Level, Is.EqualTo(AlertLevel.InventoryMismatch));
            Assert.That(fixture.Alert.Score, Is.EqualTo(scoreAfterOpening).Within(0.0001f));
            Assert.That(mismatchOpenedCount, Is.EqualTo(1));
            Assert.That(alertIncidentOpenedCount, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator StockMismatchDuringOpen_WaitsUntilClosedAndThenOpensOneIncident()
        {
            var time = new ManualTimeSource();
            StockFixture fixture = CreateStockFixture(
                time,
                graceDuration: 5f,
                phase: StorePhase.Open);
            int alertIncidentOpenedCount = 0;
            fixture.Alert.AlertChanged += change =>
            {
                if (change.IncidentOpened)
                {
                    alertIncidentOpenedCount++;
                }
            };

            fixture.Ledger.EvaluateNow();
            fixture.Item.WorldItem.transform.position = Vector3.right * 10f;
            Physics.SyncTransforms();
            fixture.Ledger.EvaluateNow();

            time.Advance(5f);
            fixture.Ledger.EvaluateNow();

            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.Mismatched),
                "The absolute-time grace period should continue during Open.");
            Assert.That(fixture.Alert.ActiveIncidentCount, Is.Zero);
            Assert.That(fixture.Alert.Score, Is.Zero);
            Assert.That(alertIncidentOpenedCount, Is.Zero);

            fixture.PhaseDirector.ForcePhase(StorePhase.Closed);

            Assert.That(fixture.Alert.ActiveIncidentCount, Is.EqualTo(1));
            Assert.That(fixture.Alert.Level, Is.EqualTo(AlertLevel.InventoryMismatch));
            Assert.That(alertIncidentOpenedCount, Is.EqualTo(1));

            fixture.PhaseDirector.ForcePhase(StorePhase.Closed);
            fixture.Ledger.EvaluateNow();

            Assert.That(fixture.Alert.ActiveIncidentCount, Is.EqualTo(1));
            Assert.That(alertIncidentOpenedCount, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReturnLabelAndRoute_KeepRemovedStockAuthorizedBeyondGrace()
        {
            var time = new ManualTimeSource();
            StockFixture fixture = CreateStockFixture(time, graceDuration: 5f);
            ClassificationDefinition returnLabel = CreateClassification(
                "return_power",
                ClassificationType.ReturnItem,
                StoreMerchandiseCategory.Power,
                10f,
                ClassificationDestinationType.CustomerServiceReturnCage,
                canBeCollectedByRecoveryCart: true);
            ReturnRoute route = CreateReturnRoute(
                "power_return",
                StoreMerchandiseCategory.Power);

            fixture.Ledger.EvaluateNow();
            fixture.Item.WorldItem.transform.position = Vector3.right * 10f;
            Physics.SyncTransforms();
            fixture.Ledger.EvaluateNow();
            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.GracePeriod));

            Assert.That(fixture.Item.Classification.TryApplyClassification(returnLabel), Is.True);
            fixture.Item.Classification.EnterReturnRoute(route);

            fixture.Ledger.EvaluateNow();
            time.Advance(20f);
            fixture.Ledger.EvaluateNow();

            Assert.That(fixture.Item.Classification.IsAuthorizedReturn, Is.True);
            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.AuthorizedReturn));
            Assert.That(fixture.Slot.LastEvaluation.MismatchOpened, Is.False);
            Assert.That(fixture.Ledger.ActiveMismatchCount, Is.Zero);
            Assert.That(fixture.Alert.ActiveIncidentCount, Is.Zero);
            Assert.That(fixture.Alert.Score, Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InstalledStock_BecomesExemptAndClosesItsOpenIncident()
        {
            var time = new ManualTimeSource();
            StockFixture fixture = CreateStockFixture(time, graceDuration: 0f);

            fixture.Ledger.EvaluateNow();
            fixture.Item.WorldItem.transform.position = Vector3.right * 10f;
            Physics.SyncTransforms();
            fixture.Ledger.EvaluateNow();

            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.Mismatched));
            Assert.That(fixture.Alert.IsIncidentOpen(fixture.Slot.SourceId), Is.True);

            Assert.That(
                fixture.Item.WorldItem.TrySetLifecycleState(
                    ItemLifecycleState.Installed,
                    "village_generator"),
                Is.True);
            fixture.Ledger.EvaluateNow();

            Assert.That(
                fixture.Ledger.GetState(fixture.Slot),
                Is.EqualTo(StockEntryState.ExemptInstalled));
            Assert.That(fixture.Slot.LastEvaluation.MismatchClosed, Is.True);
            Assert.That(fixture.Ledger.ActiveMismatchCount, Is.Zero);
            Assert.That(fixture.Alert.IsIncidentOpen(fixture.Slot.SourceId), Is.False);
            Assert.That(fixture.Alert.ActiveIncidentCount, Is.Zero);
            yield return null;
        }

        private StorePhaseDirector CreatePhaseDirector(
            ManualTimeSource time,
            StorePhase phase)
        {
            StoreScheduleDefinition schedule = Track(
                ScriptableObject.CreateInstance<StoreScheduleDefinition>());
            schedule.Configure(
                30f,
                10f,
                30f,
                Array.Empty<StoreAnnouncementCueDefinition>(),
                Array.Empty<StoreLightingCueDefinition>(),
                Array.Empty<StoreDeviceCueDefinition>(),
                Array.Empty<StoreAiActivationCueDefinition>());

            GameObject root = Track(new GameObject("Store Phase Director"));
            root.SetActive(false);
            StorePhaseDirector director = root.AddComponent<StorePhaseDirector>();
            director.Configure(schedule, time, automaticTick: false, startRunning: false);
            director.ForcePhase(phase);
            return director;
        }

        private PlayerClassificationController CreatePlayerClassification(
            string name,
            ClassificationDefinition unregistered,
            StorePhaseDirector director,
            ManualTimeSource time)
        {
            GameObject root = Track(new GameObject(name));
            PlayerClassificationController controller =
                root.AddComponent<PlayerClassificationController>();
            controller.Configure(
                unregistered,
                null,
                null,
                null,
                director,
                time,
                automaticScan: false);
            return controller;
        }

        private DisplayZone CreateDisplayZone(
            string id,
            StoreMerchandiseCategory category,
            float maximumMovementSpeed)
        {
            GameObject root = Track(new GameObject(id));
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.enabled = false;
            DisplayZone zone = root.AddComponent<DisplayZone>();
            zone.Configure(id, category, maximumMovementSpeed, 0, trigger);
            return zone;
        }

        private ReturnRoute CreateReturnRoute(
            string id,
            StoreMerchandiseCategory category)
        {
            GameObject root = Track(new GameObject(id));
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.enabled = false;
            ReturnRoute route = root.AddComponent<ReturnRoute>();
            route.Configure(
                id,
                "customer_service_return_cage",
                root.transform,
                category,
                0,
                trigger);
            return route;
        }

        private StockFixture CreateStockFixture(
            ManualTimeSource time,
            float graceDuration,
            StorePhase phase = StorePhase.Closed)
        {
            StorePhaseDirector phaseDirector = CreatePhaseDirector(time, phase);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                12f,
                ClassificationDestinationType.None);
            ItemFixture item = CreateItemFixture(time, unregistered);

            GameObject alertRoot = Track(new GameObject("Toy Aisle Alert"));
            ZoneAlertController alert = alertRoot.AddComponent<ZoneAlertController>();
            alert.Configure(
                10f,
                25f,
                50f,
                100f,
                2f,
                120f,
                0f,
                time,
                automaticTick: false);

            GameObject slotRoot = Track(new GameObject("Battery Stock Slot"));
            BoxCollider trigger = slotRoot.AddComponent<BoxCollider>();
            trigger.size = Vector3.one * 4f;
            trigger.isTrigger = true;
            StockSlot slot = slotRoot.AddComponent<StockSlot>();
            slot.Configure(
                "battery_9v",
                item.Definition,
                item.WorldItem,
                item.Classification,
                trigger,
                graceDuration,
                50f,
                alert);

            item.WorldItem.transform.position = slotRoot.transform.position;
            Physics.SyncTransforms();

            GameObject ledgerRoot = Track(new GameObject("Stock Ledger"));
            StockLedger ledger = ledgerRoot.AddComponent<StockLedger>();
            ledger.Configure(
                new[] { slot },
                time,
                automaticTick: false,
                phaseDirector: phaseDirector);
            return new StockFixture(item, slot, ledger, alert, phaseDirector);
        }

        private ItemFixture CreateItemFixture(
            ManualTimeSource time,
            ClassificationDefinition unregistered)
        {
            ItemDefinition definition = Track(
                ScriptableObject.CreateInstance<ItemDefinition>());
            definition.Configure(
                "battery_9v_large",
                "9V Battery",
                ItemSizeClass.Heavy,
                3f,
                ItemCategory.Power,
                canEnterInventory: false,
                canReceiveLabel: true,
                isMissionItem: true);

            GameObject root = Track(new GameObject("9V Battery"));
            WorldItem worldItem = root.AddComponent<WorldItem>();
            worldItem.Configure(
                definition,
                ItemLifecycleState.OnShelf,
                "battery_stock_slot",
                "battery-instance");
            WorldItemClassificationController classification =
                root.AddComponent<WorldItemClassificationController>();
            classification.Configure(
                worldItem,
                unregistered,
                time,
                automaticExpiry: false);
            return new ItemFixture(definition, worldItem, classification);
        }

        private ClassificationDefinition CreateClassification(
            string id,
            ClassificationType type,
            StoreMerchandiseCategory category,
            float invalidSuspicion,
            ClassificationDestinationType destination,
            bool canBeCollectedByRecoveryCart = false,
            bool canBePlacedOnDisplay = false,
            float defaultDuration = 300f)
        {
            ClassificationDefinition definition = Track(
                ScriptableObject.CreateInstance<ClassificationDefinition>());
            definition.Configure(
                id,
                type,
                id,
                defaultDuration,
                category,
                allowsEmployeeArea: false,
                canBeCollectedByRecoveryCart: canBeCollectedByRecoveryCart,
                canBePlacedOnDisplay: canBePlacedOnDisplay,
                invalidSuspicionAmount: invalidSuspicion,
                destination: destination);
            return definition;
        }

        private T Track<T>(T created) where T : UnityEngine.Object
        {
            _createdObjects.Add(created);
            return created;
        }

        private readonly struct ItemFixture
        {
            public ItemFixture(
                ItemDefinition definition,
                WorldItem worldItem,
                WorldItemClassificationController classification)
            {
                Definition = definition;
                WorldItem = worldItem;
                Classification = classification;
            }

            public ItemDefinition Definition { get; }
            public WorldItem WorldItem { get; }
            public WorldItemClassificationController Classification { get; }
        }

        private readonly struct StockFixture
        {
            public StockFixture(
                ItemFixture item,
                StockSlot slot,
                StockLedger ledger,
                ZoneAlertController alert,
                StorePhaseDirector phaseDirector)
            {
                Item = item;
                Slot = slot;
                Ledger = ledger;
                Alert = alert;
                PhaseDirector = phaseDirector;
            }

            public ItemFixture Item { get; }
            public StockSlot Slot { get; }
            public StockLedger Ledger { get; }
            public ZoneAlertController Alert { get; }
            public StorePhaseDirector PhaseDirector { get; }
        }
    }
}
