using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterClosing.VillagePowerTarget
{
    /// <summary>
    /// Explicit scene references for the isolated village power visual target. The component
    /// never resolves objects by name, so a partially configured target can degrade safely.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillagePowerVisualBindings : MonoBehaviour
    {
        [Header("Required visual target bindings")]
        [SerializeField] private Transform batteryVisualAnchor;
        [SerializeField] private Transform sparkPoint;
        [SerializeField] private Renderer generatorIndicator;
        [SerializeField] private Renderer[] cableRenderers = Array.Empty<Renderer>();
        [SerializeField] private Renderer[] windowEmissionRenderers = Array.Empty<Renderer>();
        [SerializeField] private Light[] windowLights = Array.Empty<Light>();
        [SerializeField] private Renderer centralLightRenderer;
        [SerializeField] private Light centralPointLight;
        [SerializeField] private Transform elevatorDoorLeft;
        [SerializeField] private Transform elevatorDoorRight;
        [SerializeField] private Renderer elevatorIndicator;
        [SerializeField] private Transform[] residentTransforms = Array.Empty<Transform>();
        [SerializeField] private Transform[] residentOffPositions = Array.Empty<Transform>();
        [SerializeField] private Transform[] residentOnPositions = Array.Empty<Transform>();

        [Header("Supporting preview bindings")]
        [SerializeField] private Renderer generatorBodyRenderer;
        [SerializeField] private Light generatorIndicatorLight;
        [SerializeField] private Light elevatorIndicatorLight;
        [SerializeField] private Renderer sparkRenderer;
        [SerializeField] private Light sparkLight;
        [SerializeField] private Transform elevatorCab;
        [SerializeField] private Light coolEnvironmentLight;
        [SerializeField] private Light[] warmEnvironmentLights = Array.Empty<Light>();

        public Transform BatteryVisualAnchor => batteryVisualAnchor;
        public Transform SparkPoint => sparkPoint;
        public Renderer GeneratorIndicator => generatorIndicator;
        public IReadOnlyList<Renderer> CableRenderers => cableRenderers ?? Array.Empty<Renderer>();
        public IReadOnlyList<Renderer> WindowEmissionRenderers => windowEmissionRenderers ?? Array.Empty<Renderer>();
        public IReadOnlyList<Light> WindowLights => windowLights ?? Array.Empty<Light>();
        public Renderer CentralLightRenderer => centralLightRenderer;
        public Light CentralPointLight => centralPointLight;
        public Transform ElevatorDoorLeft => elevatorDoorLeft;
        public Transform ElevatorDoorRight => elevatorDoorRight;
        public Renderer ElevatorIndicator => elevatorIndicator;
        public IReadOnlyList<Transform> ResidentTransforms => residentTransforms ?? Array.Empty<Transform>();
        public IReadOnlyList<Transform> ResidentOffPositions => residentOffPositions ?? Array.Empty<Transform>();
        public IReadOnlyList<Transform> ResidentOnPositions => residentOnPositions ?? Array.Empty<Transform>();
        public Renderer GeneratorBodyRenderer => generatorBodyRenderer;
        public Light GeneratorIndicatorLight => generatorIndicatorLight;
        public Light ElevatorIndicatorLight => elevatorIndicatorLight;
        public Renderer SparkRenderer => sparkRenderer;
        public Light SparkLight => sparkLight;
        public Transform ElevatorCab => elevatorCab;
        public Light CoolEnvironmentLight => coolEnvironmentLight;
        public IReadOnlyList<Light> WarmEnvironmentLights => warmEnvironmentLights ?? Array.Empty<Light>();

        public void Configure(
            Transform configuredBatteryVisualAnchor,
            Transform configuredSparkPoint,
            Renderer configuredGeneratorIndicator,
            Renderer[] configuredCableRenderers,
            Renderer[] configuredWindowRenderers,
            Light[] configuredWindowLights,
            Renderer configuredCentralLightRenderer,
            Light configuredCentralPointLight,
            Transform configuredElevatorDoorLeft,
            Transform configuredElevatorDoorRight,
            Renderer configuredElevatorIndicator,
            Transform[] configuredResidentTransforms,
            Transform[] configuredResidentOffPositions,
            Transform[] configuredResidentOnPositions,
            Renderer configuredGeneratorBodyRenderer,
            Light configuredGeneratorIndicatorLight,
            Light configuredElevatorIndicatorLight,
            Renderer configuredSparkRenderer,
            Light configuredSparkLight,
            Transform configuredElevatorCab,
            Light configuredCoolEnvironmentLight,
            Light[] configuredWarmEnvironmentLights)
        {
            batteryVisualAnchor = configuredBatteryVisualAnchor;
            sparkPoint = configuredSparkPoint;
            generatorIndicator = configuredGeneratorIndicator;
            cableRenderers = configuredCableRenderers ?? Array.Empty<Renderer>();
            windowEmissionRenderers = configuredWindowRenderers ?? Array.Empty<Renderer>();
            windowLights = configuredWindowLights ?? Array.Empty<Light>();
            centralLightRenderer = configuredCentralLightRenderer;
            centralPointLight = configuredCentralPointLight;
            elevatorDoorLeft = configuredElevatorDoorLeft;
            elevatorDoorRight = configuredElevatorDoorRight;
            elevatorIndicator = configuredElevatorIndicator;
            residentTransforms = configuredResidentTransforms ?? Array.Empty<Transform>();
            residentOffPositions = configuredResidentOffPositions ?? Array.Empty<Transform>();
            residentOnPositions = configuredResidentOnPositions ?? Array.Empty<Transform>();
            generatorBodyRenderer = configuredGeneratorBodyRenderer;
            generatorIndicatorLight = configuredGeneratorIndicatorLight;
            elevatorIndicatorLight = configuredElevatorIndicatorLight;
            sparkRenderer = configuredSparkRenderer;
            sparkLight = configuredSparkLight;
            elevatorCab = configuredElevatorCab;
            coolEnvironmentLight = configuredCoolEnvironmentLight;
            warmEnvironmentLights = configuredWarmEnvironmentLights ?? Array.Empty<Light>();
        }

        public IReadOnlyList<string> CollectConfigurationWarnings()
        {
            var warnings = new List<string>();
            AddIfMissing(warnings, batteryVisualAnchor, nameof(batteryVisualAnchor));
            AddIfMissing(warnings, sparkPoint, nameof(sparkPoint));
            AddIfMissing(warnings, generatorIndicator, nameof(generatorIndicator));
            AddIfMissing(warnings, centralLightRenderer, nameof(centralLightRenderer));
            AddIfMissing(warnings, centralPointLight, nameof(centralPointLight));
            AddIfMissing(warnings, elevatorDoorLeft, nameof(elevatorDoorLeft));
            AddIfMissing(warnings, elevatorDoorRight, nameof(elevatorDoorRight));
            AddIfMissing(warnings, elevatorIndicator, nameof(elevatorIndicator));
            AddIfMissing(warnings, generatorBodyRenderer, nameof(generatorBodyRenderer));
            AddIfMissing(warnings, generatorIndicatorLight, nameof(generatorIndicatorLight));
            AddIfMissing(warnings, elevatorIndicatorLight, nameof(elevatorIndicatorLight));
            AddIfMissing(warnings, sparkRenderer, nameof(sparkRenderer));
            AddIfMissing(warnings, sparkLight, nameof(sparkLight));
            AddIfMissing(warnings, elevatorCab, nameof(elevatorCab));
            AddIfMissing(warnings, coolEnvironmentLight, nameof(coolEnvironmentLight));

            ValidateArray(warnings, cableRenderers, VillagePowerSequenceDefinition.CableCount, nameof(cableRenderers));
            ValidateArray(warnings, windowEmissionRenderers, VillagePowerSequenceDefinition.WindowCount, nameof(windowEmissionRenderers));
            ValidateArray(warnings, windowLights, VillagePowerSequenceDefinition.WindowCount, nameof(windowLights));
            ValidateArray(warnings, residentTransforms, VillagePowerSequenceDefinition.ResidentCount, nameof(residentTransforms));
            ValidateArray(warnings, residentOffPositions, VillagePowerSequenceDefinition.ResidentCount, nameof(residentOffPositions));
            ValidateArray(warnings, residentOnPositions, VillagePowerSequenceDefinition.ResidentCount, nameof(residentOnPositions));
            ValidateArray(warnings, warmEnvironmentLights, 2, nameof(warmEnvironmentLights));
            return warnings;
        }

        public int LogConfigurationWarnings()
        {
            IReadOnlyList<string> warnings = CollectConfigurationWarnings();
            for (int index = 0; index < warnings.Count; index++)
            {
                Debug.LogWarning($"[VillagePowerTarget] {warnings[index]}", this);
            }

            return warnings.Count;
        }

        private void Awake()
        {
            LogConfigurationWarnings();
        }

        private static void AddIfMissing(ICollection<string> warnings, UnityEngine.Object value, string fieldName)
        {
            if (value == null)
            {
                warnings.Add($"Missing binding: {fieldName}.");
            }
        }

        private static void ValidateArray<T>(
            ICollection<string> warnings,
            T[] values,
            int expectedCount,
            string fieldName)
            where T : UnityEngine.Object
        {
            if (values == null)
            {
                warnings.Add($"Binding array {fieldName} is null; expected {expectedCount} ordered entries.");
                return;
            }

            if (values.Length != expectedCount)
            {
                warnings.Add($"Binding array {fieldName} has {values.Length} entries; expected {expectedCount}.");
            }

            var unique = new HashSet<T>();
            for (int index = 0; index < values.Length; index++)
            {
                if (values[index] == null)
                {
                    warnings.Add($"Binding array {fieldName} has a null entry at index {index}.");
                }
                else if (!unique.Add(values[index]))
                {
                    warnings.Add($"Binding array {fieldName} repeats an entry at index {index}.");
                }
            }
        }
    }
}
