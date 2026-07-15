using System.Collections;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Debugging;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class StorePhasePlayModeTests
    {
        private const string VerticalSliceScenePath = "Assets/_Game/Scenes/VerticalSlice.unity";
        private float _timeScaleBeforeTest;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBeforeTest = Time.timeScale;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = _timeScaleBeforeTest;

            Scene verticalSlice = SceneManager.GetSceneByPath(VerticalSliceScenePath);
            if (verticalSlice.IsValid() && verticalSlice.isLoaded)
            {
                Scene cleanupScene = SceneManager.CreateScene("AfterClosingM2PlayModeCleanup");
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
        public IEnumerator VerticalSliceScene_ContainsExpectedMilestoneTwoComponents()
        {
            yield return LoadVerticalSlice();

            AssertComponentCount<StorePhaseDirector>(1);
            AssertComponentCount<StoreScheduleEventDispatcher>(1);
            AssertComponentCount<StoreLightingController>(1);
            AssertComponentCount<StoreAnnouncementController>(1);
            AssertComponentCount<StaffDoorController>(1);
            AssertComponentCount<ScriptedStoreTrafficEvent>(2);
            AssertComponentCount<StoreDevicePhaseBinding>(1);
            AssertComponentCount<PrototypeDebugPanel>(1);

            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            Assert.That(director.IsInitialized, Is.True);
            Assert.That(director.Schedule, Is.Not.Null);
            Assert.That(director.CurrentPhase, Is.EqualTo(StorePhase.Open));
        }

        [UnityTest]
        public IEnumerator ClosedPhase_OpensStaffDoorAndDisablesScriptedTraffic()
        {
            yield return LoadVerticalSlice();
            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            StaffDoorController door = FindSingle<StaffDoorController>();
            ScriptedStoreTrafficEvent[] traffic = FindAll<ScriptedStoreTrafficEvent>();
            Vector3 closedPosition = door.DoorPanel.localPosition;

            director.ForcePhase(StorePhase.Closed);
            door.CompleteTransition();

            Assert.That(door.TargetOpen, Is.True);
            Assert.That(door.IsOpen, Is.True);
            Assert.That(door.DoorPanel.localPosition, Is.Not.EqualTo(closedPosition));
            for (int i = 0; i < traffic.Length; i++)
            {
                Assert.That(traffic[i].IsTrafficEnabled, Is.False, traffic[i].name);
                Assert.That(traffic[i].IsPassing, Is.False, traffic[i].name);
                Assert.That(traffic[i].Payload.gameObject.activeSelf, Is.False, traffic[i].name);
            }
        }

        [UnityTest]
        public IEnumerator RestartSchedule_FromClosed_RestoresOpenDevices()
        {
            yield return LoadVerticalSlice();
            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            StaffDoorController door = FindSingle<StaffDoorController>();
            ScriptedStoreTrafficEvent[] traffic = FindAll<ScriptedStoreTrafficEvent>();
            StoreDevicePhaseBinding toyDemo = FindSingle<StoreDevicePhaseBinding>();

            director.ForcePhase(StorePhase.Closed);
            door.CompleteTransition();
            director.RestartSchedule();
            door.CompleteTransition();

            Assert.That(director.CurrentPhase, Is.EqualTo(StorePhase.Open));
            Assert.That(director.ElapsedInPhase, Is.Zero);
            Assert.That(door.TargetOpen, Is.False);
            Assert.That(door.IsOpen, Is.False);
            for (int i = 0; i < traffic.Length; i++)
            {
                Assert.That(traffic[i].IsTrafficEnabled, Is.True, traffic[i].name);
                Assert.That(traffic[i].IsPassing, Is.False, traffic[i].name);
                Assert.That(traffic[i].Payload.gameObject.activeSelf, Is.False, traffic[i].name);
            }

            Assert.That(toyDemo.Channel, Is.EqualTo(StoreScheduleChannels.ToyDemo));
            Assert.That(toyDemo.IsActive, Is.True);
        }

        [UnityTest]
        public IEnumerator Lighting_ClosedAndOpenCuesApplyExpectedReadableStates()
        {
            yield return LoadVerticalSlice();
            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            StoreLightingController lighting = FindSingle<StoreLightingController>();
            Light keyLight = FindNamedLight("Directional Light");
            Light[] aisleLights =
            {
                FindNamedLight("Aisle Light 1"),
                FindNamedLight("Aisle Light 2"),
                FindNamedLight("Aisle Light 3"),
                FindNamedLight("Aisle Light 4")
            };
            Light[] emergencyLights =
            {
                FindNamedLight("Emergency Fixture 1"),
                FindNamedLight("Emergency Fixture 2")
            };

            director.ForcePhase(StorePhase.Closed);
            lighting.CompleteTransition();

            Assert.That(keyLight.intensity, Is.EqualTo(1.25f * 0.18f).Within(0.001f));
            for (int i = 0; i < aisleLights.Length; i++)
            {
                Assert.That(aisleLights[i].intensity, Is.Zero.Within(0.001f), aisleLights[i].name);
            }

            for (int i = 0; i < emergencyLights.Length; i++)
            {
                Assert.That(
                    emergencyLights[i].intensity,
                    Is.GreaterThan(1f),
                    emergencyLights[i].name + " must illuminate the Closed phase.");
            }

            director.ForcePhase(StorePhase.Open);
            lighting.CompleteTransition();

            Assert.That(keyLight.intensity, Is.EqualTo(1.25f).Within(0.001f));
            for (int i = 0; i < aisleLights.Length; i++)
            {
                Assert.That(aisleLights[i].intensity, Is.EqualTo(4.2f).Within(0.001f), aisleLights[i].name);
            }

            for (int i = 0; i < emergencyLights.Length; i++)
            {
                Assert.That(emergencyLights[i].intensity, Is.Zero.Within(0.001f), emergencyLights[i].name);
            }
        }

        [UnityTest]
        public IEnumerator ForcedClosingWarning_RaisesAnnouncementExactlyOnce()
        {
            yield return LoadVerticalSlice();
            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            StoreAnnouncementController announcements = FindSingle<StoreAnnouncementController>();
            int eventCount = 0;
            StoreAnnouncementMessage observed = default;
            announcements.AnnouncementRaised += message =>
            {
                eventCount++;
                observed = message;
            };

            director.ForcePhase(StorePhase.ClosingWarning);
            director.Advance(1d);

            Assert.That(eventCount, Is.EqualTo(1));
            Assert.That(observed.Id, Is.EqualTo("closing_warning"));
            Assert.That(observed.Phase, Is.EqualTo(StorePhase.ClosingWarning));
            Assert.That(observed.Subtitle, Is.Not.Empty);
            Assert.That(announcements.LastAnnouncement.Id, Is.EqualTo("closing_warning"));
        }

        [UnityTest]
        public IEnumerator DebugClockControls_DoNotMutateUnityTimeScale()
        {
            yield return LoadVerticalSlice();
            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            PrototypeDebugPanel debugPanel = FindSingle<PrototypeDebugPanel>();
            Time.timeScale = 0.65f;
            float expectedTimeScale = Time.timeScale;

            debugPanel.SetClockMultiplier(20f);
            debugPanel.ForcePhase(StorePhase.ClosingWarning);
            director.Advance(0.5d);

            Assert.That(Time.timeScale, Is.EqualTo(expectedTimeScale).Within(0.000001f));
            Assert.That(director.DebugTimeMultiplier, Is.EqualTo(20f));
            Assert.That(director.ElapsedInPhase, Is.EqualTo(10d).Within(0.000001d));
        }

        [UnityTest]
        public IEnumerator Dispatcher_ReenabledAfterPhaseChange_ReplaysCurrentState()
        {
            yield return LoadVerticalSlice();
            StorePhaseDirector director = FindSingle<StorePhaseDirector>();
            StoreScheduleEventDispatcher dispatcher = FindSingle<StoreScheduleEventDispatcher>();
            StaffDoorController door = FindSingle<StaffDoorController>();
            ScriptedStoreTrafficEvent[] traffic = FindAll<ScriptedStoreTrafficEvent>();

            dispatcher.enabled = false;
            director.ForcePhase(StorePhase.Closed);
            Assert.That(door.TargetOpen, Is.False);

            dispatcher.enabled = true;
            yield return null;
            door.CompleteTransition();

            Assert.That(door.IsOpen, Is.True);
            for (int i = 0; i < traffic.Length; i++)
            {
                Assert.That(traffic[i].IsTrafficEnabled, Is.False, traffic[i].name);
                Assert.That(traffic[i].Payload.gameObject.activeSelf, Is.False, traffic[i].name);
            }
        }

        private static IEnumerator LoadVerticalSlice()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(
                VerticalSliceScenePath,
                LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return null;
        }

        private static void AssertComponentCount<T>(int expected) where T : Component
        {
            T[] components = FindAll<T>();
            Assert.That(
                components,
                Has.Length.EqualTo(expected),
                "Unexpected " + typeof(T).Name + " count in VerticalSlice.");
        }

        private static T FindSingle<T>() where T : Component
        {
            T[] components = FindAll<T>();
            Assert.That(components, Has.Length.EqualTo(1), typeof(T).Name);
            return components[0];
        }

        private static T[] FindAll<T>() where T : Component
        {
            return Object.FindObjectsByType<T>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
        }

        private static Light FindNamedLight(string name)
        {
            Light[] lights = FindAll<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].name == name)
                {
                    return lights[i];
                }
            }

            Assert.Fail("Missing expected light: " + name);
            return null;
        }
    }
}
