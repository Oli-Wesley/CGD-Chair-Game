using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.NpcNavigation
{
    // takes instruction from the brain and applys the limits of mood/physical etc
    // to control the "move to" on navemesh
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCMovementController : MonoBehaviour
    {
        private const float ARRIVAL_BUFFER = 0.05f;
        private const float NAV_MESH_MAX_DISTANCE = 2.0f;
        private const string IDLE_STATE_NAME = "Idle";
        private const string MOVE_STATE_NAME = "Move";

        [SerializeField] private Animator _animator;
        [SerializeField] private AnimationClip _baseIdleClip;
        [SerializeField] private AnimationClip _baseMoveClip;

        private NavMeshAgent _agent;
        private AnimatorOverrideController _overrideController;
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> _clipOverrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        private bool? _lastIsMoving;
        private float _moveAnimationSpeed = 1f;

        // public variable establishes whether the agent has reached its current destination and come to a stop
        public bool HasArrived =>
            _agent != null
            && _agent.isOnNavMesh
            && !_agent.pathPending
            && _agent.remainingDistance <= _agent.stoppingDistance + ARRIVAL_BUFFER
            && (!_agent.hasPath || _agent.velocity.sqrMagnitude <= 0.01f);

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _overrideController = _animator.runtimeAnimatorController as AnimatorOverrideController ?? new AnimatorOverrideController(_animator.runtimeAnimatorController);
                _animator.runtimeAnimatorController = _overrideController;
            }
        }

        // applies base physical limits mood speed multiplier and additional mood NavMesh areas to the NavMeshAgent
        public void ApplyMovementLimits(NpcPhysicalLimitsSo limits, float speedMultiplier = 1f, int additionalAreaMask = 0)
        {
            _moveAnimationSpeed = Mathf.Max(0.01f, speedMultiplier);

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

        // samples the nearest valid NavMesh point and commands the agent to move there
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

        // immediately halts agent movement and clears the active path
        public void Stop()
        {
            if (_agent == null || !_agent.isOnNavMesh)
            {
                return;
            }

            _agent.velocity = Vector3.zero;
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        // clears cached state so a new objective can re-apply its clips and state
        public void ResetAnimationState()
        {
            _lastIsMoving = null;
            if (_animator != null)
            {
                _animator.speed = 1f;
            }
        }

        // applies the objective idle/move clips to the slots and switches between Idle and Move states
        public void SetMovementState(bool isMoving, AnimationClip idleClip, AnimationClip moveClip)
        {
            if (_animator == null)
            {
                return;
            }

            if (!isMoving)
            {
                Stop();
            }

            ApplyObjectiveClips(idleClip, moveClip);

            AnimationClip activeClip = isMoving ? moveClip : idleClip;
            if (activeClip == null)
            {
                return;
            }

            _animator.speed = isMoving ? _moveAnimationSpeed : 1f;

            if (_lastIsMoving == isMoving)
            {
                return;
            }

            _lastIsMoving = isMoving;
            _animator.Play(isMoving ? MOVE_STATE_NAME : IDLE_STATE_NAME, 0, 0f);
        }

        // swaps the base controller clip slots with the active objective idle and move clips
        private void ApplyObjectiveClips(AnimationClip idleClip, AnimationClip moveClip)
        {
            if (_overrideController == null)
            {
                return;
            }

            _overrideController.GetOverrides(_clipOverrides);
            if (_clipOverrides.Count == 0)
            {
                return;
            }

            bool changed = false;

            for (int i = 0; i < _clipOverrides.Count; i++)
            {
                AnimationClip originalClip = _clipOverrides[i].Key;
                if (originalClip == null)
                {
                    continue;
                }

                changed |= TryUpdateOverrideSlot(i, originalClip, _baseIdleClip, idleClip);
                changed |= TryUpdateOverrideSlot(i, originalClip, _baseMoveClip, moveClip);
            }

            if (changed)
            {
                _overrideController.ApplyOverrides(_clipOverrides);
            }
        }

        private bool TryUpdateOverrideSlot(int index, AnimationClip originalClip, AnimationClip baseClip, AnimationClip replacementClip)
        {
            if (baseClip == null || replacementClip == null || originalClip != baseClip || _clipOverrides[index].Value == replacementClip)
            {
                return false;
            }

            _clipOverrides[index] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, replacementClip);
            return true;
        }
    }
}