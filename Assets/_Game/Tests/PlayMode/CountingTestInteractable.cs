using AfterClosing.Gameplay.Interaction;

namespace AfterClosing.Tests.PlayMode
{
    public sealed class CountingTestInteractable : InteractableBehaviour
    {
        public int InteractionCount { get; private set; }

        public override bool CanInteract(InteractionContext context)
        {
            return isActiveAndEnabled;
        }

        public override InteractionPrompt GetPrompt(InteractionContext context)
        {
            return new InteractionPrompt("Test interaction");
        }

        public override void Interact(InteractionContext context)
        {
            InteractionCount++;
        }
    }
}
