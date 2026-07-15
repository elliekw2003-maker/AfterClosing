using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AfterClosing.VillagePowerTarget;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AfterClosing.VillagePowerTarget.Tests.PlayMode
{
    public sealed class VillagePowerVisualPreviewPlayModeTests
    {
        private readonly List<Object> _createdObjects = new();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int index = _createdObjects.Count - 1; index >= 0; index--)
            {
                if (_createdObjects[index] != null)
                {
                    Object.Destroy(_createdObjects[index]);
                }
            }

            _createdObjects.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator DirectInputRouting_MapsOneTwoSpaceAndResetWithResetPriority()
        {
            PreviewFixture fixture = CreateFixture();
            yield return null;

            // ProcessInput arguments deliberately mirror keyboard 1, 2, Space, and R.
            fixture.Preview.ProcessInput(false, true, false, false);
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Complete));
            Assert.That(fixture.Preview.ActiveCableCount, Is.EqualTo(5));
            Assert.That(fixture.Preview.LitWindowCount, Is.EqualTo(5));

            fixture.Preview.ProcessInput(true, false, false, false);
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Off));
            AssertOffVisuals(fixture);

            fixture.Preview.ProcessInput(false, false, true, false);
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Running));
            Assert.That(fixture.Preview.SequenceStartCount, Is.EqualTo(1));

            fixture.Preview.ProcessInput(true, true, true, true);
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Off));
            Assert.That(
                fixture.Preview.SequenceStartCount,
                Is.EqualTo(1),
                "Reset must win when several debug inputs arrive in the same frame.");
            AssertOffVisuals(fixture);
        }

        [UnityTest]
        public IEnumerator SpaceSequence_AppliesEveryStepInDefinitionOrder()
        {
            PreviewFixture fixture = CreateFixture();
            yield return null;
            fixture.Preview.SetPlaybackSpeed(1_000_000f);
            var observed = new List<VillagePowerSequenceStepId>();
            fixture.Preview.SequenceStepApplied += observed.Add;

            fixture.Preview.ProcessInput(false, false, true, false);
            for (int frame = 0; frame < 10 && !fixture.Preview.IsComplete; frame++)
            {
                yield return null;
            }

            Assert.That(fixture.Preview.IsComplete, Is.True, "The accelerated preview did not finish.");
            CollectionAssert.AreEqual(
                VillagePowerSequenceDefinition.Steps.Select(step => step.Id).ToArray(),
                observed);
            Assert.That(fixture.Preview.LastAppliedStep, Is.EqualTo(VillagePowerSequenceStepId.Complete));
            AssertPoweredVisuals(fixture);
        }

        [UnityTest]
        public IEnumerator CompletedPowerOn_OpensDoorsMovesResidentsAndResetRestoresTheirPoses()
        {
            PreviewFixture fixture = CreateFixture();
            yield return null;
            AssertDoorAndResidentPoses(fixture, powered: false);

            fixture.Preview.ProcessInput(false, true, false, false);

            Assert.That(fixture.Preview.IsComplete, Is.True);
            AssertDoorAndResidentPoses(fixture, powered: true);

            fixture.Preview.ProcessInput(true, false, false, false);

            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Off));
            AssertDoorAndResidentPoses(fixture, powered: false);
        }

        [UnityTest]
        public IEnumerator DuplicateSpace_DoesNotRestartOrDuplicateTheRunningSequence()
        {
            PreviewFixture fixture = CreateFixture();
            yield return null;

            fixture.Preview.ProcessInput(false, false, true, false);
            float elapsedBeforeDuplicate = fixture.Preview.ElapsedSeconds;
            VillagePowerSequenceStepId? stepBeforeDuplicate = fixture.Preview.LastAppliedStep;
            fixture.Preview.ProcessInput(false, false, true, false);

            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Running));
            Assert.That(fixture.Preview.SequenceStartCount, Is.EqualTo(1));
            Assert.That(fixture.Preview.ElapsedSeconds, Is.EqualTo(elapsedBeforeDuplicate));
            Assert.That(fixture.Preview.LastAppliedStep, Is.EqualTo(stepBeforeDuplicate));
        }

        [UnityTest]
        public IEnumerator ResetDuringSequence_CancelsFutureProgressAndRestoresOffVisuals()
        {
            PreviewFixture fixture = CreateFixture();
            yield return null;
            fixture.Preview.SetPlaybackSpeed(0.01f);

            fixture.Preview.ProcessInput(false, false, true, false);
            yield return null;
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Running));

            fixture.Preview.ProcessInput(false, false, false, true);
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Off));
            Assert.That(fixture.Preview.ElapsedSeconds, Is.Zero);
            Assert.That(fixture.Preview.ActiveCableCount, Is.Zero);
            Assert.That(fixture.Preview.LitWindowCount, Is.Zero);
            Assert.That(fixture.Preview.LastAppliedStep, Is.Null);
            AssertOffVisuals(fixture);
            AssertDoorAndResidentPoses(fixture, powered: false);

            yield return null;
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Off));
            Assert.That(fixture.Preview.ElapsedSeconds, Is.Zero);
            AssertOffVisuals(fixture);

            fixture.Preview.ProcessInput(false, false, true, false);
            Assert.That(fixture.Preview.State, Is.EqualTo(VillagePowerSequenceState.Running));
            Assert.That(fixture.Preview.SequenceStartCount, Is.EqualTo(2));
            Assert.That(fixture.Preview.LastAppliedStep, Is.EqualTo(VillagePowerSequenceStepId.BatteryLock));
        }

        private PreviewFixture CreateFixture()
        {
            GameObject root = Track(new GameObject("VillagePowerPreviewFixture"));
            root.SetActive(false);

            VillagePowerVisualBindings bindings = root.AddComponent<VillagePowerVisualBindings>();
            VillagePowerMaterialPalette palette = Track(
                ScriptableObject.CreateInstance<VillagePowerMaterialPalette>());

            Material wall = CreateMaterial("Wall");
            Material wood = CreateMaterial("Wood");
            Material metal = CreateMaterial("Metal");
            Material cableOff = CreateMaterial("CableOff");
            Material cableOn = CreateMaterial("CableOn");
            Material windowOff = CreateMaterial("WindowOff");
            Material windowOn = CreateMaterial("WindowOn");
            Material generatorOff = CreateMaterial("GeneratorOff");
            Material generatorOn = CreateMaterial("GeneratorOn");
            Material elevatorOff = CreateMaterial("ElevatorOff");
            Material elevatorOn = CreateMaterial("ElevatorOn");
            palette.Configure(
                wall,
                wood,
                metal,
                cableOff,
                cableOn,
                windowOff,
                windowOn,
                generatorOff,
                generatorOn,
                elevatorOff,
                elevatorOn);

            Renderer[] cables = CreateRenderers(root.transform, "Cable", 5);
            Renderer[] windows = CreateRenderers(root.transform, "Window", 5);
            Light[] windowLights = CreateLights(root.transform, "WindowLight", 5);
            Transform leftDoor = CreateTransform(root.transform, "ElevatorDoorLeft", new Vector3(-0.25f, 0f, 0f));
            Transform rightDoor = CreateTransform(root.transform, "ElevatorDoorRight", new Vector3(0.25f, 0f, 0f));
            Transform[] residents = new Transform[3];
            Transform[] residentOffPositions = new Transform[3];
            Transform[] residentOnPositions = new Transform[3];
            for (int index = 0; index < residents.Length; index++)
            {
                float x = index - 1f;
                residents[index] = CreateTransform(root.transform, $"Resident{index + 1}", Vector3.zero);
                residentOffPositions[index] = CreateTransform(
                    root.transform,
                    $"ResidentOff{index + 1}",
                    new Vector3(x, 0f, 0f));
                residentOnPositions[index] = CreateTransform(
                    root.transform,
                    $"ResidentOn{index + 1}",
                    new Vector3(x, 0f, 1.2f));
            }

            Transform sparkPoint = CreateTransform(root.transform, "SparkPoint", Vector3.zero);
            Renderer sparkRenderer = CreateRenderer(sparkPoint, "SparkRenderer");
            Light sparkLight = CreateLight(sparkPoint, "SparkLight");
            Renderer generatorIndicator = CreateRenderer(root.transform, "GeneratorIndicator");
            Renderer generatorBody = CreateRenderer(root.transform, "GeneratorBody");
            Renderer centralRenderer = CreateRenderer(root.transform, "CentralLightRenderer");
            Renderer elevatorIndicator = CreateRenderer(root.transform, "ElevatorIndicator");
            Light generatorIndicatorLight = CreateLight(root.transform, "GeneratorIndicatorLight");
            Light centralLight = CreateLight(root.transform, "CentralPointLight");
            Light elevatorIndicatorLight = CreateLight(root.transform, "ElevatorIndicatorLight");
            Light coolLight = CreateLight(root.transform, "CoolEnvironmentLight");
            Light[] warmLights = CreateLights(root.transform, "WarmEnvironmentLight", 2);
            Transform batteryAnchor = CreateTransform(root.transform, "BatteryVisualAnchor", Vector3.zero);
            Transform elevatorCab = CreateTransform(root.transform, "ElevatorCab", Vector3.up * 0.5f);

            bindings.Configure(
                batteryAnchor,
                sparkPoint,
                generatorIndicator,
                cables,
                windows,
                windowLights,
                centralRenderer,
                centralLight,
                leftDoor,
                rightDoor,
                elevatorIndicator,
                residents,
                residentOffPositions,
                residentOnPositions,
                generatorBody,
                generatorIndicatorLight,
                elevatorIndicatorLight,
                sparkRenderer,
                sparkLight,
                elevatorCab,
                coolLight,
                warmLights);

            VillagePowerVisualPreview preview = root.AddComponent<VillagePowerVisualPreview>();
            preview.Configure(bindings, palette, Vector3.zero, Vector3.down * 0.12f, 0.72f);

            var fixture = new PreviewFixture(
                root,
                preview,
                cables,
                windows,
                windowLights,
                leftDoor,
                rightDoor,
                residents,
                residentOffPositions,
                residentOnPositions,
                cableOff,
                cableOn,
                windowOff,
                windowOn,
                0.72f);
            root.SetActive(true);
            return fixture;
        }

        private Material CreateMaterial(string name)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ??
                            Shader.Find("Standard") ??
                            Shader.Find("Unlit/Color") ??
                            Shader.Find("Hidden/Internal-Colored");
            Assert.That(shader, Is.Not.Null, "No test-compatible shader could be resolved.");
            return Track(new Material(shader) { name = name });
        }

        private static Renderer[] CreateRenderers(Transform parent, string prefix, int count)
        {
            var renderers = new Renderer[count];
            for (int index = 0; index < count; index++)
            {
                renderers[index] = CreateRenderer(parent, $"{prefix}{index + 1}");
            }

            return renderers;
        }

        private static Renderer CreateRenderer(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.AddComponent<MeshRenderer>();
        }

        private static Light[] CreateLights(Transform parent, string prefix, int count)
        {
            var lights = new Light[count];
            for (int index = 0; index < count; index++)
            {
                lights[index] = CreateLight(parent, $"{prefix}{index + 1}");
            }

            return lights;
        }

        private static Light CreateLight(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.AddComponent<Light>();
        }

        private static Transform CreateTransform(Transform parent, string name, Vector3 localPosition)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            return child.transform;
        }

        private static void AssertOffVisuals(PreviewFixture fixture)
        {
            Assert.That(fixture.Preview.ActiveCableCount, Is.Zero);
            Assert.That(fixture.Preview.LitWindowCount, Is.Zero);
            foreach (Renderer cable in fixture.Cables)
            {
                Assert.That(cable.sharedMaterial, Is.SameAs(fixture.CableOff));
            }

            for (int index = 0; index < fixture.Windows.Length; index++)
            {
                Assert.That(fixture.Windows[index].sharedMaterial, Is.SameAs(fixture.WindowOff));
                Assert.That(fixture.WindowLights[index].enabled, Is.False);
            }
        }

        private static void AssertPoweredVisuals(PreviewFixture fixture)
        {
            Assert.That(fixture.Preview.ActiveCableCount, Is.EqualTo(fixture.Cables.Length));
            Assert.That(fixture.Preview.LitWindowCount, Is.EqualTo(fixture.Windows.Length));
            foreach (Renderer cable in fixture.Cables)
            {
                Assert.That(cable.sharedMaterial, Is.SameAs(fixture.CableOn));
            }

            for (int index = 0; index < fixture.Windows.Length; index++)
            {
                Assert.That(fixture.Windows[index].sharedMaterial, Is.SameAs(fixture.WindowOn));
                Assert.That(fixture.WindowLights[index].enabled, Is.True);
            }
        }

        private static void AssertDoorAndResidentPoses(PreviewFixture fixture, bool powered)
        {
            Vector3 expectedLeft = powered
                ? fixture.LeftDoorClosedPosition + Vector3.left * fixture.DoorTravel
                : fixture.LeftDoorClosedPosition;
            Vector3 expectedRight = powered
                ? fixture.RightDoorClosedPosition + Vector3.right * fixture.DoorTravel
                : fixture.RightDoorClosedPosition;
            AssertVectorApproximately(fixture.LeftDoor.localPosition, expectedLeft);
            AssertVectorApproximately(fixture.RightDoor.localPosition, expectedRight);

            for (int index = 0; index < fixture.Residents.Length; index++)
            {
                Vector3 expected = powered
                    ? fixture.ResidentOnPositions[index].position
                    : fixture.ResidentOffPositions[index].position;
                AssertVectorApproximately(fixture.Residents[index].position, expected);
            }
        }

        private static void AssertVectorApproximately(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(0.0001f));
        }

        private T Track<T>(T value) where T : Object
        {
            _createdObjects.Add(value);
            return value;
        }

        private sealed class PreviewFixture
        {
            public PreviewFixture(
                GameObject root,
                VillagePowerVisualPreview preview,
                Renderer[] cables,
                Renderer[] windows,
                Light[] windowLights,
                Transform leftDoor,
                Transform rightDoor,
                Transform[] residents,
                Transform[] residentOffPositions,
                Transform[] residentOnPositions,
                Material cableOff,
                Material cableOn,
                Material windowOff,
                Material windowOn,
                float doorTravel)
            {
                Root = root;
                Preview = preview;
                Cables = cables;
                Windows = windows;
                WindowLights = windowLights;
                LeftDoor = leftDoor;
                RightDoor = rightDoor;
                Residents = residents;
                ResidentOffPositions = residentOffPositions;
                ResidentOnPositions = residentOnPositions;
                CableOff = cableOff;
                CableOn = cableOn;
                WindowOff = windowOff;
                WindowOn = windowOn;
                DoorTravel = doorTravel;
                LeftDoorClosedPosition = leftDoor.localPosition;
                RightDoorClosedPosition = rightDoor.localPosition;
            }

            public GameObject Root { get; }
            public VillagePowerVisualPreview Preview { get; }
            public Renderer[] Cables { get; }
            public Renderer[] Windows { get; }
            public Light[] WindowLights { get; }
            public Transform LeftDoor { get; }
            public Transform RightDoor { get; }
            public Transform[] Residents { get; }
            public Transform[] ResidentOffPositions { get; }
            public Transform[] ResidentOnPositions { get; }
            public Material CableOff { get; }
            public Material CableOn { get; }
            public Material WindowOff { get; }
            public Material WindowOn { get; }
            public float DoorTravel { get; }
            public Vector3 LeftDoorClosedPosition { get; }
            public Vector3 RightDoorClosedPosition { get; }
        }
    }
}
