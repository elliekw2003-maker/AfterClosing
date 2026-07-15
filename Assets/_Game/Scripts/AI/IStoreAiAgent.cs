namespace AfterClosing.AI
{
    /// <summary>
    /// Runtime contract used by store phase orchestration without disabling the
    /// agent GameObject. Implementations should stop navigation, perception and
    /// task processing when inactive while remaining available for state replay.
    /// </summary>
    public interface IStoreAiAgent
    {
        bool IsStoreAiActive { get; }

        void SetStoreAiActive(bool isActive);
    }
}
