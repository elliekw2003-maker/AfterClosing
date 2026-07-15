namespace AfterClosing.Gameplay.Interaction
{
    public interface IInteractable
    {
        bool CanInteract(InteractionContext context);

        InteractionPrompt GetPrompt(InteractionContext context);

        void Interact(InteractionContext context);
    }
}
