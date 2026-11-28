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
        private const float NAV_MESH_MAX_DISTANCE = 2.0f;

        private NavMeshAgent _agent;

        /// <summary>
        /// gets whether the agent has reached its current destination and come to a stop
        /// </summary>
        public bool HasArrived =>
            _agent != null
            && _agent.isOnNavMesh
            && !_agent.pathPending
            && _agent.remainingDistance <= _agent.stoppingDistance + ARRIVAL_BUFFER
            && (!_agent.hasPath || _agent.velocity.sqrMagnitude <= 0.01f);

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        /// <summary>
        /// applies base physical limits, mood speed multiplier, and additional mood NavMesh areas to the NavMeshAgent
        /// </summary>
        public void ApplyMovementLimits(NpcPhysicalLimitsSo limits, float speedMultiplier = 1f, int additionalAreaMask = 0)
        {
            if (_agent == null || limits == null)
            {
                return;
            }

            _agent.speed = Mathf.Max(0f, limits.MovementSpeed * speedMultiplier);
            _agent.acceleration = Mathf.Max(0f, limits.Acceleration);
            _agent.angularSpeed = Mathf.Max(0f, limits.AngularSpeed);
            _agent.stoppingDistance = Mathf.Max(0f, limits.StoppingDistance);
            _agent.areaMask = limits.AllowedAreaMask | additionalAreaMask;
        }

        /// <summary>
        /// samples the nearest valid NavMesh point and commands the agent to move there
        /// </summary>
        public bool TryMoveTo(Vector3 targetPosition)
        {
            if (_agent == null || !_agent.isOnNavMesh)
            {
                return false;
            }

            if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, NAV_MESH_MAX_DISTANCE, _agent.areaMask))
            {
                return false;
            }

            _agent.isStopped = false;
            return _agent.SetDestination(hit.position);
        }

        /// <summary>
        /// immediately halts agent movement and clears the active path
        /// </summary>
        public void Stop()
        {
            if (_agent == null || !_agent.isOnNavMesh)
            {
                return;
            }

            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }
}