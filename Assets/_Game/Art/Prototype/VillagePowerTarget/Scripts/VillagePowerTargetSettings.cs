using UnityEngine;

namespace AfterClosing.VillagePowerTarget
{
    [CreateAssetMenu(
        fileName = "VillagePowerTargetSettings",
        menuName = "After Closing/Visual Targets/Village Power Target Settings")]
    public sealed class VillagePowerTargetSettings : ScriptableObject
    {
        [SerializeField] private string playerSource = "VerticalSlice/Player CharacterController";
        [SerializeField] private float playerHeight = 1.6f;
        [SerializeField] private float playerRadius = 0.3f;
        [SerializeField] private float generatorHeight = 1.6f;
        [SerializeField] private float entranceHeight = 2f;
        [SerializeField] private float windowHeight = 0.96f;
        [SerializeField] private float elevatorDoorHeight = 2.16f;
        [SerializeField] private float centralLightHeight = 2.96f;
        [SerializeField] private float facadeHeight = 7.2f;
        [SerializeField] private float facadeWidth = 12.8f;

        public string PlayerSource => playerSource;
        public float PlayerHeight => playerHeight;
        public float PlayerRadius => playerRadius;
        public float GeneratorHeight => generatorHeight;
        public float EntranceHeight => entranceHeight;
        public float WindowHeight => windowHeight;
        public float ElevatorDoorHeight => elevatorDoorHeight;
        public float CentralLightHeight => centralLightHeight;
        public float FacadeHeight => facadeHeight;
        public float FacadeWidth => facadeWidth;

        public float GeneratorRatio => DivideByPlayer(generatorHeight);
        public float EntranceRatio => DivideByPlayer(entranceHeight);
        public float WindowRatio => DivideByPlayer(windowHeight);
        public float ElevatorDoorRatio => DivideByPlayer(elevatorDoorHeight);
        public float CentralLightRatio => DivideByPlayer(centralLightHeight);
        public float FacadeHeightRatio => DivideByPlayer(facadeHeight);
        public float FacadeWidthRatio => DivideByPlayer(facadeWidth);

        public void Configure(float actualPlayerHeight, float actualPlayerRadius, string source)
        {
            playerHeight = Mathf.Max(0.01f, actualPlayerHeight);
            playerRadius = Mathf.Max(0.01f, actualPlayerRadius);
            playerSource = string.IsNullOrWhiteSpace(source)
                ? "Unknown player source"
                : source;

            generatorHeight = playerHeight * 1f;
            entranceHeight = playerHeight * 1.25f;
            windowHeight = playerHeight * 0.6f;
            elevatorDoorHeight = playerHeight * 1.35f;
            centralLightHeight = playerHeight * 1.85f;
            facadeHeight = playerHeight * 4.5f;
            facadeWidth = playerHeight * 8f;
        }

        public bool ValidateScaleTargets(out string reason)
        {
            if (!IsFinitePositive(playerHeight) || !IsFinitePositive(playerRadius) ||
                !IsFinitePositive(generatorHeight) || !IsFinitePositive(entranceHeight) ||
                !IsFinitePositive(windowHeight) || !IsFinitePositive(elevatorDoorHeight) ||
                !IsFinitePositive(centralLightHeight) || !IsFinitePositive(facadeHeight) ||
                !IsFinitePositive(facadeWidth))
            {
                reason = "All scale target dimensions must be finite and positive.";
                return false;
            }

            if (!InRange(GeneratorRatio, 0.9f, 1.1f) ||
                !InRange(EntranceRatio, 1.2f, 1.3f) ||
                !InRange(WindowRatio, 0.5f, 0.7f) ||
                !InRange(ElevatorDoorRatio, 1.3f, 1.4f) ||
                !InRange(CentralLightRatio, 1.7f, 2f) ||
                !InRange(FacadeHeightRatio, 4f, 5f) ||
                !InRange(FacadeWidthRatio, 7f, 9f))
            {
                reason = "One or more village dimensions are outside the locked ratio ranges.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        private float DivideByPlayer(float value)
        {
            return playerHeight > 0f ? value / playerHeight : 0f;
        }

        private static bool InRange(float value, float minimum, float maximum)
        {
            return value >= minimum && value <= maximum;
        }

        private static bool IsFinitePositive(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
        }
    }
}
