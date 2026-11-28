using UnityEngine;
using UnityEngine.AI;

namespace Game.NpcNavigation
{
    /// <summary>
    /// apply physical limits mood speed modifiers and destination movement to NavmeshAgent
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCMovementController : MonoBehaviour
    {
        private const float ARRIVAL_BUFFER = 0.05f;
        private const float MIN_STOPPED_SPEED = 0.01f;
        private const float NAV_MESH_MAX_DISTANCE = 2.0f;
        private const float MINIMUM_MOVEMENT_VALUE = 0.0f;
        private const float DEFAULT_SPEED_MULTIPLIER = 1.0f;
        private const int DEFAULT_ADDITIONAL_AREA_MASK = 0;

        /// <summary>
        /// gets whether the agent has reached its current destination and come to a stop
        /// </summary>
        public bool HasArrived
        {
            get
            {
                if (_navMeshAgent == null || !_navMeshAgent.isOnNavMesh || _navMeshAgent.pathPending)
                {
                    return false;
                }

                float arrivalThreshold = _navMeshAgent.stoppingDistance + ARRIVAL_BUFFER;
                if (_navMeshAgent.remainingDistance > arrivalThreshold)
                {
                    return false;
                }

                return !_navMeshAgent.hasPath || _navMeshAgent.velocity.sqrMagnitude <= MIN_STOPPED_SPEED;
            }
        }

        private NavMeshAgent _navMeshAgent;

        private void Awake()
        {
            _navMeshAgent = GetComponent<NavMeshAgent>();
        }

        /// <summary>
        /// applies base physical limits, mood speed multiplier, and additional mood NavMesh areas to the NavMeshAgent
        /// </summary>
        /// <param name="limits">base physical movement limits for the NPC</param>
        /// <param name="speedMultiplier">speed multiplier applied by the current mood</param>
        /// <param name="additionalAreaMask">extra NavMesh area bitmask granted by the current mood</param>
        public void ApplyMovementLimits(
            NpcPhysicalLimitsSo limits,
            float speedMultiplier = DEFAULT_SPEED_MULTIPLIER,
            int additionalAreaMask = DEFAULT_ADDITIONAL_AREA_MASK)
        {
            if (_navMeshAgent == null || limits == null)
            {
                return;
            }

            float scaledSpeed = limits.MovementSpeed * speedMultiplier;
            _navMeshAgent.speed = Mathf.Max(MINIMUM_MOVEMENT_VALUE, scaledSpeed);
            _navMeshAgent.acceleration = Mathf.Max(MINIMUM_MOVEMENT_VALUE, limits.Acceleration);
            _navMeshAgent.angularSpeed = Mathf.Max(MINIMUM_MOVEMENT_VALUE, limits.AngularSpeed);
            _navMeshAgent.stoppingDistance = Mathf.Max(MINIMUM_MOVEMENT_VALUE, limits.StoppingDistance);
            _navMeshAgent.areaMask = limits.AllowedAreaMask | additionalAreaMask;
        }

        /// <summary>
        /// samples the nearest valid NavMesh point and commands the agent to move there
        /// </summary>
        /// <param name="targetPosition">requested world-space destination</param>
        /// <returns>true if a valid NavMesh path destination was set; otherwise false</returns>
        public bool TryMoveTo(Vector3 targetPosition)
        {
            if (_navMeshAgent == null || !_navMeshAgent.isOnNavMesh)
            {
                return false;
            }

            if (NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, NAV_MESH_MAX_DISTANCE, _navMeshAgent.areaMask))
            {
                _navMeshAgent.isStopped = false;
                return _navMeshAgent.SetDestination(hit.position);
            }

            return false;
        }

        /// <summary>
        /// immediately halts agent movement and clears the active path
        /// </summary>
        public void Stop()
        {
            if (_navMeshAgent == null || !_navMeshAgent.isOnNavMesh)
            {
                return;
            }

            _navMeshAgent.isStopped = true;
            _navMeshAgent.ResetPath();
        }
    }
}