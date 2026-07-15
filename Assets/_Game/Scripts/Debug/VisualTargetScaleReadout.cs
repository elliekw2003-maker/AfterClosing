using UnityEngine;

namespace AfterClosing.Gameplay.Debugging
{
    [DisallowMultipleComponent]
    public sealed class VisualTargetScaleReadout : MonoBehaviour
    {
        [SerializeField] private VisualTargetSmokeTestData _data;
        [SerializeField] private bool _showOverlay = true;

        public void Configure(VisualTargetSmokeTestData data)
        {
            _data = data;
        }

        private void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_showOverlay || _data == null)
            {
                return;
            }

            const float width = 360f;
            GUILayout.BeginArea(new Rect(16f, 16f, width, 250f), GUI.skin.box);
            GUILayout.Label("VISUAL TARGET SMOKE TEST");
            GUILayout.Label("[1] Open lighting    [2] Closed lighting");
            GUILayout.Space(6f);
            DrawRatio("Blender Tinyfolk", _data.TinyfolkToPlayerRatio, 1f);
            DrawRatio("9V Battery", _data.BatteryToPlayerRatio, 1.2f);
            DrawRatio("Soda Can", _data.SodaCanToPlayerRatio, 2.5f);
            DrawRatio("Cereal Box", _data.CerealBoxToPlayerRatio, 5f);
            DrawRatio("Closer", _data.CloserToPlayerRatio, 6f);
            GUILayout.Space(4f);
            GUILayout.Label(
                _data.FullShelfFitsGameCamera
                    ? "Camera framing: WARNING - full shelf fits"
                    : "Camera framing: PASS - full shelf does not fit");
            GUILayout.Label(
                $"Material remaps: {_data.RemappedMaterialCount}/{_data.SourceMaterialCount}");
            GUILayout.EndArea();
#endif
        }

        private static void DrawRatio(string label, float actual, float target)
        {
            GUILayout.Label($"{label}: {actual:0.00}x  (target {target:0.00}x)");
        }
    }
}
