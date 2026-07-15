using UnityEngine;

namespace AfterClosing.VillagePowerTarget
{
    /// <summary>
    /// Static scene marker that mirrors the actual VerticalSlice CharacterController dimensions.
    /// It is not a replacement player and intentionally has no movement or gameplay components.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillagePowerScaleReference : MonoBehaviour
    {
        [SerializeField] private VillagePowerTargetSettings settings;
        [SerializeField] private Renderer referenceRenderer;

        public VillagePowerTargetSettings Settings => settings;
        public Renderer ReferenceRenderer => referenceRenderer;

        public void Configure(VillagePowerTargetSettings targetSettings, Renderer renderer)
        {
            settings = targetSettings;
            referenceRenderer = renderer;
        }
    }
}
