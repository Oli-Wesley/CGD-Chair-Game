using UnityEngine;

// holds the current emotional milestone state and float value,
// can use the float value to update the ui, emotional state controls the player own milestone triggers

public class WorldStateTracker : MonoBehaviour
{
    [Header("Rubbish Container")]
    [SerializeField] private Transform _rubbishParent;

    [Header("Tick Settings")]
    [SerializeField] private float _tickInterval = 0.5f;
    [SerializeField] private float _tickAmount = 1f;

    // private variable current state of the world (float value)
    private float _worldState;
    // the current and target milestones
    private EmotionMilestones _currentMilestone;
    private EmotionMilestones _targetMilestone;
    // timer to control tick
    private float _timer;

    // public exposed variable of world state (float value)
    public float WorldStateFloat => _worldState;
    // public exposed variable of current milestone - maybe rename?
    public EmotionMilestones WorldEmotion => _currentMilestone;

    private void Start()
    {
        if (_rubbishParent == null)
        {
            // default to Happy (0) if no rubbish parent is assigned at startup
            _currentMilestone = EmotionMilestones.Happy;
            _targetMilestone = EmotionMilestones.Happy;
            _worldState = (float)EmotionMilestones.Happy;
            return;
        }

        // if we have a rubbish parent set - set the default state as per world
        // good for if we have a world prepopulated with rubbish?
        EmotionMilestones initialMilestone = GetTargetMilestone(_rubbishParent.childCount);
        _currentMilestone = initialMilestone;
        _targetMilestone = initialMilestone;
        // world state is always between 0 and 100
        _worldState = Mathf.Clamp((float)initialMilestone, 0f, 100f);
    }

    private void Update()
    {
        if (_rubbishParent == null)
        {
            return;
        }

        // update target milestone from current rubbish count
        _targetMilestone = GetTargetMilestone(_rubbishParent.childCount);

        // handle the timer
        _timer += Time.deltaTime;
        if (_timer < _tickInterval)
        {
            return;
        }
        _timer -= _tickInterval;

        float targetValue = (float)_targetMilestone;

        // Move up or down toward the target milestone, capped at 0 to 100
        // unity has the built in movetowards... like with, movement of npc (see doc)
        float nextValue = Mathf.MoveTowards(_worldState, targetValue, _tickAmount);
        _worldState = Mathf.Clamp(nextValue, 0f, 100f);

        // update current milestone once the world state reaches the target value
        // TODO: might be better to immediately change the milestone down if below threshold
        // of the milestone - may need some playtest to check?
        if (Mathf.Approximately(_worldState, targetValue))
        {
            _currentMilestone = _targetMilestone;
        }
    }

    private EmotionMilestones GetTargetMilestone(int rubbishCount)
    {
        // check highest threshold first so higher rubbish counts take priority
        if (rubbishCount >= (int)RubbishThresholds.Apocalypse)
        {
            return EmotionMilestones.Apocalpyse;
        }

        if (rubbishCount >= (int)RubbishThresholds.Angry)
        {
            return EmotionMilestones.Angry;
        }

        if (rubbishCount >= (int)RubbishThresholds.Sad)
        {
            return EmotionMilestones.Sad;
        }

        if (rubbishCount >= (int)RubbishThresholds.Neutral)
        {
            return EmotionMilestones.Neutral;
        }

        return EmotionMilestones.Happy;
    }

    // DEBUG STUFF - TO BE DELETED
    [SerializeField] private bool _showDebugOverlay = true;

    private void OnGUI()
    {
        if (!_showDebugOverlay || !Application.isPlaying)
        {
            return;
        }

        int rubbishCount = _rubbishParent != null ? _rubbishParent.childCount : 0;

        GUI.Box(new Rect(12f, 12f, 260f, 105f), "World State Debug");
        GUI.Label(new Rect(22f, 36f, 240f, 20f), $"Mood Value: {_worldState:0.0} / 100");
        GUI.Label(new Rect(22f, 56f, 240f, 20f), $"Current: {_currentMilestone} -> Target: {_targetMilestone}");
        GUI.Label(new Rect(22f, 76f, 240f, 20f), $"Rubbish Count: {rubbishCount}");
    }

}