using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// coordinates NPC limits mood priority and timers active objectives and movement
    /// </summary>
    [RequireComponent(typeof(NPCMovementController))]
    public class NPCBrain : MonoBehaviour
    {
        [Header("Archetype & Moods")]
        [SerializeField] private NpcType _archetype = NpcType.Bean;
        [SerializeField] private NpcTypeSo _npcType;
        [SerializeField] private CoreMood _defaultMood = CoreMood.Neutral;

        [Header("Objectives")]
        [SerializeField] private NpcObjectiveSo _defaultObjective;

        private NPCMovementController _movementController;
        private NpcMoodSo _activeMood;
        private NpcObjectiveSo _activeObjective;
        private float _moodTimer;

        public NpcType Archetype => _archetype;
        public NpcMoodSo ActiveMood => _activeMood;
        public NpcObjectiveSo ActiveObjective => _activeObjective;

        private void Awake()
        {
            _movementController = GetComponent<NPCMovementController>();
        }

        private void Start()
        {
            ResetToDefaultMood();
        }

        private void Update()
        {
            if (_moodTimer > 0f)
            {
                _moodTimer -= Time.deltaTime;
                if (_moodTimer <= 0f)
                {
                    ResetToDefaultMood();
                }
            }

            if (_activeObjective != null)
            {
                _activeObjective.TickObjective(transform, _movementController);
            }
        }

        /// <summary>
        /// requests a mood change by core mood category respecting mood priority unless forced
        /// </summary>
        public bool TrySetMood(CoreMood targetMood, bool force = false)
        {
            return _npcType != null && TrySetMood(_npcType.GetMood(targetMood), force);
        }

        /// <summary>
        /// requests a mood change directly using a mood asset respecting mood priority unless forced
        /// </summary>
        public bool TrySetMood(NpcMoodSo candidate, bool force = false)
        {
            if (candidate == null)
            {
                return false;
            }

            if (!force && _activeMood != null && _moodTimer > 0f && candidate.Priority < _activeMood.Priority)
            {
                return false;
            }

            ApplyMoodAsset(candidate);
            return true;
        }

        /// <summary>
        /// reverts immediately back to the NPC configured default mood
        /// </summary>
        public void ResetToDefaultMood()
        {
            NpcMoodSo defaultAsset = _npcType != null ? _npcType.GetMood(_defaultMood) : null;
            if (defaultAsset != null)
            {
                ApplyMoodAsset(defaultAsset);
                return;
            }

            _activeMood = null;
            _moodTimer = 0f;
            ApplyMovementAndObjective(1f, 0, _defaultObjective, forceEnterObjective: true);
        }

        private void ApplyMoodAsset(NpcMoodSo mood)
        {
            _activeMood = mood;
            _moodTimer = mood.CoreMood == _defaultMood ? 0f : Mathf.Max(0f, mood.Duration);

            NpcObjectiveSo nextObjective = mood.LinkedObjective != null ? mood.LinkedObjective : _defaultObjective;
            ApplyMovementAndObjective(mood.SpeedMultiplier, mood.AdditionalAreaMask, nextObjective, forceEnterObjective: true);
        }

        private void ApplyMovementAndObjective(float speedMultiplier, int extraAreas, NpcObjectiveSo targetObjective, bool forceEnterObjective)
        {
            if (_npcType != null && _npcType.DefaultPhysicalLimits != null)
            {
                _movementController.ApplyMovementLimits(_npcType.DefaultPhysicalLimits, speedMultiplier, extraAreas);
            }

            bool changed = _activeObjective != targetObjective;
            _activeObjective = targetObjective;

            if (_activeObjective != null && (changed || forceEnterObjective))
            {
                _activeObjective.EnterObjective(transform, _movementController);
            }
        }
    }
}