using AfterClosing.AI;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class AuditorPerceptionMathTests
    {
        private GameObject _gameObject;

        [TearDown]
        public void TearDown()
        {
            if (_gameObject != null)
            {
                Object.DestroyImmediate(_gameObject);
            }
        }

        [Test]
        public void VisionCone_InFrontAndAtBoundary_IsVisible()
        {
            Assert.That(
                AuditorPerceptionMath.IsWithinVisionCone(
                    Vector3.zero,
                    Vector3.forward,
                    new Vector3(0f, 0f, 5f),
                    10f,
                    90f),
                Is.True);
            Assert.That(
                AuditorPerceptionMath.IsWithinVisionCone(
                    Vector3.zero,
                    Vector3.forward,
                    new Vector3(5f, 0f, 5f),
                    10f,
                    90f),
                Is.True);
        }

        [Test]
        public void VisionCone_BehindOrBeyondRange_IsNotVisible()
        {
            Assert.That(
                AuditorPerceptionMath.IsWithinVisionCone(
                    Vector3.zero,
                    Vector3.forward,
                    Vector3.back,
                    10f,
                    120f),
                Is.False);
            Assert.That(
                AuditorPerceptionMath.IsWithinVisionCone(
                    Vector3.zero,
                    Vector3.forward,
                    new Vector3(0f, 0f, 10.01f),
                    10f,
                    120f),
                Is.False);
        }

        [Test]
        public void NoiseAudibility_UsesLoudnessSensitivityDistanceAndAge()
        {
            var noise = new NoiseEvent(new Vector3(8f, 0f, 0f), 5f, 10d, 42);

            Assert.That(
                AuditorPerceptionMath.IsNoiseAudible(
                    noise,
                    Vector3.zero,
                    2f,
                    12d,
                    5f),
                Is.True);
            Assert.That(
                AuditorPerceptionMath.IsNoiseAudible(
                    noise,
                    Vector3.zero,
                    1f,
                    12d,
                    5f),
                Is.False);
            Assert.That(
                AuditorPerceptionMath.IsNoiseAudible(
                    noise,
                    Vector3.zero,
                    2f,
                    16d,
                    5f),
                Is.False);
        }

        [Test]
        public void NoiseEventSystem_WhenCapacityIsExceeded_KeepsNewestSignals()
        {
            _gameObject = new GameObject("Noise Event System Test");
            NoiseEventSystem system = _gameObject.AddComponent<NoiseEventSystem>();
            system.Configure(2, 20f);
            system.Report(new NoiseEvent(new Vector3(1f, 0f, 0f), 1f, 1d, 1));
            system.Report(new NoiseEvent(new Vector3(2f, 0f, 0f), 3f, 2d, 2));
            system.Report(new NoiseEvent(new Vector3(3f, 0f, 0f), 8f, 3d, 3));

            bool found = system.TryGetStrongestAudible(
                Vector3.zero,
                1f,
                4d,
                out NoiseEvent strongest);

            Assert.That(system.BufferedCount, Is.EqualTo(2));
            Assert.That(found, Is.True);
            Assert.That(strongest.SourceInstanceId, Is.EqualTo(3));
        }

        [Test]
        public void ArchetypeConfigure_SanitizesInvalidValues()
        {
            AIArchetypeDefinition definition = ScriptableObject.CreateInstance<
                AIArchetypeDefinition>();
            try
            {
                definition.Configure(
                    "  test_auditor  ",
                    -1f,
                    float.NaN,
                    2f,
                    -5f,
                    999f,
                    -1f,
                    0f,
                    -1f,
                    1f,
                    1f,
                    1f,
                    1f,
                    1f,
                    1f,
                    1f);

                Assert.That(definition.Id, Is.EqualTo("test_auditor"));
                Assert.That(definition.PatrolSpeed, Is.Zero);
                Assert.That(definition.ApproachSpeed, Is.GreaterThan(0f));
                Assert.That(definition.VisionDistance, Is.Zero);
                Assert.That(definition.VisionAngle, Is.EqualTo(360f));
                Assert.That(definition.HearingSensitivity, Is.Zero);
                Assert.That(definition.PerceptionInterval, Is.EqualTo(0.02f));
                Assert.That(definition.NoiseMemoryDuration, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }
    }
}
