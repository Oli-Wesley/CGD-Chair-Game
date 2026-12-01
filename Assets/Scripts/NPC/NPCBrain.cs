using UnityEngine;

namespace Game.NpcNavigation
{
    // brain of the NPC - takes all the factors and passes these to movement - makes decisions
    // based on mood and triggers
    [RequireComponent(typeof(NPCMovementController))]
    public class NPCBrain : MonoBehaviour
    {
        [Header("Archetype & Moods")]
        // ENUM type
        [SerializeField] private NpcType _NPCtype = NpcType.None;
        // scriptable type
        [SerializeField] private NpcTypeSo _npcType;
        // ENUM mood default
        [SerializeField] private CoreMood _defaultMood = CoreMood.Neutral;

        // NPC main objective state (ie to wander)
        [Header("Objectives")]
        [SerializeField] private NpcObjectiveSo _defaultObjective;

        // assign variables
        private NPCMovementController _movementController;
        private NpcMoodSo _activeMood;
        private NpcObjectiveSo _activeObjective;
        private float _moodTimer;

        // NEW - the MOOD
        // emotional_state - the current emotional state of the npc - dictates what mood is applied
        [SerializeField] private float _emotionalState = 25f;
        // minimum and maximum emotional states
        [SerializeField] private float _minEmotionalState = 0f;
        [SerializeField] private float _maxEmotionalState = 100f;

        // per-NPC waypoint state so shared objective SOs dont overwrite details across NPCs
        private WaypointSo _lastWaypoint;
        private int _currentWaypointIndex;

        // exposed public variables
        public NpcType NPCtype => _NPCtype;
        public NpcMoodSo ActiveMood => _activeMood;
        public NpcObjectiveSo ActiveObjective => _activeObjective;


        /// <summary>
        /// TODO: EACH NPC needs a break point for a final action - protest? based on factors like rubbish? this is different than anger
        /// having this as an overriding world peice creates a narrative and an overriding macro loop for the game session - everyone fails if the world goes bad
        /// do npcs need a threshold? and moods which trigger when the threshold is reached?
        /// </summary>


        // get the movement controller in init
        private void Awake()
        {
            _movementController = GetComponent<NPCMovementController>();
        }

        // when we start reset to the stored default mood
        // START IS READY()
        private void Start()
        {
            ResetToDefaultMood();
        }

        private void Update()
        {
            // if there is a current mood timer
            if (_moodTimer > 0f)
            {
                // count it down until expires
                _moodTimer -= Time.deltaTime;
                if (_moodTimer <= 0f)
                {
                    // back to default mood
                    ResetToDefaultMood();
                }
            }

            // if we have an objective
            if (_activeObjective != null)
            {
                // pass current transform and the movement controller to TickObjective
                // this is then handled by the objective SO - see NPCObjectiveSo
                _activeObjective.TickObjective(transform, _movementController, ref _lastWaypoint, ref _currentWaypointIndex);
            }
        }

        // overloaded function based on enum allowing scripts to force the mood change based on the enum
        // useful for TRIGGERS?
        // TODO: this is for triggers!
        public bool TrySetMood(CoreMood targetMood, bool force = false)
        {
            return _npcType != null && TrySetMood(_npcType.GetMood(targetMood), force);
        }

        // changes the mood based on the asset (mood S0)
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

        // reset the npc to its baseline mood clearing timers and resetting base objectives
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

        // commits a mood asset (SO) as active mood, sets the timer and objective and activates these
        private void ApplyMoodAsset(NpcMoodSo mood)
        {
            _activeMood = mood;
            _moodTimer = mood.CoreMood == _defaultMood ? 0f : Mathf.Max(0f, mood.Duration);

            NpcObjectiveSo nextObjective = mood.LinkedObjective != null ? mood.LinkedObjective : _defaultObjective;
            ApplyMovementAndObjective(mood.SpeedMultiplier, mood.AdditionalAreaMask, nextObjective, forceEnterObjective: true);
        }

        // applys the movement and objective
        private void ApplyMovementAndObjective(float speedMultiplier, int extraAreas, NpcObjectiveSo targetObjective, bool forceEnterObjective)
        {
            // combine mood speed multiplier with the target objectives speed multiplier
            float objectiveMultiplier = targetObjective != null ? targetObjective.SpeedMultiplier : 1f;
            float finalSpeedMultiplier = speedMultiplier * objectiveMultiplier;

            // checks we have valid movement limits and type
            if (_npcType != null && _npcType.DefaultPhysicalLimits != null)
            {
                // set these on the movement controller
                _movementController.ApplyMovementLimits(_npcType.DefaultPhysicalLimits, finalSpeedMultiplier, extraAreas);
            }

            // compare the previous and new objective before overwriting - no unnessary changes
            bool changed = _activeObjective != targetObjective;
            // now set the objective
            _activeObjective = targetObjective;

            // if we have changed objective
            if (_activeObjective != null && (changed || forceEnterObjective))
            {
                // see NPCObjectiveSo
                _activeObjective.EnterObjective(transform, _movementController, ref _lastWaypoint, ref _currentWaypointIndex);
            }
        }
    }
}