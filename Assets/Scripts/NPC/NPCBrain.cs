using UnityEngine;

namespace Game.NpcNavigation
{
    /// <summary>
    /// coordinates NPC limits mood priority and timers active objectives and movement
    /// </summary>
    [RequireComponent(typeof(NPCMovementController))]
    public class NPCBrain : MonoBehaviour
    {
        private const float EXPIRED_TIMER = 0.0f;
        private const float DEFAULT_SPEED_MULTIPLIER = 1.0f;
        private const int NO_ADDITIONAL_AREA_MASK = 0;

        [Header("Archetype & Moods")]
        [Tooltip("High-level archetype category for this NPC.")]
        [SerializeField] private NpcType _archetype = NpcType.Bean;

        [Tooltip("NPC archetype asset providing default physical movement limits and available moods.")]
        [SerializeField] private NpcTypeSo _npcType;

        [Tooltip("Baseline core mood used when starting up or when a temporary mood expires.")]
        [SerializeField] private CoreMood _defaultMood = CoreMood.Neutral;

        [Header("Objectives")]
        [Tooltip("Fallback objective used when the active mood has no linked objective.")]
        [SerializeField] private NpcObjectiveSo _defaultObjective;

        private NPCMovementController _movementController;
        private NpcMoodSo _activeMood;
        private NpcObjectiveSo _activeObjective;
        private float _moodRemainingTimer;

        /// <summary>
        /// gets the high-level type category assigned to this NPC
        /// </summary>
        public NpcType Archetype
        {
            get
            {
                return _archetype;
            }
        }

        /// <summary>
        /// gets the currently active mood asset if any
        /// </summary>
        public NpcMoodSo ActiveMood
        {
            get
            {
                return _activeMood;
            }
        }

        /// <summary>
        /// gets the currently active objective asset if any
        /// </summary>
        public NpcObjectiveSo ActiveObjective
        {
            get
            {
                return _activeObjective;
            }
        }

        private void Awake()
        {
            _movementController = GetComponent<NPCMovementController>();
        }

        private void Start()
        {
            ApplyMood(_defaultMood, force: true);
        }

        private void Update()
        {
            UpdateMoodTimer();
            TickActiveObjective();
        }

        /// <summary>
        /// requests a mood change by core mood category, respecting mood priority unless forced
        /// </summary>
        /// <param name="targetMood">requested core mood to activate</param>
        /// <param name="force">when true, overrides priority and active duration checks</param>
        /// <returns>true if the mood was applied; otherwise false</returns>
        public bool TrySetMood(CoreMood targetMood, bool force = false)
        {
            if (_npcType == null)
            {
                return false;
            }

            NpcMoodSo candidateMood = _npcType.GetMood(targetMood);
            if (candidateMood == null)
            {
                return false;
            }

            return TrySetMood(candidateMood, force);
        }

        /// <summary>
        /// requests a mood change directly using a mood asset respecting mood priority unless forced
        /// </summary>
        /// <param name="candidateMood">mood asset to activate</param>
        /// <param name="force">when true overrides priority and active duration checks</param>
        /// <returns>true if the mood was applied otherwise false</returns>
        public bool TrySetMood(NpcMoodSo candidateMood, bool force = false)
        {
            if (candidateMood == null)
            {
                return false;
            }

            bool hasActiveTemporaryMood = _activeMood != null && _moodRemainingTimer > EXPIRED_TIMER;
            if (!force && hasActiveTemporaryMood && candidateMood.Priority < _activeMood.Priority)
            {
                return false;
            }

            ApplyMoodAsset(candidateMood);
            return true;
        }

        /// <summary>
        /// reverts immediately back to the NPC configured default mood
        /// </summary>
        public void ResetToDefaultMood()
        {
            ApplyMood(_defaultMood, force: true);
        }

        /// <summary>
        /// applies a mood by looking up its asset in the assigned NPC type
        /// </summary>
        /// <param name="mood">core mood to look up and apply</param>
        /// <param name="force">whether to bypass priority checks</param>
        private void ApplyMood(CoreMood mood, bool force)
        {
            if (_npcType == null)
            {
                ApplyMovementAndObjective(null, DEFAULT_SPEED_MULTIPLIER, NO_ADDITIONAL_AREA_MASK, _defaultObjective);
                return;
            }

            NpcMoodSo moodAsset = _npcType.GetMood(mood);
            if (moodAsset != null)
            {
                ApplyMoodAsset(moodAsset);
                return;
            }

            if (force)
            {
                _activeMood = null;
                _moodRemainingTimer = EXPIRED_TIMER;
                ApplyMovementAndObjective(null, DEFAULT_SPEED_MULTIPLIER, NO_ADDITIONAL_AREA_MASK, _defaultObjective);
            }
        }

        /// <summary>
        /// activates a specific mood asset sets an indefinite timer if it matches _defaultMood and updates limits and objectives
        /// </summary>
        /// <param name="moodAsset">mood asset to activate</param>
        private void ApplyMoodAsset(NpcMoodSo moodAsset)
        {
            _activeMood = moodAsset;

            bool isDefaultMood = moodAsset.CoreMood == _defaultMood;
            _moodRemainingTimer = isDefaultMood ? EXPIRED_TIMER : Mathf.Max(EXPIRED_TIMER, moodAsset.Duration);

            NpcObjectiveSo nextObjective = moodAsset.LinkedObjective != null ? moodAsset.LinkedObjective : _defaultObjective;
            ApplyMovementAndObjective(moodAsset, moodAsset.SpeedMultiplier, moodAsset.AdditionalAreaMask, nextObjective);
        }

        /// <summary>
        /// pushes combined physical limits and enters the resolved objective if it changed or needs activation
        /// </summary>
        /// <param name="moodAsset">active mood asset or null when using baseline settings</param>
        /// <param name="speedMultiplier">speed multiplier to apply</param>
        /// <param name="additionalAreaMask">extra NavMesh area mask to combine with base limits</param>
        /// <param name="targetObjective">objective that should run next</param>
        private void ApplyMovementAndObjective(
            NpcMoodSo moodAsset,
            float speedMultiplier,
            int additionalAreaMask,
            NpcObjectiveSo targetObjective)
        {
            NpcPhysicalLimitsSo limits = _npcType != null ? _npcType.DefaultPhysicalLimits : null;
            if (_movementController != null && limits != null)
            {
                _movementController.ApplyMovementLimits(limits, speedMultiplier, additionalAreaMask);
            }

            bool objectiveChanged = _activeObjective != targetObjective;
            _activeObjective = targetObjective;

            if (_activeObjective != null && _movementController != null && (objectiveChanged || moodAsset != null))
            {
                _activeObjective.EnterObjective(transform, _movementController);
            }
        }

        /// <summary>
        /// counts down the active mood timer and falls back to _defaultMood when it finishes
        /// </summary>
        private void UpdateMoodTimer()
        {
            if (_activeMood == null || _moodRemainingTimer <= EXPIRED_TIMER)
            {
                return;
            }

            _moodRemainingTimer -= Time.deltaTime;
            if (_moodRemainingTimer <= EXPIRED_TIMER)
            {
                _moodRemainingTimer = EXPIRED_TIMER;
                ApplyMood(_defaultMood, force: true);
            }
        }

        /// <summary>
        /// ticks the currently active objective if one is assigned
        /// </summary>
        private void TickActiveObjective()
        {
            if (_activeObjective != null && _movementController != null)
            {
                _activeObjective.TickObjective(transform, _movementController);
            }
        }
    }
}