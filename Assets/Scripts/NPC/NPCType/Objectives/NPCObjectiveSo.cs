using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// defines how an NPC selects movement destinations
    /// </summary>
    public enum ObjectiveMode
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

        [Header("Objective Mode")]
        [Tooltip("Controls how the NPC picks destinations: Wander picks nearby points, SpecificWaypoint moves to one position, and RandomWaypoint cycles through a list.")]
        [SerializeField] private ObjectiveMode _mode = ObjectiveMode.Wander;

        [Header("Wander Settings")]
        [Tooltip("Maximum distance (in meters) from the NPC's current position when picking a random wander spot. Used when Mode is Wander.")]
        [SerializeField] private float _wanderRadius = DEFAULT_WANDER_RADIUS;

        [Header("Waypoint Settings")]
        [Tooltip("Single target world position the NPC moves to and stops at. Used when Mode is SpecificWaypoint.")]
        [SerializeField] private Vector3 _specificWaypoint;

        [Tooltip("List of world positions the NPC chooses from at random after arriving. Used when Mode is RandomWaypoint.")]
        [SerializeField] private List<Vector3> _waypoints = new List<Vector3>();

        public ObjectiveMode Mode
        {
            get
            {
                return _mode;
            }
        }

        /// <summary>
        /// picks the initial destination when this objective starts
        /// </summary>
        /// <param name="npcTransform">transform of the active NPC</param>
        /// <param name="movementController">movement controller driving the NPC</param>
        public void EnterObjective(Transform npcTransform, NPCMovementController movementController)
        {
            SelectNextDestination(npcTransform, movementController);
        }

        /// <summary>
        /// updates destination logic each frame while this objective is active
        /// </summary>
        /// <param name="npcTransform">transform of the active NPC</param>
        /// <param name="movementController">movement controller driving the NPC</param>
        public void TickObjective(Transform npcTransform, NPCMovementController movementController)
        {
            if (_mode == ObjectiveMode.SpecificWaypoint)
            {
                return;
            }

            if (movementController.HasArrived)
            {
                SelectNextDestination(npcTransform, movementController);
            }
        }

        /// <summary>
        /// chooses a destination according to the configured objective mode and sends it to the movement controller
        /// </summary>
        /// <param name="npcTransform">transform of the active NPC</param>
        /// <param name="movementController">movement controller driving the NPC</param>
        private void SelectNextDestination(Transform npcTransform, NPCMovementController movementController)
        {
            switch (_mode)
            {
                case ObjectiveMode.Wander:
                    Vector2 randomCircle = Random.insideUnitCircle * _wanderRadius;
                    Vector3 wanderTarget = npcTransform.position + new Vector3(randomCircle.x, 0.0f, randomCircle.y);
                    movementController.TryMoveTo(wanderTarget);
                    break;

                case ObjectiveMode.SpecificWaypoint:
                    movementController.TryMoveTo(_specificWaypoint);
                    break;

                case ObjectiveMode.RandomWaypoint:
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