using System.Collections;
using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class PlayerCapturePlayModeTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.Destroy(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BeginningCapture_LocksInputMovementAndInteraction()
        {
            PlayerFixture player = CreatePlayer("Captured Player");
            GameObject captor = Track(new GameObject("Auditor"));
            yield return null;

            Assert.That(player.Capture.TryBeginCapture(captor), Is.True);

            Assert.That(player.Capture.State, Is.EqualTo(PlayerCaptureState.BeingCaptured));
            Assert.That(player.Controller.IsInputEnabled, Is.False);
            Assert.That(player.Motor.IsMovementLocked, Is.True);
            Assert.That(player.Interactor.IsInteractionEnabled, Is.False);
            Assert.That(player.Root.activeSelf, Is.True, "Capture must not delete or disable the player.");
        }

        [UnityTest]
        public IEnumerator Packaging_KeepsActivePlayerAttachedToOccupantAnchor()
        {
            PlayerFixture player = CreatePlayer("Packaged Player");
            GameObject captor = Track(new GameObject("Auditor"));
            PackageFixture package = CreatePackage();
            yield return null;

            Assert.That(player.Capture.TryBeginCapture(captor), Is.True);
            Assert.That(player.Capture.TryPackage(package.Package), Is.True);

            Assert.That(player.Capture.State, Is.EqualTo(PlayerCaptureState.Packaged));
            Assert.That(package.Package.Occupant, Is.SameAs(player.Capture));
            Assert.That(player.Root.transform.position, Is.EqualTo(package.Anchor.position));
            Assert.That(
                player.Root.transform.parent,
                Is.Null,
                "The player must remain outside the package hierarchy so package deactivation stays safe.");
            Assert.That(player.Motor.IsSimulationSuspended, Is.True);
            Assert.That(player.Root.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator TransitDeliveryAndRescue_RestoreControlsAndDoNotDuplicateEvents()
        {
            PlayerFixture player = CreatePlayer("Transported Player");
            GameObject captor = Track(new GameObject("Auditor"));
            GameObject rescuer = Track(new GameObject("Rescuer"));
            PackageFixture package = CreatePackage();
            Transform carrier = CreateChild(Track(new GameObject("Recovery Cart")), "Carrier Anchor");
            TransportDestination destination = CreateDestination();
            int captureCount = 0;
            int packageCount = 0;
            int rescueCount = 0;
            player.Capture.CaptureBegan += _ => captureCount++;
            player.Capture.PackageAttached += _ => packageCount++;
            player.Capture.RescueCompleted += _ => rescueCount++;
            yield return null;

            Assert.That(player.Capture.TryBeginCapture(captor), Is.True);
            Assert.That(player.Capture.TryBeginCapture(captor), Is.True);
            Assert.That(player.Capture.TryPackage(package.Package), Is.True);
            Assert.That(player.Capture.TryPackage(package.Package), Is.True);
            Assert.That(player.Capture.TryBeginTransit(carrier), Is.True);
            Assert.That(player.Capture.TryBeginTransit(carrier), Is.True);
            Assert.That(player.Capture.TryDeliver(destination), Is.True);
            Assert.That(player.Capture.TryDeliver(destination), Is.True);
            Assert.That(player.Capture.TryRescue(rescuer), Is.True);
            Assert.That(player.Capture.TryRescue(rescuer), Is.False);

            Assert.That(captureCount, Is.EqualTo(1));
            Assert.That(packageCount, Is.EqualTo(1));
            Assert.That(rescueCount, Is.EqualTo(1));
            Assert.That(player.Capture.State, Is.EqualTo(PlayerCaptureState.Free));
            Assert.That(player.Controller.IsInputEnabled, Is.True);
            Assert.That(player.Motor.IsMovementLocked, Is.False);
            Assert.That(player.Motor.IsSimulationSuspended, Is.False);
            Assert.That(player.Interactor.IsInteractionEnabled, Is.True);
            Assert.That(package.Package.Occupant, Is.Null);
            Assert.That(player.Root.transform.parent, Is.Null);
            Assert.That(
                player.Root.transform.position,
                Is.EqualTo(package.ReleaseAnchor.position));
        }

        [UnityTest]
        public IEnumerator PackageRescueInteractable_RescuesOccupantImmediately()
        {
            PlayerFixture player = CreatePlayer("Interactable Rescue Player");
            GameObject captor = Track(new GameObject("Auditor"));
            GameObject rescuer = Track(new GameObject("Rescuer"));
            PlayerInteractor rescuerInteractor = rescuer.AddComponent<PlayerInteractor>();
            PackageFixture package = CreatePackage();
            PackageRescueInteractable interactable =
                package.Root.AddComponent<PackageRescueInteractable>();
            interactable.Configure(package.Package, 0f);
            yield return null;

            player.Capture.TryBeginCapture(captor);
            player.Capture.TryPackage(package.Package);
            player.Capture.TryAwaitRescue();
            var context = new InteractionContext(rescuer, rescuerInteractor);

            Assert.That(interactable.CanInteract(context), Is.True);
            interactable.Interact(context);

            Assert.That(player.Capture.State, Is.EqualTo(PlayerCaptureState.Free));
            Assert.That(package.Package.IsSealed, Is.False);
        }

        [UnityTest]
        public IEnumerator DisablingOccupiedPackage_CleansCaptureAndRestoresPlayer()
        {
            PlayerFixture player = CreatePlayer("Cleanup Player");
            GameObject captor = Track(new GameObject("Auditor"));
            PackageFixture package = CreatePackage();
            yield return null;

            player.Capture.TryBeginCapture(captor);
            player.Capture.TryPackage(package.Package);
            package.Root.SetActive(false);
            yield return null;

            Assert.That(player.Capture.State, Is.EqualTo(PlayerCaptureState.Free));
            Assert.That(player.Controller.IsInputEnabled, Is.True);
            Assert.That(player.Motor.IsSimulationSuspended, Is.False);
            Assert.That(player.Root.transform.parent, Is.Null);
        }

        [UnityTest]
        public IEnumerator DelayedRescue_RevalidatesDistanceBeforeCompletion()
        {
            PlayerFixture player = CreatePlayer("Delayed Rescue Player");
            GameObject captor = Track(new GameObject("Delayed Rescue Auditor"));
            GameObject rescuer = Track(new GameObject("Delayed Rescuer"));
            PlayerInteractor rescuerInteractor = rescuer.AddComponent<PlayerInteractor>();
            PackageFixture package = CreatePackage();
            PackageRescueInteractable interactable =
                package.Root.AddComponent<PackageRescueInteractable>();
            interactable.Configure(package.Package, 0.02f, 2f);
            yield return null;

            player.Capture.TryBeginCapture(captor);
            player.Capture.TryPackage(package.Package);
            player.Capture.TryAwaitRescue();
            var context = new InteractionContext(rescuer, rescuerInteractor);
            Assert.That(interactable.CanInteract(context), Is.True);
            interactable.Interact(context);
            rescuer.transform.position = Vector3.right * 10f;

            yield return new WaitForSeconds(0.03f);

            Assert.That(player.Capture.State, Is.EqualTo(PlayerCaptureState.AwaitingRescue));
            Assert.That(package.Package.IsSealed, Is.True);
        }

        private PlayerFixture CreatePlayer(string name)
        {
            GameObject root = Track(new GameObject(name));
            CharacterController characterController = root.AddComponent<CharacterController>();
            PlayerMotor motor = root.AddComponent<PlayerMotor>();
            motor.Configure(characterController, null, ~0, ~0);
            PlayerInteractor interactor = root.AddComponent<PlayerInteractor>();
            interactor.Configure(root.transform, 2.5f, ~0, ~0);
            PlayerController controller = root.AddComponent<PlayerController>();
            controller.Configure(null, motor, null, interactor);
            PlayerCaptureController capture = root.AddComponent<PlayerCaptureController>();
            capture.Configure(controller, motor, interactor);
            return new PlayerFixture(root, controller, motor, interactor, capture);
        }

        private PackageFixture CreatePackage()
        {
            GameObject root = Track(new GameObject("Player Package"));
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(1f, 1.6f, 1f);
            collider.center = new Vector3(0f, 0.8f, 0f);
            Transform anchor = CreateChild(root, "Occupant Anchor");
            Transform releaseAnchor = CreateChild(root, "Release Anchor");
            releaseAnchor.localPosition = new Vector3(1.2f, 0f, 0f);
            PlayerPackage package = root.AddComponent<PlayerPackage>();
            package.Configure(anchor, releaseAnchor);
            return new PackageFixture(root, anchor, releaseAnchor, package);
        }

        private TransportDestination CreateDestination()
        {
            GameObject root = Track(new GameObject("Return Cage Destination"));
            Transform anchor = CreateChild(root, "Arrival Anchor");
            TransportDestination destination = root.AddComponent<TransportDestination>();
            destination.Configure("customer_service_return_cage", anchor);
            return destination;
        }

        private static Transform CreateChild(GameObject parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child.transform;
        }

        private GameObject Track(GameObject created)
        {
            _createdObjects.Add(created);
            return created;
        }

        private readonly struct PlayerFixture
        {
            public PlayerFixture(
                GameObject root,
                PlayerController controller,
                PlayerMotor motor,
                PlayerInteractor interactor,
                PlayerCaptureController capture)
            {
                Root = root;
                Controller = controller;
                Motor = motor;
                Interactor = interactor;
                Capture = capture;
            }

            public GameObject Root { get; }
            public PlayerController Controller { get; }
            public PlayerMotor Motor { get; }
            public PlayerInteractor Interactor { get; }
            public PlayerCaptureController Capture { get; }
        }

        private readonly struct PackageFixture
        {
            public PackageFixture(
                GameObject root,
                Transform anchor,
                Transform releaseAnchor,
                PlayerPackage package)
            {
                Root = root;
                Anchor = anchor;
                ReleaseAnchor = releaseAnchor;
                Package = package;
            }

            public GameObject Root { get; }
            public Transform Anchor { get; }
            public Transform ReleaseAnchor { get; }
            public PlayerPackage Package { get; }
        }
    }
}
