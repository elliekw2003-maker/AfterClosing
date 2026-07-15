using UnityEngine;

namespace AfterClosing.Gameplay.Debugging
{
    [CreateAssetMenu(
        fileName = "VisualTargetSmokeTestData",
        menuName = "After Closing/Debug/Visual Target Smoke Test Data")]
    public sealed class VisualTargetSmokeTestData : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _gameplayPlayerHeight = 1.6f;
        [SerializeField, Min(0f)] private float _blenderTinyfolkHeight;
        [SerializeField, Min(0f)] private float _batteryHeight;
        [SerializeField, Min(0f)] private float _sodaCanHeight;
        [SerializeField, Min(0f)] private float _cerealBoxHeight;
        [SerializeField, Min(0f)] private float _closerHeight;
        [SerializeField] private bool _fullShelfFitsGameCamera;
        [SerializeField, Min(0)] private int _sourceMaterialCount;
        [SerializeField, Min(0)] private int _remappedMaterialCount;
        [SerializeField] private string[] _unmappedMaterialNames = System.Array.Empty<string>();

        public float GameplayPlayerHeight => _gameplayPlayerHeight;
        public float BlenderTinyfolkHeight => _blenderTinyfolkHeight;
        public float BatteryHeight => _batteryHeight;
        public float SodaCanHeight => _sodaCanHeight;
        public float CerealBoxHeight => _cerealBoxHeight;
        public float CloserHeight => _closerHeight;
        public bool FullShelfFitsGameCamera => _fullShelfFitsGameCamera;
        public int SourceMaterialCount => _sourceMaterialCount;
        public int RemappedMaterialCount => _remappedMaterialCount;
        public string[] UnmappedMaterialNames => _unmappedMaterialNames;

        public float TinyfolkToPlayerRatio => Ratio(_blenderTinyfolkHeight);
        public float BatteryToPlayerRatio => Ratio(_batteryHeight);
        public float SodaCanToPlayerRatio => Ratio(_sodaCanHeight);
        public float CerealBoxToPlayerRatio => Ratio(_cerealBoxHeight);
        public float CloserToPlayerRatio => Ratio(_closerHeight);

        public void Configure(
            float gameplayPlayerHeight,
            float blenderTinyfolkHeight,
            float batteryHeight,
            float sodaCanHeight,
            float cerealBoxHeight,
            float closerHeight,
            bool fullShelfFitsGameCamera,
            int sourceMaterialCount,
            int remappedMaterialCount,
            string[] unmappedMaterialNames)
        {
            _gameplayPlayerHeight = Mathf.Max(0.001f, gameplayPlayerHeight);
            _blenderTinyfolkHeight = Mathf.Max(0f, blenderTinyfolkHeight);
            _batteryHeight = Mathf.Max(0f, batteryHeight);
            _sodaCanHeight = Mathf.Max(0f, sodaCanHeight);
            _cerealBoxHeight = Mathf.Max(0f, cerealBoxHeight);
            _closerHeight = Mathf.Max(0f, closerHeight);
            _fullShelfFitsGameCamera = fullShelfFitsGameCamera;
            _sourceMaterialCount = Mathf.Max(0, sourceMaterialCount);
            _remappedMaterialCount = Mathf.Max(0, remappedMaterialCount);
            _unmappedMaterialNames = unmappedMaterialNames ?? System.Array.Empty<string>();
        }

        private float Ratio(float height)
        {
            return _gameplayPlayerHeight > 0f ? height / _gameplayPlayerHeight : 0f;
        }
    }
}
