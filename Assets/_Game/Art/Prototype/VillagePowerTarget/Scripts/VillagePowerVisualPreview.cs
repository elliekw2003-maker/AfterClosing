using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterClosing.VillagePowerTarget
{
    /// <summary>
    /// Visual-only preview for the Village Power target. It must remain independent from
    /// MissionDirector, SaveGameManager, VillageUpgrade, and StorePhaseDirector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillagePowerVisualPreview : MonoBehaviour
    {
        private const float SparkEndTime = 0.92f;
        private const float DoorAnimationEndTime = 6.2f;

        [SerializeField] private VillagePowerVisualBindings bindings;
        [SerializeField] private VillagePowerMaterialPalette materialPalette;
        [SerializeField, Min(0.01f)] private float playbackSpeed = 1f;
        [SerializeField] private Vector3 batteryUnlockedLocalPosition;
        [SerializeField] private Vector3 batteryLockedLocalPosition;
        [SerializeField, Min(0.01f)] private float elevatorDoorTravel = 0.72f;

        private readonly VillagePowerSequenceModel _sequence = new();
        private bool _poseCacheReady;
        private Vector3 _leftDoorClosedPosition;
        private Vector3 _rightDoorClosedPosition;
        private Vector3 _elevatorCabBasePosition;
        private Vector3 _generatorBodyBaseScale;

        public event Action<VillagePowerSequenceStepId> SequenceStepApplied;

        public VillagePowerSequenceState State => _sequence.State;
        public float ElapsedSeconds => _sequence.ElapsedSeconds;
        public int ActiveCableCount => _sequence.ActiveCableCount;
        public int LitWindowCount => _sequence.LitWindowCount;
        public bool IsSequencePlaying => _sequence.IsRunning;
        public bool IsComplete => _sequence.IsComplete;
        public int SequenceStartCount { get; private set; }
        public float PlaybackSpeed => playbackSpeed;
        public VillagePowerSequenceStepId? LastAppliedStep { get; private set; }
        public VillagePowerVisualBindings Bindings => bindings;
        public VillagePowerMaterialPalette MaterialPalette => materialPalette;

        public void Configure(
            VillagePowerVisualBindings configuredBindings,
            VillagePowerMaterialPalette configuredPalette,
            Vector3 unlockedBatteryPosition,
            Vector3 lockedBatteryPosition,
            float doorTravel)
        {
            bindings = configuredBindings;
            materialPalette = configuredPalette;
            batteryUnlockedLocalPosition = unlockedBatteryPosition;
            batteryLockedLocalPosition = lockedBatteryPosition;
            elevatorDoorTravel = Mathf.Max(0.01f, doorTravel);
            _poseCacheReady = false;
            EnsurePoseCache();
        }

        public void SetPlaybackSpeed(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Playback speed must be finite and positive.");
            }

            playbackSpeed = value;
        }

        public bool PlaySequence()
        {
            if (_sequence.State != VillagePowerSequenceState.Off)
            {
                return false;
            }

            EnsurePoseCache();
            ApplyOffVisuals();
            bool started = _sequence.TryStart(ApplySequenceStep);
            if (started)
            {
                SequenceStartCount++;
            }

            return started;
        }

        public void ApplyPowerOffImmediate()
        {
            _sequence.Reset();
            LastAppliedStep = null;
            EnsurePoseCache();
            ApplyOffVisuals();
        }

        public void ApplyPowerOnImmediate()
        {
            EnsurePoseCache();
            ApplyOffVisuals();
            _sequence.ForceComplete(ApplySequenceStep);
            UpdateContinuousVisuals(VillagePowerSequenceDefinition.DurationSeconds);
        }

        public void ResetPreview()
        {
            ApplyPowerOffImmediate();
        }

        public void ProcessInput(bool showOff, bool showOn, bool startSequence, bool reset)
        {
            if (reset)
            {
                ResetPreview();
                return;
            }

            if (showOff)
            {
                ApplyPowerOffImmediate();
            }
            else if (showOn)
            {
                ApplyPowerOnImmediate();
            }
            else if (startSequence)
            {
                PlaySequence();
            }
        }

        public void ProcessKeyboardInput(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return;
            }

            ProcessInput(
                keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame,
                keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame,
                keyboard.spaceKey.wasPressedThisFrame,
                keyboard.rKey.wasPressedThisFrame);
        }

        /// <summary>
        /// Editor capture hook that reconstructs a deterministic still without running play mode.
        /// </summary>
        public void ApplySequenceThroughStep(VillagePowerSequenceStepId finalStep)
        {
            EnsurePoseCache();
            _sequence.Reset();
            ApplyOffVisuals();

            IReadOnlyList<VillagePowerSequenceStep> steps = VillagePowerSequenceDefinition.Steps;
            float previewTime = -1f;
            for (int index = 0; index < steps.Count; index++)
            {
                if (steps[index].Id == finalStep)
                {
                    previewTime = steps[index].TimeSeconds;
                    break;
                }
            }

            if (previewTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(finalStep), finalStep, "Unknown sequence step.");
            }

            _sequence.TryStart(ApplySequenceStep);
            _sequence.Advance(previewTime, ApplySequenceStep);
            UpdateContinuousVisuals(previewTime);
        }

        private void Awake()
        {
            EnsurePoseCache();
            if (bindings == null)
            {
                Debug.LogWarning("[VillagePowerTarget] Preview has no VillagePowerVisualBindings reference.", this);
            }

            if (materialPalette == null)
            {
                Debug.LogWarning("[VillagePowerTarget] Preview has no material palette reference.", this);
            }
        }

        private void Start()
        {
            ApplyPowerOffImmediate();
        }

        private void Update()
        {
            ProcessKeyboardInput(Keyboard.current);
            if (!_sequence.IsRunning)
            {
                return;
            }

            float deltaSeconds = Time.unscaledDeltaTime * playbackSpeed;
            _sequence.Advance(deltaSeconds, ApplySequenceStep);
            UpdateContinuousVisuals(_sequence.ElapsedSeconds);
        }

        private void ApplyOffVisuals()
        {
            Material cableMaterial = materialPalette != null ? materialPalette.CableOff : null;
            Material windowMaterial = materialPalette != null ? materialPalette.WindowOff : null;
            Material generatorMaterial = materialPalette != null ? materialPalette.GeneratorOff : null;
            Material elevatorMaterial = materialPalette != null ? materialPalette.ElevatorIndicatorOff : null;

            SetRendererMaterial(bindings != null ? bindings.GeneratorBodyRenderer : null, generatorMaterial);
            SetRendererMaterial(bindings != null ? bindings.GeneratorIndicator : null, generatorMaterial);
            SetRendererCollection(bindings != null ? bindings.CableRenderers : null, cableMaterial);
            SetRendererCollection(bindings != null ? bindings.WindowEmissionRenderers : null, windowMaterial);
            SetRendererMaterial(bindings != null ? bindings.CentralLightRenderer : null, windowMaterial);
            SetRendererMaterial(bindings != null ? bindings.ElevatorIndicator : null, elevatorMaterial);

            SetLightCollection(bindings != null ? bindings.WindowLights : null, false);
            SetLightEnabled(bindings != null ? bindings.CentralPointLight : null, false);
            SetLightEnabled(bindings != null ? bindings.GeneratorIndicatorLight : null, false);
            SetLightEnabled(bindings != null ? bindings.ElevatorIndicatorLight : null, false);
            SetLightEnabled(bindings != null ? bindings.SparkLight : null, false);
            SetRendererEnabled(bindings != null ? bindings.SparkRenderer : null, false);
            SetLightEnabled(bindings != null ? bindings.CoolEnvironmentLight : null, true);
            SetLightCollection(bindings != null ? bindings.WarmEnvironmentLights : null, false);

            Transform sparkTransform = bindings != null ? bindings.SparkPoint : null;
            if (sparkTransform != null)
            {
                sparkTransform.gameObject.SetActive(false);
            }

            Transform batteryAnchor = bindings != null ? bindings.BatteryVisualAnchor : null;
            if (batteryAnchor != null)
            {
                batteryAnchor.localPosition = batteryUnlockedLocalPosition;
                batteryAnchor.localRotation = Quaternion.identity;
            }

            RestoreDoorPose(0f);
            RestoreResidentPose(0f);
            RestoreElevatorCabPose();
            RestoreGeneratorBodyScale();
        }

        private void ApplySequenceStep(VillagePowerSequenceStepId stepId)
        {
            LastAppliedStep = stepId;
            int stepValue = (int)stepId;
            switch (stepId)
            {
                case VillagePowerSequenceStepId.GeneratorIndicator:
                    SetRendererMaterial(bindings != null ? bindings.GeneratorIndicator : null,
                        materialPalette != null ? materialPalette.GeneratorOn : null);
                    SetLightEnabled(bindings != null ? bindings.GeneratorIndicatorLight : null, true);
                    break;

                case VillagePowerSequenceStepId.CentralLight:
                    SetRendererMaterial(bindings != null ? bindings.CentralLightRenderer : null,
                        materialPalette != null ? materialPalette.WindowOn : null);
                    SetLightEnabled(bindings != null ? bindings.CentralPointLight : null, true);
                    SetLightEnabled(bindings != null ? bindings.CoolEnvironmentLight : null, false);
                    SetLightCollection(bindings != null ? bindings.WarmEnvironmentLights : null, true);
                    break;

                case VillagePowerSequenceStepId.ElevatorIndicator:
                    SetRendererMaterial(bindings != null ? bindings.ElevatorIndicator : null,
                        materialPalette != null ? materialPalette.ElevatorIndicatorOn : null);
                    SetLightEnabled(bindings != null ? bindings.ElevatorIndicatorLight : null, true);
                    break;

                case VillagePowerSequenceStepId.Complete:
                    SetSparkVisible(false);
                    RestoreDoorPose(1f);
                    RestoreResidentPose(1f);
                    RestoreElevatorCabPose();
                    RestoreGeneratorBodyScale();
                    break;
            }

            if (stepValue >= (int)VillagePowerSequenceStepId.Cable01 &&
                stepValue <= (int)VillagePowerSequenceStepId.Cable05)
            {
                SetCablePowered(stepValue - (int)VillagePowerSequenceStepId.Cable01);
            }
            else if (stepValue >= (int)VillagePowerSequenceStepId.Window01 &&
                     stepValue <= (int)VillagePowerSequenceStepId.Window05)
            {
                SetWindowPowered(stepValue - (int)VillagePowerSequenceStepId.Window01);
            }

            if (stepId == VillagePowerSequenceStepId.Spark)
            {
                SetSparkVisible(true);
            }

            SequenceStepApplied?.Invoke(stepId);
        }

        private void UpdateContinuousVisuals(float elapsedSeconds)
        {
            Transform batteryAnchor = bindings != null ? bindings.BatteryVisualAnchor : null;
            if (batteryAnchor != null)
            {
                float lockT = Mathf.Clamp01(elapsedSeconds / 0.35f);
                batteryAnchor.localPosition = Vector3.Lerp(
                    batteryUnlockedLocalPosition,
                    batteryLockedLocalPosition,
                    Smooth(lockT));
            }

            Renderer generatorBody = bindings != null ? bindings.GeneratorBodyRenderer : null;
            if (generatorBody != null && elapsedSeconds >= 0.4f && elapsedSeconds < 1f)
            {
                float reactionT = Mathf.InverseLerp(0.4f, 1f, elapsedSeconds);
                float pulse = Mathf.Sin(reactionT * Mathf.PI) * 0.055f;
                generatorBody.transform.localScale = _generatorBodyBaseScale * (1f + pulse);
            }
            else
            {
                RestoreGeneratorBodyScale();
            }

            if (elapsedSeconds >= VillagePowerSequenceDefinition.Steps[(int)VillagePowerSequenceStepId.Spark].TimeSeconds &&
                elapsedSeconds < SparkEndTime)
            {
                SetSparkVisible(true);
            }
            else if (elapsedSeconds >= SparkEndTime)
            {
                SetSparkVisible(false);
            }

            Transform elevatorCab = bindings != null ? bindings.ElevatorCab : null;
            if (elevatorCab != null && elapsedSeconds >= 5.2f && elapsedSeconds < 5.6f)
            {
                float motorT = Mathf.InverseLerp(5.2f, 5.6f, elapsedSeconds);
                elevatorCab.localPosition = _elevatorCabBasePosition +
                                            Vector3.up * (Mathf.Sin(motorT * Mathf.PI * 6f) * 0.025f);
            }
            else
            {
                RestoreElevatorCabPose();
            }

            if (elapsedSeconds >= 5.6f)
            {
                float doorT = Mathf.InverseLerp(5.6f, DoorAnimationEndTime, elapsedSeconds);
                RestoreDoorPose(Smooth(doorT));
            }

            if (elapsedSeconds >= 6.2f)
            {
                float residentsT = Mathf.InverseLerp(6.2f, VillagePowerSequenceDefinition.DurationSeconds, elapsedSeconds);
                RestoreResidentPose(Smooth(residentsT));
            }
        }

        private void SetCablePowered(int index)
        {
            IReadOnlyList<Renderer> renderers = bindings != null ? bindings.CableRenderers : null;
            if (renderers == null || index < 0 || index >= renderers.Count)
            {
                return;
            }

            SetRendererMaterial(renderers[index], materialPalette != null ? materialPalette.CableOn : null);
        }

        private void SetWindowPowered(int index)
        {
            IReadOnlyList<Renderer> renderers = bindings != null ? bindings.WindowEmissionRenderers : null;
            IReadOnlyList<Light> lights = bindings != null ? bindings.WindowLights : null;

            if (renderers != null && index >= 0 && index < renderers.Count)
            {
                SetRendererMaterial(renderers[index], materialPalette != null ? materialPalette.WindowOn : null);
            }

            if (lights != null && index >= 0 && index < lights.Count)
            {
                SetLightEnabled(lights[index], true);
            }
        }

        private void RestoreDoorPose(float openAmount)
        {
            if (!_poseCacheReady)
            {
                return;
            }

            float clamped = Mathf.Clamp01(openAmount);
            Transform left = bindings != null ? bindings.ElevatorDoorLeft : null;
            Transform right = bindings != null ? bindings.ElevatorDoorRight : null;
            if (left != null)
            {
                left.localPosition = Vector3.Lerp(
                    _leftDoorClosedPosition,
                    _leftDoorClosedPosition + Vector3.left * elevatorDoorTravel,
                    clamped);
            }

            if (right != null)
            {
                right.localPosition = Vector3.Lerp(
                    _rightDoorClosedPosition,
                    _rightDoorClosedPosition + Vector3.right * elevatorDoorTravel,
                    clamped);
            }
        }

        private void RestoreResidentPose(float onAmount)
        {
            IReadOnlyList<Transform> residents = bindings != null ? bindings.ResidentTransforms : null;
            IReadOnlyList<Transform> offPositions = bindings != null ? bindings.ResidentOffPositions : null;
            IReadOnlyList<Transform> onPositions = bindings != null ? bindings.ResidentOnPositions : null;
            if (residents == null || offPositions == null || onPositions == null)
            {
                return;
            }

            int count = Mathf.Min(residents.Count, Mathf.Min(offPositions.Count, onPositions.Count));
            float clamped = Mathf.Clamp01(onAmount);
            for (int index = 0; index < count; index++)
            {
                Transform resident = residents[index];
                Transform offPosition = offPositions[index];
                Transform onPosition = onPositions[index];
                if (resident == null || offPosition == null || onPosition == null)
                {
                    continue;
                }

                resident.position = Vector3.Lerp(offPosition.position, onPosition.position, clamped);
                resident.rotation = Quaternion.Slerp(offPosition.rotation, onPosition.rotation, clamped);
            }
        }

        private void RestoreElevatorCabPose()
        {
            Transform cab = bindings != null ? bindings.ElevatorCab : null;
            if (_poseCacheReady && cab != null)
            {
                cab.localPosition = _elevatorCabBasePosition;
            }
        }

        private void RestoreGeneratorBodyScale()
        {
            Renderer generatorBody = bindings != null ? bindings.GeneratorBodyRenderer : null;
            if (_poseCacheReady && generatorBody != null)
            {
                generatorBody.transform.localScale = _generatorBodyBaseScale;
            }
        }

        private void SetSparkVisible(bool visible)
        {
            Transform sparkTransform = bindings != null ? bindings.SparkPoint : null;
            if (sparkTransform != null)
            {
                sparkTransform.gameObject.SetActive(visible);
            }

            SetRendererEnabled(bindings != null ? bindings.SparkRenderer : null, visible);
            SetLightEnabled(bindings != null ? bindings.SparkLight : null, visible);
        }

        private void EnsurePoseCache()
        {
            if (_poseCacheReady || bindings == null)
            {
                return;
            }

            if (bindings.ElevatorDoorLeft != null)
            {
                _leftDoorClosedPosition = bindings.ElevatorDoorLeft.localPosition;
            }

            if (bindings.ElevatorDoorRight != null)
            {
                _rightDoorClosedPosition = bindings.ElevatorDoorRight.localPosition;
            }

            if (bindings.ElevatorCab != null)
            {
                _elevatorCabBasePosition = bindings.ElevatorCab.localPosition;
            }

            if (bindings.GeneratorBodyRenderer != null)
            {
                _generatorBodyBaseScale = bindings.GeneratorBodyRenderer.transform.localScale;
            }

            _poseCacheReady = true;
        }

        private static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static void SetRendererCollection(IReadOnlyList<Renderer> renderers, Material material)
        {
            if (renderers == null)
            {
                return;
            }

            for (int index = 0; index < renderers.Count; index++)
            {
                SetRendererMaterial(renderers[index], material);
            }
        }

        private static void SetRendererMaterial(Renderer renderer, Material material)
        {
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void SetRendererEnabled(Renderer renderer, bool enabled)
        {
            if (renderer != null)
            {
                renderer.enabled = enabled;
            }
        }

        private static void SetLightCollection(IReadOnlyList<Light> lights, bool enabled)
        {
            if (lights == null)
            {
                return;
            }

            for (int index = 0; index < lights.Count; index++)
            {
                SetLightEnabled(lights[index], enabled);
            }
        }

        private static void SetLightEnabled(Light light, bool enabled)
        {
            if (light != null)
            {
                light.enabled = enabled;
            }
        }
    }
}
