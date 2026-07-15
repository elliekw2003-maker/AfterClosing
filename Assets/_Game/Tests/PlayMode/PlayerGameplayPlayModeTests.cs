using System.Collections;
using System.Collections.Generic;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Player;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class PlayerGameplayPlayModeTests
    {
        private const string VerticalSliceScenePath = "Assets/_Game/Scenes/VerticalSlice.unity";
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

            Scene verticalSlice = SceneManager.GetSceneByPath(VerticalSliceScenePath);
            if (verticalSlice.IsValid() && verticalSlice.isLoaded)
            {
                Scene cleanupScene = SceneManager.CreateScene("AfterClosingPlayModeCleanup");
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
        public IEnumerator VerticalSliceScene_ContainsOnePlayableCameraRigAndGroundedPlayer()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(
                VerticalSliceScenePath,
                LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            yield return load;

            Physics.SyncTransforms();
            yield return null;

            PlayerController[] players = Object.FindObjectsByType<PlayerController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Camera[] cameras = Object.FindObjectsByType<Camera>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            CinemachineBrain[] brains = Object.FindObjectsByType<CinemachineBrain>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            Assert.That(players, Has.Length.EqualTo(1));
            Assert.That(brains, Has.Length.EqualTo(1));
            Assert.That(
                CountMainCameras(cameras),
                Is.EqualTo(1),
                "VerticalSlice must contain exactly one camera tagged MainCamera.");

            GameObject floor = GameObject.Find("Floor");
            Assert.That(floor, Is.Not.Null);
            Collider floorCollider = floor.GetComponent<Collider>();
            Assert.That(floorCollider, Is.Not.Null);
            Assert.That(players[0].GetComponent<CharacterController>(), Is.Not.Null);
            Assert.That(
                players[0].transform.position.y,
                Is.GreaterThanOrEqualTo(floorCollider.bounds.max.y - 0.01f));
            Assert.That(
                floorCollider.bounds.Contains(
                    new Vector3(
                        players[0].transform.position.x,
                        floorCollider.bounds.center.y,
                        players[0].transform.position.z)),
                Is.True,
                "Player spawn must be horizontally above the prototype floor.");
        }

        [UnityTest]
        public IEnumerator PlayerMotor_SpawnedAtFloorHeight_SettlesOnFloor()
        {
            CreateFloor();
            PlayerMotor motor = CreatePlayerMotor(Vector3.zero);

            Physics.SyncTransforms();
            yield return null;

            motor.Tick(Vector2.zero, false, false, false, null, 0.05f);
            Physics.SyncTransforms();

            Assert.That(motor.IsGrounded, Is.True);
            CharacterController controller = motor.GetComponent<CharacterController>();
            Assert.That(
                motor.transform.position.y,
                Is.InRange(-0.001f, controller.skinWidth + 0.005f),
                "CharacterController may retain up to its skin width above a contacted floor.");
        }

        [UnityTest]
        public IEnumerator PlayerMotor_WhenMovementLocked_IgnoresPlanarInput()
        {
            CreateFloor();
            PlayerMotor motor = CreatePlayerMotor(Vector3.zero);

            Physics.SyncTransforms();
            yield return null;

            motor.Tick(Vector2.zero, false, false, false, null, 0.02f);
            motor.SetMovementLocked(true);
            Vector3 start = motor.transform.position;

            motor.Tick(Vector2.up, true, false, true, null, 0.25f);
            Physics.SyncTransforms();

            Assert.That(motor.IsMovementLocked, Is.True);
            Assert.That(motor.PlanarVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(motor.transform.position.x, Is.EqualTo(start.x).Within(0.001f));
            Assert.That(motor.transform.position.z, Is.EqualTo(start.z).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator PlayerMotor_TeleportDuringMantle_ReenablesCharacterController()
        {
            CreateFloor();
            PlayerMotor motor = CreatePlayerMotor(Vector3.zero);
            GameObject anchorObject = Track(new GameObject("TestMantleAnchor"));
            anchorObject.transform.position = new Vector3(0f, 0.8f, 0.6f);
            BoxCollider anchorCollider = anchorObject.AddComponent<BoxCollider>();
            anchorCollider.isTrigger = true;
            MantleAnchor anchor = anchorObject.AddComponent<MantleAnchor>();

            GameObject destination = Track(new GameObject("TestMantleDestination"));
            destination.transform.position = new Vector3(0f, 1f, 1.2f);
            anchor.Configure(destination.transform, -1f);

            Physics.SyncTransforms();
            yield return null;

            motor.Tick(Vector2.zero, false, false, true, null, 0.02f);
            CharacterController controller = motor.GetComponent<CharacterController>();
            Assert.That(motor.IsMantling, Is.True);
            Assert.That(controller.enabled, Is.False);

            motor.Teleport(new Vector3(0f, 0f, -1f), Quaternion.identity);

            Assert.That(motor.IsMantling, Is.False);
            Assert.That(controller.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator PlayerInteractor_SelectsTargetInRangeAndClearsItOutsideRange()
        {
            PlayerInteractor interactor = CreateInteractor(Vector3.zero, Vector3.forward, 2.5f);
            CountingTestInteractable target = CreateInteractable(new Vector3(0f, 0f, 2f));

            Physics.SyncTransforms();
            yield return null;

            Assert.That(interactor.ScanNow(), Is.SameAs(target));
            Assert.That(interactor.CurrentTarget, Is.SameAs(target));

            target.transform.position = new Vector3(0f, 0f, 3f);
            Physics.SyncTransforms();

            Assert.That(interactor.ScanNow(), Is.Null);
            Assert.That(interactor.CurrentTarget, Is.Null);
        }

        [UnityTest]
        public IEnumerator PlayerInteractor_ExcludesTargetBehindObstruction()
        {
            PlayerInteractor interactor = CreateInteractor(Vector3.zero, Vector3.forward, 2.5f);
            CreateInteractable(new Vector3(0f, 0f, 2f));
            CreateObstacle(new Vector3(0f, 0f, 1f));

            Physics.SyncTransforms();
            yield return null;

            Assert.That(interactor.ScanNow(), Is.Null);
            Assert.That(interactor.CurrentTarget, Is.Null);
        }

        [UnityTest]
        public IEnumerator PlayerInteractor_PreventsDuplicateInteractionWithinSameFrame()
        {
            PlayerInteractor interactor = CreateInteractor(Vector3.zero, Vector3.forward, 2.5f);
            CountingTestInteractable target = CreateInteractable(new Vector3(0f, 0f, 2f));

            Physics.SyncTransforms();
            yield return null;

            Assert.That(interactor.ScanNow(), Is.SameAs(target));
            Assert.That(interactor.TryInteract(), Is.True);
            Assert.That(interactor.TryInteract(), Is.False);
            Assert.That(target.InteractionCount, Is.EqualTo(1));
        }

        private static int CountMainCameras(Camera[] cameras)
        {
            int count = 0;
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i].CompareTag("MainCamera"))
                {
                    count++;
                }
            }

            return count;
        }

        private void CreateFloor()
        {
            GameObject floor = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.name = "TestFloor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(10f, 1f, 10f);
        }

        private PlayerMotor CreatePlayerMotor(Vector3 position)
        {
            var player = Track(new GameObject("TestPlayer"));
            player.transform.position = position;
            CharacterController controller = player.AddComponent<CharacterController>();
            PlayerMotor motor = player.AddComponent<PlayerMotor>();
            motor.Configure(controller, null, ~0, ~0);
            motor.Teleport(position, Quaternion.identity);
            return motor;
        }

        private PlayerInteractor CreateInteractor(
            Vector3 originPosition,
            Vector3 forward,
            float maximumDistance)
        {
            var player = Track(new GameObject("TestInteractor"));
            var originObject = new GameObject("InteractionOrigin");
            originObject.transform.SetParent(player.transform, false);
            originObject.transform.SetPositionAndRotation(
                originPosition,
                Quaternion.LookRotation(forward, Vector3.up));

            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            interactor.Configure(originObject.transform, maximumDistance, ~0, ~0, 0.45f);
            return interactor;
        }

        private CountingTestInteractable CreateInteractable(Vector3 position)
        {
            var target = Track(new GameObject("TestInteractable"));
            target.transform.position = position;
            target.AddComponent<BoxCollider>().size = Vector3.one * 0.5f;
            return target.AddComponent<CountingTestInteractable>();
        }

        private void CreateObstacle(Vector3 position)
        {
            var obstacle = Track(new GameObject("TestObstacle"));
            obstacle.transform.position = position;
            obstacle.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.25f);
        }

        private GameObject Track(GameObject gameObject)
        {
            _createdObjects.Add(gameObject);
            return gameObject;
        }
    }
}
