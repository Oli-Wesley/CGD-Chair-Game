using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    // destintation mode ENUM
    public enum DestinationMode
    {
        Wander,
        SpecificWaypoint,
        RandomWaypoint,
        SequentialWaypoint
    }

    // objective - ie what that npcs main goal is (for a car it may be a-b for an old bean it could be wander
    // for a different bean it may be jogging a-b
    [CreateAssetMenu(fileName = "NpcObjective", menuName = "Game/NPC/Objective")]
    public class NpcObjectiveSo : ScriptableObject
    {
        private const float DEFAULT_WANDER_RADIUS = 8.0f;
        private const float DEFAULT_SPEED_MULTIPLIER = 1.0f;

        [Header("Objective Mode")]
        [Tooltip("Controls how the NPC picks destinations: Wander picks nearby points, SpecificWaypoint moves to one position, RandomWaypoint picks randomly from a list, and SequentialWaypoint cycles through the list in order.")]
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

        [Tooltip("List of waypoints the NPC chooses from at random or cycles through in order. Used when Mode is RandomWaypoint or SequentialWaypoint.")]
        [SerializeField] private List<WaypointSo> _waypoints = new List<WaypointSo>();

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

        // selects the desination based on the objective passing the players transform and per-NPC waypoint state
        public void EnterObjective(
            Transform npcTransform,
            NPCMovementController movementController,
            ref WaypointSo lastWaypoint,
            ref int currentWaypointIndex)
        {
            lastWaypoint = null;
            currentWaypointIndex = 0;
            SelectNextDestination(npcTransform, movementController, ref lastWaypoint, ref currentWaypointIndex);
        }

        // objective handler
        public void TickObjective(
            Transform npcTransform,
            NPCMovementController movementController,
            ref WaypointSo lastWaypoint,
            ref int currentWaypointIndex)
        {
            // if the objective is a set waypoint do nothing
            if (_mode == DestinationMode.SpecificWaypoint)
            {
                return;
            }

            // if the movement controller returns it has arrived at te desination we select the next desitination
            if (movementController.HasArrived)
            {
                SelectNextDestination(npcTransform, movementController, ref lastWaypoint, ref currentWaypointIndex);
            }
        }

        // destintation selector resolves a new destinaton based on the objective type
        private void SelectNextDestination(
            Transform npcTransform,
            NPCMovementController movementController,
            ref WaypointSo lastWaypoint,
            ref int currentWaypointIndex)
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
                        lastWaypoint = _specificWaypoint;
                        movementController.TryMoveTo(_specificWaypoint.Position);
                    }
                    break;

                case DestinationMode.RandomWaypoint:
                    WaypointSo chosenWaypoint = PickRandomValidWaypoint(lastWaypoint);
                    if (chosenWaypoint != null)
                    {
                        lastWaypoint = chosenWaypoint;
                        movementController.TryMoveTo(chosenWaypoint.Position);
                    }
                    break;

                case DestinationMode.SequentialWaypoint:
                    WaypointSo nextWaypoint = PickNextSequentialWaypoint(ref currentWaypointIndex);
                    if (nextWaypoint != null)
                    {
                        lastWaypoint = nextWaypoint;
                        movementController.TryMoveTo(nextWaypoint.Position);
                    }
                    break;
            }
        }

        // returns the next valid waypoint in list order and advances the brain index for the next call
        private WaypointSo PickNextSequentialWaypoint(ref int currentWaypointIndex)
        {
            // make sure we have waypoints
            if (_waypoints == null || _waypoints.Count == 0)
            {
                return null;
            }

            // step through the list in order starting from currentWaypointIndex
            for (int i = 0; i < _waypoints.Count; i++)
            {
                int index = (currentWaypointIndex + i) % _waypoints.Count;
                WaypointSo candidate = _waypoints[index];
                if (candidate == null || !candidate.HasRuntimeTarget)
                {
                    continue;
                }

                // advance index to the slot after this valid waypoint
                currentWaypointIndex = (index + 1) % _waypoints.Count;
                return candidate;
            }

            return null;
        }

        // returns a random valid waypoint from the list, preferring one different from lastWaypoint when possible
        private WaypointSo PickRandomValidWaypoint(WaypointSo lastWaypoint)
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
                if (candidate != lastWaypoint)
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