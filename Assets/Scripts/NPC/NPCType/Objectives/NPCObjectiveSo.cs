using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    // destintation mode ENUM
    public enum DestinationMode
    {
        Wander,
        SpecificWaypoint,
        RandomWaypoint
    }

    // objective - ie what that npcs main goal is (for a car it may be a-b for an old bean it could be wander
    // for a different bean it may be jogging a-b
    [CreateAssetMenu(fileName = "NpcObjective", menuName = "Game/NPC/Objective")]
    public class NpcObjectiveSo : ScriptableObject
    {
        private const float DEFAULT_WANDER_RADIUS = 8.0f;
        private const float DEFAULT_SPEED_MULTIPLIER = 1.0f;

        [Header("Objective Mode")]
        [Tooltip("Controls how the NPC picks destinations: Wander picks nearby points, SpecificWaypoint moves to one position, and RandomWaypoint cycles through a list.")]
        [SerializeField] private DestinationMode _mode = DestinationMode.Wander;

        [Header("Movement Settings")]
        [Tooltip("Multiplies the NPC's movement speed while this objective is active. 1 = normal speed.")]
        [Min(0.0f)]
        [SerializeField] private float _speedMultiplier = DEFAULT_SPEED_MULTIPLIER;

        [Header("Wander Settings")]
        [Tooltip("Maximum distance (in meters) from the NPC's current position when picking a random wander spot. Used when Mode is Wander.")]
        [SerializeField] private float _wanderRadius = DEFAULT_WANDER_RADIUS;

        [Header("Waypoint Settings")]
        [Tooltip("Single target waypoint the NPC moves to and stops at. Used when Mode is SpecificWaypoint.")]
        [SerializeField] private WaypointSo _specificWaypoint;

        [Tooltip("List of waypoints the NPC chooses from at random after arriving. Used when Mode is RandomWaypoint.")]
        [SerializeField] private List<WaypointSo> _waypoints = new List<WaypointSo>();

        // tracks the last picked waypoint so random selection prefers a different one when possible
        private WaypointSo _lastWaypoint;

        // public getter for objective destination mode enum
        public DestinationMode Mode
        {
            get
            {
                return _mode;
            }
        }

        // public getter for speed multiplier
        public float SpeedMultiplier
        {
            get
            {
                return _speedMultiplier;
            }
        }

        // selects the desination based on the objective passing the players transform
        public void EnterObjective(Transform npcTransform, NPCMovementController movementController)
        {
            SelectNextDestination(npcTransform, movementController);
        }

        // objective handler
        public void TickObjective(Transform npcTransform, NPCMovementController movementController)
        {
            // if the objective is a set waypoint do nothing
            if (_mode == DestinationMode.SpecificWaypoint)
            {
                return;
            }

            // if the movement controller returns it has arrived at te desination we select the next desitination
            if (movementController.HasArrived)
            {
                Debug.Log($"[NpcObjectiveSo] Arrived, picking next destination. HasRuntimeTarget count check...");
                SelectNextDestination(npcTransform, movementController);
            }
        }

        // destintation selector resolves a new destinaton based on the objective type
        private void SelectNextDestination(Transform npcTransform, NPCMovementController movementController)
        {
            switch (_mode)
            {
                case DestinationMode.Wander:
                    Vector2 randomCircle = Random.insideUnitCircle * _wanderRadius;
                    Vector3 wanderTarget = npcTransform.position + new Vector3(randomCircle.x, 0.0f, randomCircle.y);
                    movementController.TryMoveTo(wanderTarget);
                    break;

                case DestinationMode.SpecificWaypoint:
                    // only move if the waypoint asset is assigned and bound to a scene marker
                    if (_specificWaypoint != null && _specificWaypoint.HasRuntimeTarget)
                    {
                        movementController.TryMoveTo(_specificWaypoint.Position);
                    }
                    break;

                case DestinationMode.RandomWaypoint:
                    WaypointSo chosenWaypoint = PickRandomValidWaypoint();
                    if (chosenWaypoint != null)
                    {
                        _lastWaypoint = chosenWaypoint;
                        bool moved = movementController.TryMoveTo(chosenWaypoint.Position);
                        Debug.Log($"[NpcObjectiveSo] Next waypoint: {chosenWaypoint.name} at {chosenWaypoint.Position} | TryMoveTo={moved}");
                    }
                    break;
            }
        }

        // TODO: This doesnt help if no fallback - consider a fallback swap to wander?

        // returns a random valid waypoint from the list, preferring one different from _lastWaypoint when possible
        private WaypointSo PickRandomValidWaypoint()
        {
            // make sure we have waypoints
            if (_waypoints == null || _waypoints.Count == 0)
            {
                return null;
            }

            // get the last valid waypoint if it cant find one
            WaypointSo fallbackMatch = null;
            int startIndex = Random.Range(0, _waypoints.Count);

            // get the list of waypoints
            for (int i = 0; i < _waypoints.Count; i++)
            {
                // make sure it has a target and action
                int index = (startIndex + i) % _waypoints.Count;
                WaypointSo candidate = _waypoints[index];
                if (candidate == null || !candidate.HasRuntimeTarget)
                {
                    continue;
                }

                // check against last waypoint to prevent repeats - prefer a new one
                if (candidate != _lastWaypoint)
                {
                    return candidate;
                }

                // keep looking for valid options
                if (fallbackMatch == null)
                {
                    fallbackMatch = candidate;
                }
            }

            // if cant find a valid waypoint just get the fallback to allow movement
            return fallbackMatch;
        }
    }
}