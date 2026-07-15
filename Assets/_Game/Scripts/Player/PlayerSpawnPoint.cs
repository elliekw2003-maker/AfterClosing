using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerSpawnPoint : MonoBehaviour
    {
        public Vector3 Position => transform.position;

        public Quaternion Rotation => transform.rotation;
    }
}
