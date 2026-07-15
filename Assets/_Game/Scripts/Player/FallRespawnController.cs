using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class FallRespawnController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerSpawnPoint _spawnPoint;
        [SerializeField] private float _minimumWorldHeight = -5f;

        private void Update()
        {
            if (_motor != null &&
                _spawnPoint != null &&
                _motor.transform.position.y < _minimumWorldHeight)
            {
                _motor.Teleport(_spawnPoint.Position, _spawnPoint.Rotation);
            }
        }

        public void Configure(
            PlayerMotor motor,
            PlayerSpawnPoint spawnPoint,
            float minimumWorldHeight = -5f)
        {
            _motor = motor;
            _spawnPoint = spawnPoint;
            _minimumWorldHeight = minimumWorldHeight;
        }
    }
}
