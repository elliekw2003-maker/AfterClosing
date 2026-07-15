using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using AfterClosing.Gameplay.Vehicles;
using AfterClosing.Gameplay.Village;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class CarryGameplayPlayModeTests
    {
        private const string VerticalSliceScenePath =
            "Assets/_Game/Scenes/VerticalSlice.unity";
        private const float Tolerance = 0.001f;

        private readonly List<Object> _createdObjects = new List<Object>();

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

            Scene verticalSlice = SceneManager.GetSceneByPath(VerticalSliceScenePath);
            if (verticalSlice.IsValid() && verticalSlice.isLoaded)
            {
                Scene cleanupScene = SceneManager.CreateScene("CarryGameplayCleanup");
                SceneManager.SetActiveScene(cleanupScene);
                AsyncOperation unload = SceneManager.UnloadSceneAsync(verticalSlice);
                if (unload != null)
                {
                    yield return unload;
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator CarryHandle_AllowsOneOccupantThenTransfersAfterRelease()
        {
            CarryableFixture item = CreateCarryable("Battery", "battery", 1);
            PlayerCarryFixture first = CreatePlayerCarry("First", item.Handles[0].transform.position);
            PlayerCarryFixture second = CreatePlayerCarry("Second", item.Handles[0].transform.position);

            Assert.That(first.Controller.TryGrab(item.Handles[0]), Is.True);
            Assert.That(second.Controller.TryGrab(item.Handles[0]), Is.False);
            Assert.That(item.Handles[0].Occupant, Is.SameAs(first.Controller));
            Assert.That(item.Carryable.ActiveCarrierCount, Is.EqualTo(1));
            Assert.That(item.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Carried));
            Assert.That(item.Body.isKinematic, Is.True);
            Assert.That(item.Body.useGravity, Is.False);

            Assert.That(first.Controller.ReleaseCurrent(), Is.True);
            Assert.That(first.Controller.CurrentHandle, Is.Null);
            Assert.That(item.Handles[0].Occupant, Is.Null);
            Assert.That(item.Carryable.ActiveCarrierCount, Is.Zero);
            Assert.That(item.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Loose));
            Assert.That(item.Body.isKinematic, Is.False);
            Assert.That(item.Body.useGravity, Is.True);

            Assert.That(second.Controller.TryGrab(item.Handles[0]), Is.True);
            Assert.That(item.Handles[0].Occupant, Is.SameAs(second.Controller));
            Assert.That(second.Controller.CurrentCarryable, Is.SameAs(item.Carryable));

            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerCarryController_DropsItemWhenTetherExceedsLimit()
        {
            CarryableFixture item = CreateCarryable("Battery", "battery", 1);
            PlayerCarryFixture player = CreatePlayerCarry(
                "Player",
                item.Handles[0].transform.position,
                1.5f);

            Assert.That(player.Controller.TryGrab(item.Handles[0]), Is.True);
            player.Anchor.position = item.Handles[0].transform.position + Vector3.right * 2f;
            Physics.SyncTransforms();

            Assert.That(player.Controller.ValidateTether(), Is.False);
            Assert.That(player.Controller.IsCarrying, Is.False);
            Assert.That(item.Handles[0].IsOccupied, Is.False);
            Assert.That(item.Carryable.ActiveCarrierCount, Is.Zero);
            Assert.That(item.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Loose));
            Assert.That(item.Body.isKinematic, Is.False);

            yield return null;
        }

        [UnityTest]
        public IEnumerator MiniCart_LoadRejectsSecondItemAndUnloadRestoresFreeBodyState()
        {
            CarryableFixture cartCarryable = CreateCarryable("Cart", "mini_cart", 1);
            MiniCartFixture cart = CreateMiniCart(cartCarryable);
            CarryableFixture first = CreateCarryable("First Load", "battery", 2);
            CarryableFixture second = CreateCarryable("Second Load", "other", 1);
            PlayerCarryFixture firstCarrier = CreatePlayerCarry(
                "First Carrier",
                first.Handles[0].transform.position);

            Assert.That(firstCarrier.Controller.TryGrab(first.Handles[0]), Is.True);
            Assert.That(cart.Cart.TryLoad(first.Carryable), Is.True);
            Assert.That(cart.Cart.HasLoad, Is.True);
            Assert.That(cart.Cart.LoadedItem, Is.SameAs(first.Carryable));
            Assert.That(firstCarrier.Controller.CurrentHandle, Is.Null);
            Assert.That(first.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.OnCart));
            Assert.That(first.Carryable.IsAttached, Is.True);
            Assert.That(first.Carryable.AttachmentAnchor, Is.SameAs(cart.LoadPose));
            Assert.That(first.Root.transform.parent, Is.SameAs(cart.LoadPose));
            AssertVector(first.Root.transform.localPosition, Vector3.zero);
            Assert.That(first.Body.isKinematic, Is.True);
            Assert.That(first.Body.useGravity, Is.False);
            Assert.That(cart.Cart.TryLoad(second.Carryable), Is.False);
            Assert.That(second.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Loose));

            Assert.That(cart.Cart.TryUnload(), Is.True);
            Assert.That(cart.Cart.HasLoad, Is.False);
            Assert.That(cart.Cart.LoadedItem, Is.Null);
            Assert.That(first.Carryable.IsAttached, Is.False);
            Assert.That(first.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Loose));
            AssertVector(first.Root.transform.position, cart.UnloadPoint.position);
            Assert.That(first.Body.isKinematic, Is.False);
            Assert.That(first.Body.useGravity, Is.True);
            Assert.That(cart.Cart.TryUnload(), Is.False);

            yield return null;
        }

        [UnityTest]
        public IEnumerator CarryableObject_RotationNearWallDoesNotPenetrate()
        {
            CarryableFixture item = CreateCarryable("Long Battery", "battery", 1);
            BoxCollider itemCollider = item.Root.GetComponent<BoxCollider>();
            itemCollider.size = new Vector3(3f, 1f, 0.7f);
            BoxCollider wall = CreateStaticBox(
                "Rotation Wall",
                new Vector3(0f, 0f, 1.5f),
                new Vector3(5f, 2f, 0.2f));
            Quaternion targetRotation = Quaternion.Euler(0f, 90f, 0f);
            PlayerCarryFixture player = CreatePlayerCarry(
                "Rotation Carrier",
                item.Root.transform.position +
                    targetRotation * item.Handles[0].LocalHandlePosition);
            player.Anchor.rotation = targetRotation;
            Physics.SyncTransforms();

            Assert.That(player.Controller.TryGrab(item.Handles[0]), Is.True);
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            AssertNoPenetration(itemCollider, wall);
            Assert.That(
                Quaternion.Angle(item.Body.rotation, targetRotation),
                Is.GreaterThan(5f));
        }

        [UnityTest]
        public IEnumerator MiniCart_LoadedCargoParticipatesInSweepAndCollisionRebinding()
        {
            CarryableFixture cartCarryable = CreateCarryable("Cart", "mini_cart", 1);
            MiniCartFixture cart = CreateMiniCart(cartCarryable);
            CarryableFixture cargo = CreateCarryable("Wide Cargo", "battery", 2);
            BoxCollider cargoCollider = cargo.Root.GetComponent<BoxCollider>();
            cargoCollider.size = new Vector3(2.4f, 0.8f, 0.8f);
            BoxCollider wall = CreateStaticBox(
                "Cargo Wall",
                new Vector3(2f, 1f, 0f),
                new Vector3(0.2f, 0.7f, 3f));

            PlayerCarryFixture cartCarrier = CreatePlayerCarry(
                "Cart Carrier",
                cartCarryable.Handles[0].transform.position);
            CharacterController cartCharacter =
                cartCarrier.Root.AddComponent<CharacterController>();
            PlayerCarryFixture cargoCarrier = CreatePlayerCarry(
                "Cargo Carrier",
                cargo.Handles[0].transform.position);

            Assert.That(cartCarrier.Controller.TryGrab(cartCarryable.Handles[0]), Is.True);
            Assert.That(cargoCarrier.Controller.TryGrab(cargo.Handles[0]), Is.True);
            Assert.That(cart.Cart.TryLoad(cargo.Carryable), Is.True);
            Assert.That(
                Physics.GetIgnoreCollision(cargoCollider, cartCharacter),
                Is.True);

            Vector3 targetCartPosition = new Vector3(2.5f, 0f, 0f);
            cartCarrier.Anchor.position = targetCartPosition +
                cartCarryable.Handles[0].LocalHandlePosition;
            cartCarrier.Anchor.rotation = Quaternion.identity;
            Physics.SyncTransforms();

            for (int i = 0; i < 24; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            AssertNoPenetration(cargoCollider, wall);
            Assert.That(cartCarryable.Body.position.x, Is.LessThan(0.9f));

            Assert.That(cart.Cart.TryUnload(), Is.True);
            Assert.That(
                Physics.GetIgnoreCollision(cargoCollider, cartCharacter),
                Is.False);
        }

        [UnityTest]
        public IEnumerator AttachedCargoCannotBeReparentedOrInstalled()
        {
            CarryableFixture firstCartCarryable = CreateCarryable(
                "First Cart",
                "first_cart",
                1);
            CarryableFixture secondCartCarryable = CreateCarryable(
                "Second Cart",
                "second_cart",
                1);
            MiniCartFixture firstCart = CreateMiniCart(firstCartCarryable);
            MiniCartFixture secondCart = CreateMiniCart(secondCartCarryable);
            ItemDefinition batteryDefinition = CreateDefinition(
                "battery_9v_large",
                "Battery");
            CarryableFixture battery = CreateCarryable(
                "Battery",
                batteryDefinition,
                2);
            PlayerCarryFixture carrier = CreatePlayerCarry(
                "Battery Carrier",
                battery.Handles[0].transform.position);
            BatteryGeneratorFixture generator = CreateGenerator(batteryDefinition);

            Assert.That(carrier.Controller.TryGrab(battery.Handles[0]), Is.True);
            Assert.That(firstCart.Cart.TryLoad(battery.Carryable), Is.True);
            Assert.That(secondCart.Cart.CanLoad(battery.Carryable), Is.False);
            Assert.That(secondCart.Cart.TryLoad(battery.Carryable), Is.False);
            Assert.That(generator.Socket.CanAccept(battery.Carryable), Is.False);
            Assert.That(generator.Socket.TryInstall(battery.Carryable), Is.False);
            Assert.That(
                battery.Carryable.TryAttachTo(
                    secondCart.LoadPose,
                    ItemLifecycleState.OnCart,
                    "second_cart"),
                Is.False);
            Assert.That(firstCart.Cart.HasLoad, Is.True);
            Assert.That(firstCart.Cart.LoadedItem, Is.SameAs(battery.Carryable));
            Assert.That(battery.Carryable.AttachmentAnchor, Is.SameAs(firstCart.LoadPose));
            Assert.That(battery.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.OnCart));

            yield return null;
        }

        [UnityTest]
        public IEnumerator MiniCart_RecoverUprightUsesLastStablePoseAndClearsMotion()
        {
            CarryableFixture cartCarryable = CreateCarryable("Cart", "mini_cart", 1);
            cartCarryable.Root.transform.SetPositionAndRotation(
                new Vector3(3f, 0.4f, -2f),
                Quaternion.Euler(0f, 27f, 0f));
            cartCarryable.Body.position = cartCarryable.Root.transform.position;
            cartCarryable.Body.rotation = cartCarryable.Root.transform.rotation;
            MiniCartFixture cart = CreateMiniCart(cartCarryable);
            Vector3 stablePosition = cartCarryable.Root.transform.position;

            Quaternion overturnedRotation = Quaternion.Euler(0f, 27f, 110f);
            cartCarryable.Root.transform.rotation = overturnedRotation;
            cartCarryable.Body.rotation = overturnedRotation;
            cartCarryable.Body.linearVelocity = new Vector3(4f, 1f, -3f);
            cartCarryable.Body.angularVelocity = new Vector3(1f, 2f, 3f);
            Physics.SyncTransforms();

            Assert.That(cart.Cart.IsOverturned, Is.True);
            Assert.That(cart.Cart.RecoverUpright(), Is.True);
            Assert.That(cart.Cart.IsOverturned, Is.False);
            Assert.That(
                Vector3.Dot(cartCarryable.Root.transform.up, Vector3.up),
                Is.GreaterThan(0.99f));
            Assert.That(cartCarryable.Body.position.x,
                Is.EqualTo(stablePosition.x).Within(Tolerance));
            Assert.That(cartCarryable.Body.position.z,
                Is.EqualTo(stablePosition.z).Within(Tolerance));
            Assert.That(cartCarryable.Body.position.y,
                Is.GreaterThan(stablePosition.y));
            AssertVector(cartCarryable.Body.linearVelocity, Vector3.zero);
            AssertVector(cartCarryable.Body.angularVelocity, Vector3.zero);
            Assert.That(cart.Cart.RecoverUpright(), Is.False);

            yield return null;
        }

        [UnityTest]
        public IEnumerator BatteryGeneratorSocket_RejectsWrongDefinitionWithoutMutation()
        {
            ItemDefinition accepted = CreateDefinition("battery_9v_large", "Battery");
            CarryableFixture wrong = CreateCarryable("Wrong", "wrong_item", 1);
            BatteryGeneratorFixture generator = CreateGenerator(accepted);

            Vector3 initialPosition = wrong.Root.transform.position;
            Assert.That(generator.Socket.CanAccept(wrong.Carryable), Is.False);
            Assert.That(generator.Socket.TryInstall(wrong.Carryable), Is.False);
            Assert.That(generator.Socket.IsOccupied, Is.False);
            Assert.That(generator.Socket.InstalledItem, Is.Null);
            Assert.That(wrong.Carryable.IsAttached, Is.False);
            Assert.That(wrong.WorldItem.LifecycleState, Is.EqualTo(ItemLifecycleState.Loose));
            AssertVector(wrong.Root.transform.position, initialPosition);
            Assert.That(wrong.Body.isKinematic, Is.False);

            yield return null;
        }

        [UnityTest]
        public IEnumerator BatteryGeneratorSocket_InstallsCorrectItemOnceAndReleasesCarrier()
        {
            ItemDefinition accepted = CreateDefinition("battery_9v_large", "Battery");
            CarryableFixture battery = CreateCarryable(
                "Battery",
                accepted,
                2);
            PlayerCarryFixture player = CreatePlayerCarry(
                "Player",
                battery.Handles[0].transform.position);
            BatteryGeneratorFixture generator = CreateGenerator(accepted);
            int installedEventCount = 0;
            generator.Socket.ItemInstalled += _ => installedEventCount++;

            Assert.That(player.Controller.TryGrab(battery.Handles[0]), Is.True);
            Assert.That(generator.Socket.CanAccept(battery.Carryable), Is.True);
            Assert.That(generator.Socket.TryInstall(battery.Carryable), Is.True);

            Assert.That(generator.Socket.IsOccupied, Is.True);
            Assert.That(generator.Socket.InstalledItem, Is.SameAs(battery.Carryable));
            Assert.That(installedEventCount, Is.EqualTo(1));
            Assert.That(player.Controller.CurrentHandle, Is.Null);
            Assert.That(battery.Handles.All(handle => !handle.IsOccupied), Is.True);
            Assert.That(battery.Carryable.ActiveCarrierCount, Is.Zero);
            Assert.That(battery.Carryable.IsAttached, Is.True);
            Assert.That(battery.Carryable.AttachmentAnchor, Is.SameAs(generator.InstallationPose));
            Assert.That(battery.WorldItem.LifecycleState,
                Is.EqualTo(ItemLifecycleState.Installed));
            Assert.That(battery.WorldItem.LocationId, Is.EqualTo("test_generator"));
            Assert.That(battery.Root.transform.parent, Is.SameAs(generator.InstallationPose));
            AssertVector(battery.Root.transform.localPosition, Vector3.zero);
            Assert.That(battery.Root.transform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(battery.Body.isKinematic, Is.True);
            Assert.That(battery.Body.useGravity, Is.False);
            Assert.That(generator.Socket.TryInstall(battery.Carryable), Is.False);
            Assert.That(installedEventCount, Is.EqualTo(1));

            yield return null;
        }

        [UnityTest]
        public IEnumerator VerticalSliceScene_ContainsConfiguredMilestoneThreeGameplay()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(
                VerticalSliceScenePath,
                LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            yield return load;

            PlayerCarryController[] carryControllers = FindAll<PlayerCarryController>();
            WorldItem[] worldItems = FindAll<WorldItem>();
            CarryableObject[] carryables = FindAll<CarryableObject>();
            CarryHandle[] handles = FindAll<CarryHandle>();
            MiniCart[] carts = FindAll<MiniCart>();
            CartLoadAnchor[] loadAnchors = FindAll<CartLoadAnchor>();
            BatteryGeneratorSocket[] sockets = FindAll<BatteryGeneratorSocket>();

            Assert.That(carryControllers, Has.Length.EqualTo(1));
            Assert.That(worldItems, Has.Length.EqualTo(2));
            Assert.That(carryables, Has.Length.EqualTo(2));
            Assert.That(handles, Has.Length.EqualTo(3));
            Assert.That(carts, Has.Length.EqualTo(1));
            Assert.That(loadAnchors, Has.Length.EqualTo(1));
            Assert.That(sockets, Has.Length.EqualTo(1));

            WorldItem battery = worldItems.SingleOrDefault(
                item => item.Definition != null &&
                    item.Definition.Id == "battery_9v_large");
            Assert.That(battery, Is.Not.Null);
            Assert.That(battery.Definition.SizeClass, Is.EqualTo(ItemSizeClass.Heavy));
            Assert.That(battery.Definition.CanEnterInventory, Is.False);
            Assert.That(battery.Definition.IsMissionItem, Is.True);
            Assert.That(battery.Definition.WorldPrefab, Is.Not.Null);

            CarryableObject batteryCarryable = battery.GetComponent<CarryableObject>();
            Assert.That(batteryCarryable, Is.Not.Null);
            Assert.That(batteryCarryable.Body, Is.Not.Null);
            Assert.That(batteryCarryable.Handles.Count, Is.EqualTo(2));
            for (int i = 0; i < batteryCarryable.Handles.Count; i++)
            {
                CarryHandle handle = batteryCarryable.Handles[i];
                Assert.That(handle, Is.Not.Null);
                Assert.That(handle.Owner, Is.SameAs(batteryCarryable));
                Assert.That(handle.HandleIndex, Is.EqualTo(i));
                Assert.That(handle.gameObject.layer,
                    Is.EqualTo(LayerMask.NameToLayer("AC_Interactable")));
            }
            Assert.That(batteryCarryable.gameObject.layer,
                Is.EqualTo(LayerMask.NameToLayer("AC_Carryable")));

            MiniCart cart = carts[0];
            Assert.That(cart.CartCarryable, Is.Not.Null);
            Assert.That(cart.Body, Is.Not.Null);
            Assert.That(cart.LoadPose, Is.Not.Null);
            Assert.That(cart.UnloadPoint, Is.Not.Null);
            Assert.That(loadAnchors[0].Cart, Is.SameAs(cart));
            Assert.That(cart.CartCarryable.WorldItem.Definition.Id, Is.EqualTo("mini_cart"));
            Assert.That(cart.CartCarryable.Handles.Count, Is.EqualTo(1));

            BatteryGeneratorSocket socket = sockets[0];
            Assert.That(socket.AcceptedItem, Is.SameAs(battery.Definition));
            Assert.That(socket.AcceptedItemId, Is.EqualTo("battery_9v_large"));
            Assert.That(socket.IsOccupied, Is.False);
            Assert.That(socket.CanAccept(batteryCarryable), Is.False);
            Assert.That(
                carryControllers[0].TryGrab(batteryCarryable.Handles[0]),
                Is.True);
            Assert.That(socket.CanAccept(batteryCarryable), Is.True);
            carryControllers[0].ReleaseCurrent();
            Assert.That(carryControllers[0].MaximumTetherDistance, Is.GreaterThan(0f));
        }

        private CarryableFixture CreateCarryable(
            string name,
            string id,
            int handleCount)
        {
            return CreateCarryable(name, CreateDefinition(id, name), handleCount);
        }

        private CarryableFixture CreateCarryable(
            string name,
            ItemDefinition definition,
            int handleCount)
        {
            var root = Track(new GameObject(name));
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.useGravity = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<BoxCollider>().size = Vector3.one;
            WorldItem worldItem = root.AddComponent<WorldItem>();
            worldItem.Configure(definition, ItemLifecycleState.Loose, "test_start");
            CarryableObject carryable = root.AddComponent<CarryableObject>();

            var handles = new CarryHandle[handleCount];
            for (int i = 0; i < handles.Length; i++)
            {
                var handleObject = new GameObject("Handle " + i);
                handleObject.transform.SetParent(root.transform, false);
                handleObject.transform.localPosition = new Vector3(
                    handles.Length == 1 ? 0f : Mathf.Lerp(-0.4f, 0.4f, i / (handles.Length - 1f)),
                    0f,
                    -0.6f);
                SphereCollider trigger = handleObject.AddComponent<SphereCollider>();
                trigger.radius = 0.15f;
                trigger.isTrigger = true;
                CarryHandle handle = handleObject.AddComponent<CarryHandle>();
                handle.Configure(carryable, i, handleObject.transform);
                handles[i] = handle;
            }

            carryable.Configure(worldItem, body, handles, 0.35f, 0.9f);
            Physics.SyncTransforms();
            return new CarryableFixture(root, worldItem, carryable, body, handles);
        }

        private PlayerCarryFixture CreatePlayerCarry(
            string name,
            Vector3 anchorPosition,
            float maximumTetherDistance = 3.25f)
        {
            var player = Track(new GameObject(name));
            var anchorObject = new GameObject("Carry Anchor");
            anchorObject.transform.SetParent(player.transform, false);
            anchorObject.transform.position = anchorPosition;
            PlayerCarryController controller = player.AddComponent<PlayerCarryController>();
            controller.Configure(null, anchorObject.transform, maximumTetherDistance);
            return new PlayerCarryFixture(player, anchorObject.transform, controller);
        }

        private MiniCartFixture CreateMiniCart(CarryableFixture cartCarryable)
        {
            var loadPoseObject = new GameObject("Load Pose");
            loadPoseObject.transform.SetParent(cartCarryable.Root.transform, false);
            loadPoseObject.transform.localPosition = new Vector3(0f, 1f, 0f);
            var unloadPointObject = new GameObject("Unload Point");
            unloadPointObject.transform.SetParent(cartCarryable.Root.transform, false);
            unloadPointObject.transform.localPosition = new Vector3(2f, 0.5f, 0f);
            MiniCart cart = cartCarryable.Root.AddComponent<MiniCart>();
            cart.Configure(
                cartCarryable.Carryable,
                cartCarryable.Body,
                loadPoseObject.transform,
                unloadPointObject.transform);
            return new MiniCartFixture(
                cart,
                loadPoseObject.transform,
                unloadPointObject.transform);
        }

        private BatteryGeneratorFixture CreateGenerator(ItemDefinition accepted)
        {
            var root = Track(new GameObject("Generator"));
            var installationObject = new GameObject("Installation Pose");
            installationObject.transform.SetParent(root.transform, false);
            installationObject.transform.localPosition = new Vector3(0f, 1f, 0f);
            BatteryGeneratorSocket socket = root.AddComponent<BatteryGeneratorSocket>();
            socket.Configure(
                accepted,
                installationObject.transform,
                "test_generator",
                root.transform);
            return new BatteryGeneratorFixture(socket, installationObject.transform);
        }

        private BoxCollider CreateStaticBox(
            string name,
            Vector3 position,
            Vector3 size)
        {
            var root = Track(new GameObject(name));
            root.transform.position = position;
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = size;
            return collider;
        }

        private ItemDefinition CreateDefinition(string id, string displayName)
        {
            ItemDefinition definition = Track(
                ScriptableObject.CreateInstance<ItemDefinition>());
            definition.Configure(
                id,
                displayName,
                ItemSizeClass.Heavy,
                14f,
                ItemCategory.Power,
                false,
                true,
                true);
            return definition;
        }

        private T Track<T>(T target) where T : Object
        {
            _createdObjects.Add(target);
            return target;
        }

        private static T[] FindAll<T>() where T : Object
        {
            return Object.FindObjectsByType<T>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
        }

        private static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance));
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(Tolerance));
        }

        private static void AssertNoPenetration(
            Collider first,
            Collider second)
        {
            bool penetrates = Physics.ComputePenetration(
                first,
                first.transform.position,
                first.transform.rotation,
                second,
                second.transform.position,
                second.transform.rotation,
                out Vector3 separationDirection,
                out float separationDistance);
            Assert.That(
                penetrates,
                Is.False,
                "Penetration distance=" + separationDistance +
                ", direction=" + separationDirection +
                ", firstPosition=" + first.transform.position +
                ", firstRotation=" + first.transform.rotation.eulerAngles +
                ", secondPosition=" + second.transform.position);
        }

        private sealed class CarryableFixture
        {
            public CarryableFixture(
                GameObject root,
                WorldItem worldItem,
                CarryableObject carryable,
                Rigidbody body,
                CarryHandle[] handles)
            {
                Root = root;
                WorldItem = worldItem;
                Carryable = carryable;
                Body = body;
                Handles = handles;
            }

            public GameObject Root { get; }
            public WorldItem WorldItem { get; }
            public CarryableObject Carryable { get; }
            public Rigidbody Body { get; }
            public CarryHandle[] Handles { get; }
        }

        private sealed class PlayerCarryFixture
        {
            public PlayerCarryFixture(
                GameObject root,
                Transform anchor,
                PlayerCarryController controller)
            {
                Root = root;
                Anchor = anchor;
                Controller = controller;
            }

            public GameObject Root { get; }
            public Transform Anchor { get; }
            public PlayerCarryController Controller { get; }
        }

        private sealed class MiniCartFixture
        {
            public MiniCartFixture(MiniCart cart, Transform loadPose, Transform unloadPoint)
            {
                Cart = cart;
                LoadPose = loadPose;
                UnloadPoint = unloadPoint;
            }

            public MiniCart Cart { get; }
            public Transform LoadPose { get; }
            public Transform UnloadPoint { get; }
        }

        private sealed class BatteryGeneratorFixture
        {
            public BatteryGeneratorFixture(
                BatteryGeneratorSocket socket,
                Transform installationPose)
            {
                Socket = socket;
                InstallationPose = installationPose;
            }

            public BatteryGeneratorSocket Socket { get; }
            public Transform InstallationPose { get; }
        }
    }
}
