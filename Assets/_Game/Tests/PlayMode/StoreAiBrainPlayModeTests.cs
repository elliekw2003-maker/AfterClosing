using System;
using System.Collections;
using System.Collections.Generic;
using AfterClosing.AI;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class StoreAiBrainPlayModeTests
    {
        private readonly List<UnityEngine.Object> _created =
            new List<UnityEngine.Object>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.Destroy(_created[i]);
                }
            }

            _created.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Auditor_StaysDormantUntilStoreAiActivation()
        {
            AuditorBrain auditor = CreateAuditor(Array.Empty<PlayerClassificationController>());

            Assert.That(auditor.State, Is.EqualTo(AuditorState.Dormant));
            auditor.Tick(10f);
            Assert.That(auditor.State, Is.EqualTo(AuditorState.Dormant));

            auditor.SetStoreAiActive(true);
            Assert.That(auditor.State, Is.EqualTo(AuditorState.Patrol));

            auditor.SetStoreAiActive(false);
            Assert.That(auditor.State, Is.EqualTo(AuditorState.Dormant));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisablingPhaseBinder_DeactivatesBoundAuditor()
        {
            AuditorBrain auditor = CreateAuditor(
                Array.Empty<PlayerClassificationController>());
            GameObject binderRoot = Track(new GameObject("Store AI Binder"));
            StoreAiPhaseBinder binder = binderRoot.AddComponent<StoreAiPhaseBinder>();
            binder.Configure(null, null, new MonoBehaviour[] { auditor });
            auditor.SetStoreAiActive(true);
            Assert.That(auditor.IsStoreAiActive, Is.True);

            binder.enabled = false;
            yield return null;

            Assert.That(auditor.IsStoreAiActive, Is.False);
            Assert.That(auditor.State, Is.EqualTo(AuditorState.Dormant));
        }

        [UnityTest]
        public IEnumerator Auditor_AutonomousAcquisitionSkipsValidStationaryDisplayItem()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector phaseDirector = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                ClassificationDestinationType.None);
            ClassificationDefinition display = CreateClassification(
                "display_power",
                ClassificationType.DisplayItem,
                StoreMerchandiseCategory.Power,
                ClassificationDestinationType.DisplayZone);
            PlayerClassificationController target = CreateTarget(
                unregistered,
                phaseDirector,
                time,
                out PlayerCaptureController capture);
            DisplayZone zone = CreateDisplayZone(StoreMerchandiseCategory.Power);
            Assert.That(target.TryApplyClassification(display), Is.True);
            target.EnterDisplayZone(zone);
            Assert.That(target.PerformScan(false).IsValid, Is.True);

            AuditorBrain auditor = CreateAuditor(new[] { target }, scanDuration: 0f);
            auditor.SetStoreAiActive(true);
            auditor.Tick(0f);

            Assert.That(auditor.State, Is.EqualTo(AuditorState.Patrol));
            Assert.That(auditor.CurrentTarget, Is.Null);
            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.Free));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Auditor_ValidDisplayDoesNotStarveLaterUnregisteredTarget()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector phaseDirector = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered_priority",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                ClassificationDestinationType.None);
            ClassificationDefinition display = CreateClassification(
                "display_priority",
                ClassificationType.DisplayItem,
                StoreMerchandiseCategory.Power,
                ClassificationDestinationType.DisplayZone);
            PlayerClassificationController validDisplay = CreateTarget(
                unregistered,
                phaseDirector,
                time,
                out _);
            DisplayZone zone = CreateDisplayZone(StoreMerchandiseCategory.Power);
            Assert.That(validDisplay.TryApplyClassification(display), Is.True);
            validDisplay.EnterDisplayZone(zone);
            PlayerClassificationController unregisteredTarget = CreateTarget(
                unregistered,
                phaseDirector,
                time,
                out _);

            AuditorBrain auditor = CreateAuditor(
                new[] { validDisplay, unregisteredTarget },
                scanDuration: 0f);
            auditor.SetStoreAiActive(true);
            auditor.Tick(0f);

            Assert.That(auditor.State, Is.EqualTo(AuditorState.ScanTarget));
            Assert.That(auditor.CurrentTarget, Is.SameAs(unregisteredTarget));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Auditor_UnreachableApproachFallsBackToSearch()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector phaseDirector = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered_unreachable",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                ClassificationDestinationType.None);
            PlayerClassificationController target = CreateTarget(
                unregistered,
                phaseDirector,
                time,
                out _);
            target.transform.position = new Vector3(20f, 0f, 0f);
            AuditorBrain auditor = CreateAuditor(
                new[] { target },
                scanDuration: 0f,
                allowFallbackMovement: false);
            auditor.SetStoreAiActive(true);
            auditor.Tick(0f);
            auditor.Tick(0f);
            Assert.That(auditor.State, Is.EqualTo(AuditorState.ApproachTarget));

            auditor.Tick(4.1f);

            Assert.That(auditor.State, Is.EqualTo(AuditorState.SearchArea));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Auditor_UsesCaptureWindupBeforePackagingUnregisteredPlayer()
        {
            var time = new ManualTimeSource();
            StorePhaseDirector phaseDirector = CreatePhaseDirector(time, StorePhase.Closed);
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                ClassificationDestinationType.None);
            PlayerClassificationController target = CreateTarget(
                unregistered,
                phaseDirector,
                time,
                out PlayerCaptureController capture);
            AuditorBrain auditor = CreateAuditor(
                new[] { target },
                scanDuration: 0f,
                captureDuration: 0.5f);
            target.transform.position = auditor.transform.position;
            Physics.SyncTransforms();

            auditor.SetStoreAiActive(true);
            auditor.Tick(0f);
            auditor.Tick(0f);
            auditor.Tick(0f);

            Assert.That(auditor.State, Is.EqualTo(AuditorState.CaptureTarget));
            Assert.That(
                capture.State,
                Is.EqualTo(PlayerCaptureState.Free),
                "Entering capture range must telegraph before controls are locked.");

            auditor.Tick(0.49f);
            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.Free));

            auditor.Tick(0.01f);

            Assert.That(auditor.State, Is.EqualTo(AuditorState.TransportTarget));
            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.InTransit));
            Assert.That(capture.CurrentPackage, Is.Not.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecoveryCart_LoadsDeliversAndLeavesPackageRescuable()
        {
            GameObject playerRoot = Track(new GameObject("Captured Player"));
            PlayerCaptureController capture =
                playerRoot.AddComponent<PlayerCaptureController>();
            GameObject captor = Track(new GameObject("Captor"));
            PlayerPackage package = CreatePackage("Recovery Package");
            Assert.That(capture.TryBeginCapture(captor), Is.True);
            Assert.That(capture.TryPackage(package), Is.True);

            GameObject destinationRoot = Track(new GameObject("Return Cage"));
            TransportDestination destination =
                destinationRoot.AddComponent<TransportDestination>();
            destination.Configure("return_cage", destinationRoot.transform);

            GameObject cartRoot = Track(new GameObject("Recovery Cart"));
            cartRoot.SetActive(false);
            NavMeshAgent agent = cartRoot.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            RecoveryCartBrain cart = cartRoot.AddComponent<RecoveryCartBrain>();
            cartRoot.SetActive(true);
            cart.Configure(
                null,
                agent,
                null,
                cartRoot.transform,
                destination,
                automaticTick: false,
                allowFallbackMovement: true);
            cart.SetStoreAiActive(true);

            Assert.That(cart.TryRequestPickup(package, destination), Is.True);
            cart.Tick(0f);
            Assert.That(cart.State, Is.EqualTo(RecoveryCartState.Loading));
            cart.Tick(0f);
            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.InTransit));
            cart.Tick(0f);
            Assert.That(cart.State, Is.EqualTo(RecoveryCartState.Delivering));
            cart.Tick(0f);

            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.AwaitingRescue));
            Assert.That(destination.Contains(package), Is.True);
            Assert.That(cart.HasTransportJob, Is.False);

            GameObject rescuer = Track(new GameObject("Rescuer"));
            Assert.That(capture.TryRescue(rescuer), Is.True);
            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.Free));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecoveryCart_AutoCollectsAuthorizedReturnWorldItem()
        {
            ClassificationDefinition unregistered = CreateClassification(
                "unregistered_item",
                ClassificationType.Unregistered,
                StoreMerchandiseCategory.Any,
                ClassificationDestinationType.None);
            ClassificationDefinition returnItem = CreateClassification(
                "return_item",
                ClassificationType.ReturnItem,
                StoreMerchandiseCategory.Any,
                ClassificationDestinationType.CustomerServiceReturnCage);
            ItemDefinition itemDefinition = Track(
                ScriptableObject.CreateInstance<ItemDefinition>());
            itemDefinition.Configure(
                "returnable_battery",
                "Returnable Battery",
                ItemSizeClass.Heavy,
                10f,
                ItemCategory.Power,
                canEnterInventory: false,
                canReceiveLabel: true,
                isMissionItem: false);

            GameObject itemRoot = Track(new GameObject("Returnable Battery"));
            Rigidbody body = itemRoot.AddComponent<Rigidbody>();
            WorldItem worldItem = itemRoot.AddComponent<WorldItem>();
            worldItem.Configure(itemDefinition, ItemLifecycleState.Loose);
            CarryableObject carryable = itemRoot.AddComponent<CarryableObject>();
            carryable.Configure(worldItem, body, Array.Empty<CarryHandle>());
            WorldItemClassificationController itemClassification =
                itemRoot.AddComponent<WorldItemClassificationController>();
            itemClassification.Configure(worldItem, unregistered, automaticExpiry: false);
            Assert.That(itemClassification.TryApplyClassification(returnItem), Is.True);

            GameObject destinationRoot = Track(new GameObject("Item Return Cage"));
            TransportDestination destination =
                destinationRoot.AddComponent<TransportDestination>();
            destination.Configure("item_return_cage", destinationRoot.transform);
            GameObject routeRoot = Track(new GameObject("Item Return Route"));
            BoxCollider routeTrigger = routeRoot.AddComponent<BoxCollider>();
            routeTrigger.isTrigger = true;
            ReturnRoute route = routeRoot.AddComponent<ReturnRoute>();
            route.Configure(
                "item_route",
                destination.DestinationId,
                destination.transform,
                StoreMerchandiseCategory.Any,
                1,
                routeTrigger);
            itemClassification.EnterReturnRoute(route);
            Assert.That(itemClassification.IsAuthorizedReturn, Is.True);

            GameObject cartRoot = Track(new GameObject("Item Recovery Cart"));
            cartRoot.SetActive(false);
            NavMeshAgent agent = cartRoot.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            RecoveryCartBrain cart = cartRoot.AddComponent<RecoveryCartBrain>();
            cartRoot.SetActive(true);
            cart.Configure(
                null,
                agent,
                null,
                cartRoot.transform,
                destination,
                automaticTick: false,
                allowFallbackMovement: true,
                returnItemTargets: new[] { itemClassification });
            cart.SetStoreAiActive(true);

            cart.Tick(0f);
            Assert.That(cart.State, Is.EqualTo(RecoveryCartState.Loading));
            cart.Tick(0f);
            Assert.That(worldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.InTransit));
            cart.Tick(0f);
            Assert.That(cart.State, Is.EqualTo(RecoveryCartState.Delivering));
            cart.Tick(0f);

            Assert.That(cart.HasTransportJob, Is.False);
            Assert.That(worldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Loose));
            Assert.That(worldItem.LocationId, Is.EqualTo(destination.DestinationId));
            Assert.That(carryable.IsAttached, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecoveryCart_UnreachablePickupParksPackageForRescue()
        {
            GameObject playerRoot = Track(new GameObject("Unreachable Captured Player"));
            PlayerCaptureController capture =
                playerRoot.AddComponent<PlayerCaptureController>();
            GameObject captor = Track(new GameObject("Unreachable Captor"));
            PlayerPackage package = CreatePackage("Unreachable Package");
            package.transform.position = new Vector3(20f, 0f, 0f);
            Assert.That(capture.TryBeginCapture(captor), Is.True);
            Assert.That(capture.TryPackage(package), Is.True);

            GameObject destinationRoot = Track(new GameObject("Unreachable Return Cage"));
            TransportDestination destination =
                destinationRoot.AddComponent<TransportDestination>();
            destination.Configure("unreachable_return_cage", destinationRoot.transform);
            GameObject cartRoot = Track(new GameObject("Unreachable Recovery Cart"));
            cartRoot.SetActive(false);
            NavMeshAgent agent = cartRoot.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            RecoveryCartBrain cart = cartRoot.AddComponent<RecoveryCartBrain>();
            cartRoot.SetActive(true);
            cart.Configure(
                null,
                agent,
                null,
                cartRoot.transform,
                destination,
                automaticTick: false,
                allowFallbackMovement: false);
            cart.SetStoreAiActive(true);
            Assert.That(cart.TryRequestPickup(package, destination), Is.True);

            cart.Tick(16.1f);

            Assert.That(cart.HasTransportJob, Is.False);
            Assert.That(capture.State, Is.EqualTo(PlayerCaptureState.AwaitingRescue));
            Assert.That(package.CarrierAnchor, Is.Null);
            yield return null;
        }

        private AuditorBrain CreateAuditor(
            PlayerClassificationController[] targets,
            float scanDuration = 0f,
            float captureDuration = 0.5f,
            bool allowFallbackMovement = true)
        {
            AIArchetypeDefinition archetype = Track(
                ScriptableObject.CreateInstance<AIArchetypeDefinition>());
            archetype.Configure(
                "auditor_test",
                2f,
                3f,
                2f,
                20f,
                180f,
                1f,
                0.05f,
                5f,
                scanDuration,
                2f,
                captureDuration,
                1f,
                1f,
                1f,
                2f);

            PlayerPackage package = CreatePackage("Auditor Package");
            GameObject root = Track(new GameObject("Auditor"));
            root.SetActive(false);
            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            AuditorBrain auditor = root.AddComponent<AuditorBrain>();
            root.SetActive(true);
            auditor.Configure(
                archetype,
                agent,
                null,
                null,
                null,
                Array.Empty<StockSlot>(),
                targets,
                package,
                root.transform,
                null,
                recoveryCart: null,
                automaticTick: false,
                allowFallbackMovement: allowFallbackMovement);
            return auditor;
        }

        private PlayerClassificationController CreateTarget(
            ClassificationDefinition unregistered,
            StorePhaseDirector phaseDirector,
            ManualTimeSource time,
            out PlayerCaptureController capture)
        {
            GameObject root = Track(new GameObject("Classification Target"));
            PlayerClassificationController classification =
                root.AddComponent<PlayerClassificationController>();
            capture = root.AddComponent<PlayerCaptureController>();
            classification.Configure(
                unregistered,
                null,
                null,
                null,
                phaseDirector,
                time,
                automaticScan: false);
            capture.Configure(null, null, null);
            return classification;
        }

        private PlayerPackage CreatePackage(string name)
        {
            GameObject root = Track(new GameObject(name));
            PlayerPackage package = root.AddComponent<PlayerPackage>();
            package.Configure(root.transform);
            return package;
        }

        private DisplayZone CreateDisplayZone(StoreMerchandiseCategory category)
        {
            GameObject root = Track(new GameObject("Display Zone"));
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.enabled = false;
            DisplayZone zone = root.AddComponent<DisplayZone>();
            zone.Configure("display_zone", category, 0.1f, 0, trigger);
            return zone;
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
            GameObject root = Track(new GameObject("Phase Director"));
            root.SetActive(false);
            StorePhaseDirector director = root.AddComponent<StorePhaseDirector>();
            director.Configure(
                schedule,
                time,
                automaticTick: false,
                startRunning: false);
            director.ForcePhase(phase);
            return director;
        }

        private ClassificationDefinition CreateClassification(
            string id,
            ClassificationType type,
            StoreMerchandiseCategory category,
            ClassificationDestinationType destination)
        {
            ClassificationDefinition definition = Track(
                ScriptableObject.CreateInstance<ClassificationDefinition>());
            definition.Configure(
                id,
                type,
                id,
                300f,
                category,
                allowsEmployeeArea: false,
                canBeCollectedByRecoveryCart: type == ClassificationType.ReturnItem,
                canBePlacedOnDisplay: type == ClassificationType.DisplayItem,
                invalidSuspicionAmount: 12f,
                destination: destination);
            return definition;
        }

        private T Track<T>(T created) where T : UnityEngine.Object
        {
            _created.Add(created);
            return created;
        }
    }
}
