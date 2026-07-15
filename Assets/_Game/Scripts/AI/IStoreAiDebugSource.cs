using UnityEngine;

namespace AfterClosing.AI
{
    /// <summary>
    /// Optional development-build diagnostics exposed by an AI component.
    /// Values are only read by <see cref="StoreAiDebugPanel"/> while its panel is visible.
    /// </summary>
    public interface IStoreAiDebugSource
    {
        string DebugDisplayName { get; }

        string DebugState { get; }

        Vector3 DebugPosition { get; }
    }
}
