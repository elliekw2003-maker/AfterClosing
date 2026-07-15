namespace AfterClosing.Gameplay.Classification
{
    public interface IClassificationTarget
    {
        AppliedClassification CurrentClassification { get; }

        bool CanApplyClassification(ClassificationDefinition definition);

        bool TryApplyClassification(ClassificationDefinition definition);

        bool ClearClassification();
    }
}
