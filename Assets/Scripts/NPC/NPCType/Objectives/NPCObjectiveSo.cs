using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// defines how an NPC selects movement destinations
    /// </summary>
    public enum DestinationMode
    {
        Wander,
        SpecificWaypoint,
        RandomWaypoint
    }

    /// <summary>
    /// reusable objective asset that selects movement targets based on its configured mode
    /// </summary>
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
        [Tooltip("Single target world position the NPC moves to and stops at. Used when Mode is SpecificWaypoint.")]
        [SerializeField] private Vector3 _specificWaypoint;

        [Tooltip("List of world positions the NPC chooses from at random after arriving. Used when Mode is RandomWaypoint.")]
        [SerializeField] private List<Vector3> _waypoints = new List<Vector3>();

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
                    movementController.TryMoveTo(_specificWaypoint);
                    break;

                case DestinationMode.RandomWaypoint:
                    if (_waypoints.Count == 0)
                    {
                        return;
                    }

                    int randomIndex = Random.Range(0, _waypoints.Count);
                    movementController.TryMoveTo(_waypoints[randomIndex]);
                    break;
            }
        }
    }
}