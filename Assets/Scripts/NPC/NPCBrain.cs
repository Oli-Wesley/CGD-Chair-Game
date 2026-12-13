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

        // NPC main objective state (ie to wander)
        [Header("Objectives")]
        [SerializeField] private NpcObjectiveSo _defaultObjective;

        [Header("Visuals")]
        // component on the bean whose material is updated when the mood changes (found in Awake if left unassigned)
        [SerializeField] private Renderer _targetRenderer;

        [Header("World State & Emotion Tick")]
        // optional override - automatically found across loaded scenes if left unassigned
        [SerializeField] private WorldStateTracker _worldStateTracker;
        // tick settings for how fast this NPCs emotional state moves toward the world milestone
        [SerializeField] private float _emotionTickInterval = 0.5f;
        [SerializeField] private float _emotionTickAmount = 1f;

        // assign variables
        private NPCMovementController _movementController;
        private NpcMoodSo _activeMood;
        private NpcObjectiveSo _activeObjective;
        private Material _defaultMaterial;
        private float _moodTimer;

        // NEW - the MOOD
        // emotional_state - the current emotional state of the npc - dictates what mood is applied
        [SerializeField] private float _emotionalState = 25f;
        // minimum and maximum emotional states
        [SerializeField] private float _minEmotionalState = 0f;
        [SerializeField] private float _maxEmotionalState = 100f;

        // NPC own emotional milestone derived from _emotionalState
        private EmotionMilestones _currentEmotion;
        private float _emotionTickTimer;

        // per-NPC waypoint and idle wait state so shared objective SOs dont overwrite details across NPCs
        private WaypointSo _lastWaypoint;
        private int _currentWaypointIndex;
        private float _idleTimerRemaining;
        private bool _isWaitingAtDestination;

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

        // get the movement controller and target renderer in init
        private void Awake()
        {
            _movementController = GetComponent<NPCMovementController>();

            // find the Renderer on this bean if not explicitly assigned in the Inspector
            if (_targetRenderer == null)
            {
                _targetRenderer = GetComponentInChildren<Renderer>();
            }

            // cache starting material so mood assets without a material can fall back cleanly
            if (_targetRenderer != null)
            {
                _defaultMaterial = _targetRenderer.sharedMaterial;
            }
        }

        // when we start reset to the neutral baseline mood
        // START IS READY()
        private void Start()
        {
            TryFindWorldStateTracker();
            Debug.Log($"[{name}] Start -> WorldStateTracker found: {_worldStateTracker != null}, WorldEmotion: {(_worldStateTracker != null ? _worldStateTracker.WorldEmotion.ToString() : "none")}", this);

            EmotionMilestones startEmotion = _worldStateTracker != null
                ? _worldStateTracker.WorldEmotion
                : EmotionMilestones.Neutral;

            _emotionalState = Mathf.Clamp((float)startEmotion, _minEmotionalState, _maxEmotionalState);
            _currentEmotion = GetMilestoneFromFloat(_emotionalState);
            ResetToDefaultMood();
            ApplyMilestoneMood(_currentEmotion);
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
                    // back to the neutral baseline mood
                    ResetToDefaultMood();
                }
            }

            // if we have an objective
            if (_activeObjective != null)
            {
                // pass current transform and the movement controller to TickObjective
                // this is then handled by the objective SO - see NPCObjectiveSo
                _activeObjective.TickObjective(
                    transform,
                    _movementController,
                    ref _lastWaypoint,
                    ref _currentWaypointIndex,
                    ref _idleTimerRemaining,
                    ref _isWaitingAtDestination);
            }
        }

        private void TryFindWorldStateTracker()
        {
            if (_worldStateTracker == null)
            {
                _worldStateTracker = FindFirstObjectByType<WorldStateTracker>();
            }
        }

        // ticks _emotionalState up or down toward _worldStateTracker.WorldEmotion
        private void UpdateEmotionMilestone()
        {
            TryFindWorldStateTracker();
            if (_worldStateTracker == null)
            {
                return;
            }

            // tick the timer based on the interval
            _emotionTickTimer += Time.deltaTime;
            if (_emotionTickTimer < _emotionTickInterval)
            {
                return;
            }
            _emotionTickTimer -= _emotionTickInterval;

            // move up or down toward the world's current emotion milestone, clamped between min and max
            float targetValue = (float)_worldStateTracker.WorldEmotion;
            _emotionalState = Mathf.Clamp(Mathf.MoveTowards(_emotionalState, targetValue, _emotionTickAmount), _minEmotionalState, _maxEmotionalState);

            // update personal milestone from the new _emotionalState float
            EmotionMilestones previousMilestone = _currentEmotion;
            _currentEmotion = GetMilestoneFromFloat(_emotionalState);

            Debug.Log($"[{name}] EmotionalState: {_emotionalState:F2} | Milestone: {_currentEmotion}", this);

            // apply the mood/material corresponding to the milestone whenever it changes
            if (_currentEmotion != previousMilestone)
            {
                ApplyMilestoneMood(_currentEmotion);
            }
        }

        // updates the baseline mood/material when the NPC's personal milestone changes
        private void ApplyMilestoneMood(EmotionMilestones milestone)
        {
            // keep an active temporary trigger mood until its timer expires
            if (_moodTimer > 0f || _npcType == null)
            {
                return;
            }

            NpcMoodSo moodAsset = _npcType.GetMood(MilestoneToCoreMood(milestone));
            if (moodAsset != null)
            {
                ApplyMoodAsset(moodAsset, isBaselineMood: true);
            }
        }

        // maps an emotional milestone to its corresponding CoreMood slot
        private static CoreMood MilestoneToCoreMood(EmotionMilestones milestone)
        {
            switch (milestone)
            {
                case EmotionMilestones.Apocalpyse:
                    return CoreMood.Apocalypse;
                case EmotionMilestones.Angry:
                    return CoreMood.Angry;
                case EmotionMilestones.Sad:
                    return CoreMood.Sad;
                case EmotionMilestones.Happy:
                    return CoreMood.Happy;
                default:
                    return CoreMood.Neutral;
            }
        }

        // allows external events/triggers to spike or drop _emotionalState immediately
        // the tick loop will then gradually pull _emotionalState back toward the world emotion
        // NOT YET TESTED - THIS IN THEORY SHOULD WORK, NEED TO RESOLVE TRIGGERS?
        // TODO: TRIGGERS
        public void ApplyEmotionalImpact(float delta)
        {
            _emotionalState = Mathf.Clamp(_emotionalState + delta, _minEmotionalState, _maxEmotionalState);
            _currentEmotion = GetMilestoneFromFloat(_emotionalState);
        }

        // retrieves the milestone from the float value - internal 
        private static EmotionMilestones GetMilestoneFromFloat(float value)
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

        // overloaded function based on enum allowing scripts to force the mood change based on the enum
        // useful for TRIGGERS?
        // TODO: this is for triggers!
        // IE we need to look at how we trigger fear (outside of the general world mood)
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

            // apply the mood asset 
            ApplyMoodAsset(candidate, isBaselineMood: false);
            return true;
        }

        // reset the npc to its neutral baseline mood clearing timers and resetting base objectives
        public void ResetToDefaultMood()
        {
            NpcMoodSo neutralAsset = _npcType != null ? _npcType.GetMood(CoreMood.Neutral) : null;
            if (neutralAsset != null)
            {
                ApplyMoodAsset(neutralAsset, isBaselineMood: true);
                return;
            }

            _activeMood = null;
            _moodTimer = 0f;
            ApplyMoodMaterial(_defaultMaterial);
            ApplyMovementAndObjective(1f, 0, _defaultObjective, forceEnterObjective: true);
        }

        // commits a mood asset (SO) as active mood sets the timer material and objective and activates these
        private void ApplyMoodAsset(NpcMoodSo mood, bool isBaselineMood)
        {
            _activeMood = mood;

            // neutral baseline has no timer - temporary trigger moods use Duration
            _moodTimer = isBaselineMood ? 0f : Mathf.Max(0f, mood.Duration);

            Debug.Log($"[{name}] ApplyMoodAsset -> Mood: {mood.name}, Baseline: {isBaselineMood}, Material: {(mood.MoodMaterial != null ? mood.MoodMaterial.name : "NULL")}, Renderer: {(_targetRenderer != null ? _targetRenderer.name : "NULL")}", this);

            // apply the material defined on this mood asset to the target bean component
            ApplyMoodMaterial(mood.MoodMaterial);

            NpcObjectiveSo nextObjective = mood.LinkedObjective != null ? mood.LinkedObjective : _defaultObjective;
            ApplyMovementAndObjective(mood.SpeedMultiplier, mood.AdditionalAreaMask, nextObjective, forceEnterObjective: true);
        }

        // updates the target bean components material when the mood changes
        private void ApplyMoodMaterial(Material moodMaterial)
        {
            if (_targetRenderer == null)
            {
                return;
            }

            Material chosen = moodMaterial != null ? moodMaterial : _defaultMaterial;
            _targetRenderer.sharedMaterial = chosen;
            Debug.Log($"[{name}] ApplyMoodMaterial set {_targetRenderer.name}.sharedMaterial to {(chosen != null ? chosen.name : "NULL")} (now: {(_targetRenderer.sharedMaterial != null ? _targetRenderer.sharedMaterial.name : "NULL")})", this);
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
                _activeObjective.EnterObjective(
                    transform,
                    _movementController,
                    ref _lastWaypoint,
                    ref _currentWaypointIndex,
                    ref _idleTimerRemaining,
                    ref _isWaitingAtDestination);
            }
        }
    }
}