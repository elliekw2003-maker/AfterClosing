using System;
using UnityEngine;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    public sealed class StoreAiDebugPanel : MonoBehaviour
    {
        [SerializeField] private bool _visible = true;
        [SerializeField] private Rect _windowRect = new Rect(12f, 370f, 340f, 220f);
        [SerializeField] private MonoBehaviour[] _sources = Array.Empty<MonoBehaviour>();

        public bool IsVisible => _visible;

        public void Configure(MonoBehaviour[] sources, bool visible = true)
        {
            _sources = sources ?? Array.Empty<MonoBehaviour>();
            _visible = visible;
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!_visible)
            {
                return;
            }

            _windowRect = GUILayout.Window(
                GetInstanceID(),
                _windowRect,
                DrawWindow,
                "After Closing / Store AI");
        }

        private void DrawWindow(int _)
        {
            int displayed = 0;
            for (int i = 0; i < _sources.Length; i++)
            {
                MonoBehaviour source = _sources[i];
                if (source == null)
                {
                    continue;
                }

                bool hasAgent = source is IStoreAiAgent;
                bool hasDebug = source is IStoreAiDebugSource;
                if (!hasAgent && !hasDebug)
                {
                    continue;
                }

                displayed++;
                IStoreAiAgent agent = source as IStoreAiAgent;
                IStoreAiDebugSource debug = source as IStoreAiDebugSource;
                string displayName = debug == null
                    ? source.name
                    : debug.DebugDisplayName;
                string state = debug == null
                    ? agent != null && agent.IsStoreAiActive ? "Active" : "Dormant"
                    : debug.DebugState;
                Vector3 position = debug == null
                    ? source.transform.position
                    : debug.DebugPosition;

                GUILayout.Label(
                    $"{displayName}: {state} @ " +
                    $"({position.x:0.0}, {position.y:0.0}, {position.z:0.0})");
            }

            if (displayed == 0)
            {
                GUILayout.Label("No registered AI debug sources.");
            }

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, 22f));
        }
#endif
    }
}
