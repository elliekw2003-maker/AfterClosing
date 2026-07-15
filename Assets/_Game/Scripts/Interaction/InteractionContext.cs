using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    public readonly struct InteractionContext
    {
        public InteractionContext(GameObject actor, PlayerInteractor interactor)
        {
            Actor = actor;
            Interactor = interactor;
        }

        public GameObject Actor { get; }

        public PlayerInteractor Interactor { get; }
    }
}
