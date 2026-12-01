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
        // ENUM mood default - dynamically driven by _emotionalState
        [SerializeField] private CoreMood _defaultMood = CoreMood.Neutral;

        // NPC main objective state (ie to wander)
        [Header("Objectives")]
        [SerializeField] private NpcObjectiveSo _defaultObjective;

        [Header("World State & Emotion Tick")]
        // reference to the scenes WorldStateTracker (found in Awake if left unassigned)
        [SerializeField] private WorldStateTracker _worldStateTracker;
        // tick settings for how fast this NPCs emotional state moves toward the world milestone
        [SerializeField] private float _emotionTickInterval = 0.5f;
        [SerializeField] private float _emotionTickAmount = 1f;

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

        // personal milestone (from _emotionalState) and target milestone (from WorldEmotion)
        private EmotionMilestones _currentEmotion;
        private EmotionMilestones _targetEmotion;
        private float _emotionTickTimer;

        // per-NPC waypoint state so shared objective SOs dont overwrite details across NPCs
        private WaypointSo _lastWaypoint;
        private int _currentWaypointIndex;

        // exposed public variables
        public NpcType NPCtype => _NPCtype;
        public NpcMoodSo ActiveMood => _activeMood;
        public NpcObjectiveSo ActiveObjective => _activeObjective;
        public float EmotionalState => _emotionalState;
        public EmotionMilestones CurrentMilestone => _currentEmotion;


        /// <summary>
        /// TODO: EACH NPC needs a break point for a final action - protest? based on factors like rubbish? this is different than anger
        /// having this as an overriding world peice creates a narrative and an overriding macro loop for the game session - everyone fails if the world goes bad
        /// do npcs need a threshold? and moods which trigger when the threshold is reached?
        /// </summary>

        // get the movement controller in init
        private void Awake()
        {
            _movementController = GetComponent<NPCMovementController>();

            // find the WorldStateTracker automatically if not wired in the Inspector (helpful for spawned NPC prefabs)
            if (_worldStateTracker == null)
            {
                _worldStateTracker = FindFirstObjectByType<WorldStateTracker>();
            }
        }

        // when we start reset to the stored default mood
        // START IS READY()
        private void Start()
        {
            InitializeEmotionMilestone();
            ResetToDefaultMood();
        }

        private void Update()
        {
            // update the NPC independent emotional state toward the world current emotion milestone
            UpdateEmotionMilestone();

            // if there is a current mood timer
            if (_moodTimer > 0f)
            {
                // count it down until expires
                _moodTimer -= Time.deltaTime;
                if (_moodTimer <= 0f)
                {
                    // back to default mood (dictated by the current _emotionalState tick value)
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

        // sets the starting milestone clamps _emotionalState and syncs _defaultMood on startup
        private void InitializeEmotionMilestone()
        {
            // default to happy (as a fallback)
            _targetEmotion = EmotionMilestones.Neutral;

            // if we have a tracker set the target to the world state target emotion - as dictated by the world tracker
            if (_worldStateTracker != null)
            {
                _targetEmotion = _worldStateTracker.WorldEmotion;
            }

            // set the emotional state (float value) based on the target emotion (numeric value) within the min
            // and max values allowed (0-100)
            _emotionalState = Mathf.Clamp((float)_targetEmotion, _minEmotionalState, _maxEmotionalState);
            SyncPersonalEmotionState();
        }

        // ticks _emotionalState up or down toward _worldStateTracker.WorldEmotion
        private void UpdateEmotionMilestone()
        {
            // if no tracker return and ignore
            if (_worldStateTracker == null)
            {
                return;
            }

            // grab the latest world emotion
            _targetEmotion = _worldStateTracker.WorldEmotion;

            // tick the timer based on the interval
            _emotionTickTimer += Time.deltaTime;
            if (_emotionTickTimer < _emotionTickInterval)
            {
                return;
            }
            _emotionTickTimer -= _emotionTickInterval;

            // get the numeric value of the target emotion
            float targetValue = (float)_targetEmotion;

            // move up or down toward the target milestone clamped between min and max
            float nextValue = Mathf.MoveTowards(_emotionalState, targetValue, _emotionTickAmount);
            _emotionalState = Mathf.Clamp(nextValue, _minEmotionalState, _maxEmotionalState);

            // update emotion and mood from the new _emotionalState float
            SyncPersonalEmotionState();
        }

        // allows external events/triggers to spike or drop _emotionalState immediately
        // the tick loop will then gradually pull _emotionalState back toward _targetMilestone
        // NOT YET TESTED - THIS IN THEORY SHOULD WORK, NEED TO RESOLVE TRIGGERS?
        // TODO: TRIGGERS
        public void ApplyEmotionalImpact(float delta)
        {
            _emotionalState = Mathf.Clamp(_emotionalState + delta, _minEmotionalState, _maxEmotionalState);
            SyncPersonalEmotionState();
        }

        // updates the NPC personal Emotion and Mood from _emotionalState
        private void SyncPersonalEmotionState()
        {
            _currentEmotion = GetMilestoneFromFloat(_emotionalState);

            // evaluate what the baseline mood should be at this emotional state value
            CoreMood newBaselineMood = GetMoodForEmotionalState(_emotionalState);
            if (newBaselineMood != _defaultMood)
            {
                _defaultMood = newBaselineMood;

                // only switch the active mood immediately if no temporary trigger mood is running
                // ie if currently on a mood timer for scared - dont update and switch out yet
                if (_moodTimer <= 0f)
                {
                    ResetToDefaultMood();
                }
            }
        }

        // maps the NPCs 0-100 emotional state float to its own EmotionMilestones state
        private EmotionMilestones GetMilestoneFromFloat(float value)
        {
            if (value >= (float)EmotionMilestones.Apocalpyse)
            {
                return EmotionMilestones.Apocalpyse;
            }

            if (value >= (float)EmotionMilestones.Angry)
            {
                return EmotionMilestones.Angry;
            }

            if (value >= (float)EmotionMilestones.Sad)
            {
                return EmotionMilestones.Sad;
            }

            if (value >= (float)EmotionMilestones.Neutral)
            {
                return EmotionMilestones.Neutral;
            }

            return EmotionMilestones.Happy;
        }

        // maps the 0-100 emotional state float to the corresponding CoreMood baseline
        private CoreMood GetMoodForEmotionalState(float emotionalState)
        {
            if (emotionalState >= (float)EmotionMilestones.Angry)
            {
                return CoreMood.Angry;
            }

            if (emotionalState >= (float)EmotionMilestones.Sad)
            {
                return CoreMood.Sad;
            }

            if (emotionalState >= (float)EmotionMilestones.Neutral)
            {
                return CoreMood.Neutral;
            }

            return CoreMood.Happy;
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