using AfterClosing.Core.State;
using AfterClosing.Gameplay.Items;
using UnityEngine;

namespace AfterClosing.Gameplay.Vehicles
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MiniCart : MonoBehaviour
    {
        [SerializeField] private CarryableObject _cartCarryable;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private Transform _loadPose;
        [SerializeField] private Transform _unloadPoint;
        [SerializeField, Range(-1f, 1f)] private float _overturnedUpDotThreshold = 0.45f;
        [SerializeField, Min(0f)] private float _recoveryLift = 0.25f;

        private Vector3 _lastStablePosition;
        private float _lastStableYaw;
        private bool _hasStablePose;

        public CarryableObject CartCarryable => _cartCarryable;
        public Rigidbody Body => _body;
        public Transform LoadPose => _loadPose;
        public Transform UnloadPoint => _unloadPoint;
        public CarryableObject LoadedItem { get; private set; }
        public bool HasLoad => LoadedItem != null;
        public bool IsOverturned
        {
            get
            {
                Vector3 up = _body == null
                    ? transform.up
                    : _body.rotation * Vector3.up;
                return Vector3.Dot(up, Vector3.up) < _overturnedUpDotThreshold;
            }
        }

        private void Awake()
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody>();
            }

            CacheStablePose();
        }

        private void FixedUpdate()
        {
            if (!IsOverturned && _body != null &&
                _body.linearVelocity.sqrMagnitude < 1f)
            {
                CacheStablePose();
            }

            if (LoadedItem == null && _cartCarryable != null)
            {
                _cartCarryable.SetAdditionalVisualMass(0f);
            }
        }

        private void OnValidate()
        {
            _overturnedUpDotThreshold = Mathf.Clamp(
                _overturnedUpDotThreshold,
                -1f,
                1f);
            _recoveryLift = Mathf.Max(0f, _recoveryLift);
        }

        private void OnDrawGizmosSelected()
        {
            if (_loadPose != null)
            {
                Gizmos.color = HasLoad ? Color.green : Color.cyan;
                Gizmos.DrawWireCube(_loadPose.position, new Vector3(2f, 1.2f, 1.2f));
            }
            if (_unloadPoint != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(_unloadPoint.position, 0.25f);
            }
        }

        public void Configure(
            CarryableObject cartCarryable,
            Rigidbody body,
            Transform loadPose,
            Transform unloadPoint,
            float overturnedUpDotThreshold = 0.45f)
        {
            _cartCarryable = cartCarryable;
            _body = body;
            _loadPose = loadPose;
            _unloadPoint = unloadPoint;
            _overturnedUpDotThreshold = Mathf.Clamp(
                overturnedUpDotThreshold,
                -1f,
                1f);
            CacheStablePose();
        }

        public bool CanLoad(CarryableObject item)
        {
            return item != null &&
                LoadedItem == null &&
                item != _cartCarryable &&
                item.WorldItem != null &&
                !item.WorldItem.IsInstalled &&
                !item.IsAttached &&
                item.WorldItem.LifecycleState == ItemLifecycleState.Carried &&
                _loadPose != null;
        }

        public bool TryLoad(CarryableObject item)
        {
            if (!CanLoad(item))
            {
                return false;
            }

            Collider[] itemColliders = item.GetComponentsInChildren<Collider>(true);
            Collider[] cartColliders = GetComponentsInChildren<Collider>(true);
            if (!item.TryAttachTo(_loadPose, ItemLifecycleState.OnCart, name))
            {
                return false;
            }

            LoadedItem = item;
            SetCollisionIgnored(itemColliders, cartColliders, true);
            if (_cartCarryable != null)
            {
                _cartCarryable.SetAdditionalVisualMass(item.TotalVisualMass);
                _cartCarryable.RefreshCollisionGeometry();
            }

            return true;
        }

        public bool TryUnload()
        {
            if (LoadedItem == null || _unloadPoint == null)
            {
                return false;
            }

            CarryableObject item = LoadedItem;
            Collider[] itemColliders = item.GetComponentsInChildren<Collider>(true);
            Collider[] cartColliders = GetComponentsInChildren<Collider>(true);
            if (!item.TryDetachFrom(_unloadPoint.position, _unloadPoint.rotation))
            {
                return false;
            }

            SetCollisionIgnored(itemColliders, cartColliders, false);
            LoadedItem = null;
            if (_cartCarryable != null)
            {
                _cartCarryable.SetAdditionalVisualMass(0f);
                _cartCarryable.RefreshCollisionGeometry();
            }

            return true;
        }

        public bool RecoverUpright()
        {
            if (!IsOverturned || _body == null)
            {
                return false;
            }

            if (_cartCarryable != null)
            {
                _cartCarryable.ReleaseAllCarriers();
            }

            Vector3 position = _hasStablePose
                ? _lastStablePosition + Vector3.up * _recoveryLift
                : _body.position + Vector3.up * _recoveryLift;
            float yaw = _hasStablePose ? _lastStableYaw : transform.eulerAngles.y;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);

            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            // Rigidbody pose writes are applied by the next physics step. Keep the Transform
            // in sync immediately so interaction and stable-pose caching cannot observe the
            // overturned pose for one extra frame.
            transform.SetPositionAndRotation(position, rotation);
            _body.position = position;
            _body.rotation = rotation;
            _lastStablePosition = position;
            _lastStableYaw = yaw;
            _hasStablePose = true;
            return true;
        }

        private void CacheStablePose()
        {
            _lastStablePosition = transform.position;
            _lastStableYaw = transform.eulerAngles.y;
            _hasStablePose = true;
        }

        private static void SetCollisionIgnored(
            Collider[] first,
            Collider[] second,
            bool ignored)
        {
            for (int i = 0; i < first.Length; i++)
            {
                Collider firstCollider = first[i];
                if (firstCollider == null || firstCollider.isTrigger)
                {
                    continue;
                }

                for (int j = 0; j < second.Length; j++)
                {
                    Collider secondCollider = second[j];
                    if (secondCollider != null && !secondCollider.isTrigger &&
                        firstCollider != secondCollider)
                    {
                        Physics.IgnoreCollision(firstCollider, secondCollider, ignored);
                    }
                }
            }
        }
    }
}
