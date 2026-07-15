using System;
using System.Collections.Generic;
using System.Linq;
using AfterClosing.VillagePowerTarget;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.VillagePowerTarget.Tests.EditMode
{
    public sealed class VillagePowerConfigurationSafetyTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            for (int index = _createdObjects.Count - 1; index >= 0; index--)
            {
                if (_createdObjects[index] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[index]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void EmptyPalette_ReportsMissingMaterialsWithoutThrowing()
        {
            VillagePowerMaterialPalette palette = Track(
                ScriptableObject.CreateInstance<VillagePowerMaterialPalette>());

            bool valid = false;
            string reason = null;
            Assert.DoesNotThrow(() => valid = palette.Validate(out reason));

            Assert.That(valid, Is.False);
            Assert.That(reason, Does.StartWith("Missing materials:"));
            Assert.That(reason, Does.Contain("cableOff"));
            Assert.That(reason, Does.Contain("windowOn"));
            Assert.That(reason, Does.Contain("elevatorIndicatorOn"));
        }

        [Test]
        public void IncompleteBindings_ReportMissingNullDuplicateAndWrongCountEntries()
        {
            GameObject root = Track(new GameObject("IncompleteBindings"));
            root.SetActive(false);
            VillagePowerVisualBindings bindings = root.AddComponent<VillagePowerVisualBindings>();
            Renderer repeatedRenderer = CreateChildRenderer(root.transform, "RepeatedRenderer");

            bindings.Configure(
                null,
                null,
                null,
                new[] { repeatedRenderer, repeatedRenderer },
                new Renderer[] { null },
                Array.Empty<Light>(),
                null,
                null,
                null,
                null,
                null,
                new Transform[] { null },
                Array.Empty<Transform>(),
                Array.Empty<Transform>(),
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                Array.Empty<Light>());

            IReadOnlyList<string> warnings = null;
            Assert.DoesNotThrow(() => warnings = bindings.CollectConfigurationWarnings());

            Assert.That(warnings, Is.Not.Null.And.Not.Empty);
            Assert.That(warnings.Any(value => value.Contains("Missing binding: batteryVisualAnchor")), Is.True);
            Assert.That(warnings.Any(value => value.Contains("cableRenderers has 2 entries")), Is.True);
            Assert.That(warnings.Any(value => value.Contains("cableRenderers repeats an entry")), Is.True);
            Assert.That(warnings.Any(value => value.Contains("windowEmissionRenderers has a null entry")), Is.True);
            Assert.That(warnings.Any(value => value.Contains("residentTransforms has 1 entries")), Is.True);
        }

        [Test]
        public void Preview_WithIncompleteBindingsAndPalette_DegradesWithoutExceptions()
        {
            GameObject root = Track(new GameObject("IncompletePreview"));
            root.SetActive(false);
            VillagePowerVisualBindings bindings = root.AddComponent<VillagePowerVisualBindings>();
            VillagePowerVisualPreview preview = root.AddComponent<VillagePowerVisualPreview>();
            VillagePowerMaterialPalette palette = Track(
                ScriptableObject.CreateInstance<VillagePowerMaterialPalette>());
            preview.Configure(bindings, palette, Vector3.zero, Vector3.down * 0.1f, 0.72f);

            Assert.DoesNotThrow(preview.ApplyPowerOffImmediate);
            Assert.DoesNotThrow(preview.ApplyPowerOnImmediate);
            Assert.That(preview.State, Is.EqualTo(VillagePowerSequenceState.Complete));
            Assert.DoesNotThrow(
                () => preview.ApplySequenceThroughStep(VillagePowerSequenceStepId.Window03));
            Assert.DoesNotThrow(() => preview.ProcessInput(false, false, false, true));
            Assert.That(preview.State, Is.EqualTo(VillagePowerSequenceState.Off));
        }

        private static Renderer CreateChildRenderer(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.AddComponent<MeshRenderer>();
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            _createdObjects.Add(value);
            return value;
        }
    }
}
