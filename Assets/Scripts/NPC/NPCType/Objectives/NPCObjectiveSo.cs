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
        private const float DEFAULT_IDLE_DURATION = 0.0f;

        [Header("Objective Mode")]
        [Tooltip("Controls how the NPC picks destinations: Wander picks nearby points, SpecificWaypoint moves to one position, RandomWaypoint picks randomly from a list, and SequentialWaypoint cycles through the list in order.")]
        [SerializeField] private DestinationMode _mode = DestinationMode.Wander;

        [Header("Movement Settings")]
        [Tooltip("Multiplies the NPC's movement speed while this objective is active. 1 = normal speed.")]
        [Min(0.0f)]
        [SerializeField] private float _speedMultiplier = DEFAULT_SPEED_MULTIPLIER;

        [Header("Idle Delay Settings")]
        [Tooltip("Minimum idle time (in seconds) spent waiting at a destination before moving to the next one. Set to 0 for no delay.")]
        [Min(0.0f)]
        [SerializeField] private float _minIdleDuration = DEFAULT_IDLE_DURATION;

        [Tooltip("Maximum idle time (in seconds) spent waiting at a destination before moving to the next one. Set equal to Min for a fixed delay or 0 for no delay.")]
        [Min(0.0f)]
        [SerializeField] private float _maxIdleDuration = DEFAULT_IDLE_DURATION;

        // objective-specific idle and movement animation clips
        [Header("Animation Settings")]
        [Tooltip("Animation clip assigned to the Idle slot when the NPC is not moving or has arrived.")]
        [SerializeField] private AnimationClip _idleAnimation;

        [Tooltip("Animation clip assigned to the Move slot when physically moving toward the objective.")]
        [SerializeField] private AnimationClip _moveAnimation;

        [Header("Wander Settings")]
        [Tooltip("Maximum distance (in meters) from the NPC's current position when picking a random wander spot. Used when Mode is Wander.")]
        [SerializeField] private float _wanderRadius = DEFAULT_WANDER_RADIUS;

        [Header("Waypoint Settings")]
        [Tooltip("Single target waypoint the NPC moves to and stops at. Used when Mode is SpecificWaypoint.")]
        [SerializeField] private WaypointSo _specificWaypoint;

        [Tooltip("List of waypoints the NPC chooses from at random or cycles through in order. Used when Mode is RandomWaypoint or SequentialWaypoint.")]
        [SerializeField] private List<WaypointSo> _waypoints = new List<WaypointSo>();

        // public getter for objective destination mode enum
        public DestinationMode Mode => _mode;

        // public getter for speed multiplier
        public float SpeedMultiplier => _speedMultiplier;

        // public getter for minimum idle delay between destinations
        public float MinIdleDuration => _minIdleDuration;

        // public getter for maximum idle delay between destinations
        public float MaxIdleDuration => _maxIdleDuration;

        // public getter for idle animation slot clip
        public AnimationClip IdleAnimation => _idleAnimation;

        // public getter for movement animation slot clip
        public AnimationClip MoveAnimation => _moveAnimation;

        // selects the desination based on the objective passing the players transform and per-NPC waypoint state
        public void EnterObjective(
            Transform npcTransform,
            NPCMovementController movementController,
            ref WaypointSo lastWaypoint,
            ref int currentWaypointIndex,
            ref float idleTimerRemaining,
            ref bool isWaitingAtDestination)
        {
            if (movementController != null)
            {
                movementController.ResetAnimationState();
            }

            lastWaypoint = null;
            currentWaypointIndex = 0;
            idleTimerRemaining = 0.0f;
            isWaitingAtDestination = false;

            bool startedMoving = SelectNextDestination(npcTransform, movementController, ref lastWaypoint, ref currentWaypointIndex);
            ApplyObjectiveAnimation(movementController, isWaitingAtDestination, startedMoving);
        }

        // objective handler
        public void TickObjective(
            Transform npcTransform,
            NPCMovementController movementController,
            ref WaypointSo lastWaypoint,
            ref int currentWaypointIndex,
            ref float idleTimerRemaining,
            ref bool isWaitingAtDestination)
        {
            bool startedMovingThisTick = false;

            // if the objective is a set waypoint do nothing
            if (_mode == DestinationMode.SpecificWaypoint)
            {
                ApplyObjectiveAnimation(movementController, isWaitingAtDestination, false);
                return;
            }

            if (movementController != null)
            {
                // if the movement controller returns it has arrived at te desination we wait or select the next desitination
                if (movementController.HasArrived)
                {
                    if (!isWaitingAtDestination)
                    {
                        float rolledDelay = RollIdleDuration();
                        if (rolledDelay > 0.0f)
                        {
                            isWaitingAtDestination = true;
                            idleTimerRemaining = rolledDelay;
                            movementController.Stop();
                        }
                        else
                        {
                            startedMovingThisTick = SelectNextDestination(npcTransform, movementController, ref lastWaypoint, ref currentWaypointIndex);
                        }
                    }
                    else
                    {
                        idleTimerRemaining -= Time.deltaTime;
                        if (idleTimerRemaining <= 0.0f)
                        {
                            idleTimerRemaining = 0.0f;
                            isWaitingAtDestination = false;
                            startedMovingThisTick = SelectNextDestination(npcTransform, movementController, ref lastWaypoint, ref currentWaypointIndex);
                        }
                    }
                }
                else
                {
                    isWaitingAtDestination = false;
                    idleTimerRemaining = 0.0f;
                }
            }

            ApplyObjectiveAnimation(movementController, isWaitingAtDestination, startedMovingThisTick);
        }

        // returns a wait duration clamped cleanly from the configured min and max bounds
        private float RollIdleDuration()
        {
            float minDelay = Mathf.Max(0.0f, _minIdleDuration);
            float maxDelay = Mathf.Max(minDelay, _maxIdleDuration);
            return maxDelay <= 0.0f ? 0.0f : Random.Range(minDelay, maxDelay);
        }

        // routes by idle vs move slot rather than clip name
        private void ApplyObjectiveAnimation(NPCMovementController movementController, bool isWaitingAtDestination, bool forcedMoving)
        {
            if (movementController == null)
            {
                return;
            }

            bool isMoving = forcedMoving || (!isWaitingAtDestination && !movementController.HasArrived);
            movementController.SetMovementState(isMoving, _idleAnimation, _moveAnimation);
        }

        // destintation selector resolves a new destinaton based on the objective type
        private bool SelectNextDestination(
            Transform npcTransform,
            NPCMovementController movementController,
            ref WaypointSo lastWaypoint,
            ref int currentWaypointIndex)
        {
            if (movementController == null)
            {
                return false;
            }

            bool startedMoving = false;

            switch (_mode)
            {
                case DestinationMode.Wander:
                    Vector2 randomCircle = Random.insideUnitCircle * _wanderRadius;
                    Vector3 wanderTarget = npcTransform.position + new Vector3(randomCircle.x, 0.0f, randomCircle.y);
                    startedMoving = movementController.TryMoveTo(wanderTarget);
                    break;

                case DestinationMode.SpecificWaypoint:
                    // only move if the waypoint asset is assigned and bound to a scene marker
                    if (_specificWaypoint != null && _specificWaypoint.HasRuntimeTarget)
                    {
                        startedMoving = TryMoveToWaypoint(movementController, _specificWaypoint, ref lastWaypoint);
                    }
                    break;

                case DestinationMode.RandomWaypoint:
                    startedMoving = TryMoveToWaypoint(movementController, PickRandomValidWaypoint(lastWaypoint), ref lastWaypoint);
                    break;

                case DestinationMode.SequentialWaypoint:
                    startedMoving = TryMoveToWaypoint(movementController, PickNextSequentialWaypoint(ref currentWaypointIndex), ref lastWaypoint);
                    break;
            }

            // switch to Move immediately when a new destination starts so animation doesnt lag behind movement
            if (startedMoving)
            {
                movementController.SetMovementState(true, _idleAnimation, _moveAnimation);
            }

            return startedMoving;
        }

        // updates lastWaypoint and moves toward a valid waypoint if present
        private static bool TryMoveToWaypoint(NPCMovementController movementController, WaypointSo waypoint, ref WaypointSo lastWaypoint)
        {
            if (waypoint == null || !waypoint.HasRuntimeTarget)
            {
                return false;
            }

            lastWaypoint = waypoint;
            return movementController.TryMoveTo(waypoint.Position);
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