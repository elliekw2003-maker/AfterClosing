using System;
using UnityEngine;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    public sealed class PatrolRoute : MonoBehaviour
    {
        [SerializeField] private Transform[] _waypoints = Array.Empty<Transform>();
        [SerializeField] private bool _loop = true;

        public int Count => _waypoints?.Length ?? 0;

        public bool Loop => _loop;

        public void Configure(Transform[] waypoints, bool loop)
        {
            _waypoints = waypoints == null
                ? Array.Empty<Transform>()
                : (Transform[])waypoints.Clone();
            _loop = loop;
        }

        public bool TryGetWaypoint(int index, out Transform waypoint)
        {
            if (_waypoints == null || index < 0 || index >= _waypoints.Length)
            {
                waypoint = null;
                return false;
            }

            waypoint = _waypoints[index];
            return waypoint != null;
        }

        public int GetNextIndex(int currentIndex)
        {
            int count = Count;
            if (count <= 0)
            {
                return -1;
            }

            int normalized = Mathf.Clamp(currentIndex, -1, count - 1);
            int next = normalized + 1;
            if (next < count)
            {
                return next;
            }

            return _loop ? 0 : count - 1;
        }

        public int GetClosestWaypointIndex(Vector3 position)
        {
            int closestIndex = -1;
            float closestSquareDistance = float.PositiveInfinity;
            for (int i = 0; i < Count; i++)
            {
                Transform waypoint = _waypoints[i];
                if (waypoint == null)
                {
                    continue;
                }

                float squareDistance = (waypoint.position - position).sqrMagnitude;
                if (squareDistance >= closestSquareDistance)
                {
                    continue;
                }

                closestIndex = i;
                closestSquareDistance = squareDistance;
            }

            return closestIndex;
        }
    }
}
