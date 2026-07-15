using System.Collections.Generic;
using AfterClosing.Gameplay.Debugging;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterClosing.Tests.EditMode
{
    public sealed class VisualTargetLightingPreviewTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        private AmbientMode _originalAmbientMode;
        private Color _originalAmbientSky;
        private Color _originalAmbientEquator;
        private Color _originalAmbientGround;
        private float _originalAmbientIntensity;

        [SetUp]
        public void SetUp()
        {
            _originalAmbientMode = RenderSettings.ambientMode;
            _originalAmbientSky = RenderSettings.ambientSkyColor;
            _originalAmbientEquator = RenderSettings.ambientEquatorColor;
            _originalAmbientGround = RenderSettings.ambientGroundColor;
            _originalAmbientIntensity = RenderSettings.ambientIntensity;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
            RenderSettings.ambientMode = _originalAmbientMode;
            RenderSettings.ambientSkyColor = _originalAmbientSky;
            RenderSettings.ambientEquatorColor = _originalAmbientEquator;
            RenderSettings.ambientGroundColor = _originalAmbientGround;
            RenderSettings.ambientIntensity = _originalAmbientIntensity;
        }

        [Test]
        public void Configure_DefaultsToOpenAndTogglesLightingRoots()
        {
            GameObject openRig = Track(new GameObject("OpenLightingRig"));
            GameObject closedRig = Track(new GameObject("ClosedLightingRig"));
            openRig.SetActive(false);
            closedRig.SetActive(true);
            VisualTargetLightingPreview preview = CreatePreview();

            preview.Configure(openRig, closedRig);

            Assert.That(preview.CurrentMode, Is.EqualTo(VisualTargetLightingMode.Open));
            Assert.That(openRig.activeSelf, Is.True);
            Assert.That(closedRig.activeSelf, Is.False);
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Trilight));
        }

        [Test]
        public void ShowClosed_TogglesRootsAndAppliesClosedAmbientPalette()
        {
            GameObject openRig = Track(new GameObject("OpenLightingRig"));
            GameObject closedRig = Track(new GameObject("ClosedLightingRig"));
            VisualTargetLightingPreview preview = CreatePreview();
            Color openSky = new Color(0.7f, 0.6f, 0.5f);
            Color openEquator = new Color(0.4f, 0.35f, 0.3f);
            Color openGround = new Color(0.2f, 0.15f, 0.1f);
            Color closedSky = new Color(0.03f, 0.14f, 0.18f);
            Color closedEquator = new Color(0.02f, 0.08f, 0.1f);
            Color closedGround = new Color(0.01f, 0.025f, 0.03f);
            preview.Configure(
                openRig,
                closedRig,
                openSky,
                openEquator,
                openGround,
                1.1f,
                closedSky,
                closedEquator,
                closedGround,
                0.35f);

            preview.ShowClosed();

            Assert.That(preview.CurrentMode, Is.EqualTo(VisualTargetLightingMode.Closed));
            Assert.That(openRig.activeSelf, Is.False);
            Assert.That(closedRig.activeSelf, Is.True);
            Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(closedSky));
            Assert.That(RenderSettings.ambientEquatorColor, Is.EqualTo(closedEquator));
            Assert.That(RenderSettings.ambientGroundColor, Is.EqualTo(closedGround));
            Assert.That(RenderSettings.ambientIntensity, Is.EqualTo(0.35f).Within(0.0001f));
        }

        [Test]
        public void ShowOpen_AfterClosedRestoresOpenAmbientPalette()
        {
            GameObject openRig = Track(new GameObject("OpenLightingRig"));
            GameObject closedRig = Track(new GameObject("ClosedLightingRig"));
            VisualTargetLightingPreview preview = CreatePreview();
            Color openSky = new Color(0.72f, 0.64f, 0.48f);
            Color openEquator = new Color(0.42f, 0.36f, 0.25f);
            Color openGround = new Color(0.18f, 0.13f, 0.08f);
            preview.Configure(
                openRig,
                closedRig,
                openSky,
                openEquator,
                openGround,
                0.9f,
                Color.cyan,
                Color.blue,
                Color.black,
                0.25f,
                VisualTargetLightingMode.Closed);

            preview.ShowOpen();

            Assert.That(preview.CurrentMode, Is.EqualTo(VisualTargetLightingMode.Open));
            Assert.That(openRig.activeSelf, Is.True);
            Assert.That(closedRig.activeSelf, Is.False);
            Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(openSky));
            Assert.That(RenderSettings.ambientEquatorColor, Is.EqualTo(openEquator));
            Assert.That(RenderSettings.ambientGroundColor, Is.EqualTo(openGround));
            Assert.That(RenderSettings.ambientIntensity, Is.EqualTo(0.9f).Within(0.0001f));
        }

        private VisualTargetLightingPreview CreatePreview()
        {
            GameObject previewObject = Track(new GameObject("VisualTargetLightingPreview"));
            return previewObject.AddComponent<VisualTargetLightingPreview>();
        }

        private T Track<T>(T value) where T : Object
        {
            _createdObjects.Add(value);
            return value;
        }
    }
}
