using UnityEngine;
using UnityEngine.AI;

namespace AfterClosing.AI
{
    internal static class AiNavigationUtility
    {
        private const float DirectionEpsilon = 0.0001f;

        public static bool IsReady(NavMeshAgent agent)
        {
            return agent != null && agent.enabled && agent.isOnNavMesh;
        }

        public static void Stop(NavMeshAgent agent)
        {
            if (!IsReady(agent))
            {
                return;
            }

            agent.isStopped = true;
            agent.ResetPath();
        }

        public static void MoveTowards(
            Transform actor,
            NavMeshAgent agent,
            Vector3 destination,
            float speed,
            float deltaTime,
            bool allowFallbackMovement)
        {
            if (actor == null)
            {
                return;
            }

            float sanitizedSpeed = Mathf.Max(0f, speed);
            if (IsReady(agent))
            {
                agent.speed = sanitizedSpeed;
                agent.isStopped = false;
                agent.SetDestination(destination);
                return;
            }

            if (!allowFallbackMovement || sanitizedSpeed <= 0f || deltaTime <= 0f)
            {
                return;
            }

            Vector3 previous = actor.position;
            actor.position = Vector3.MoveTowards(
                previous,
                destination,
                sanitizedSpeed * deltaTime);
            Vector3 planarDirection = actor.position - previous;
            planarDirection.y = 0f;
            if (planarDirection.sqrMagnitude > DirectionEpsilon)
            {
                actor.rotation = Quaternion.LookRotation(planarDirection.normalized, Vector3.up);
            }
        }

        public static bool HasReached(
            Transform actor,
            NavMeshAgent agent,
            Vector3 destination,
            float tolerance)
        {
            if (actor == null)
            {
                return false;
            }

            float requiredDistance = Mathf.Max(0.05f, tolerance);
            if (IsReady(agent) && agent.pathPending)
            {
                return false;
            }

            Vector3 delta = destination - actor.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= requiredDistance * requiredDistance;
        }

        public static bool HasInvalidPath(NavMeshAgent agent)
        {
            if (!IsReady(agent) || agent.pathPending)
            {
                return false;
            }

            return agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                agent.pathStatus == NavMeshPathStatus.PathPartial;
        }
    }
}
