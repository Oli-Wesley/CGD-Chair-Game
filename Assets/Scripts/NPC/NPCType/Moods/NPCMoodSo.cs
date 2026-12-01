using UnityEngine;

namespace Game.NpcNavigation
{
    // mood asset - can be unique to a type and should be used that way
    // angry bean / happy bean / sad bean
    // angry rat / happy rat / scared rat
    // angry car driver / neutral car driver
    [CreateAssetMenu(fileName = "NpcMood", menuName = "Game/NPC/Mood")]
    public class NpcMoodSo : ScriptableObject
    {
        private const int DEFAULT_PRIORITY = 0;
        private const float DEFAULT_DURATION = 5.0f;
        private const float DEFAULT_SPEED_MULTIPLIER = 1.0f;
        private const float MIN_DURATION = 0.0f;
        private const float MIN_SPEED_MULTIPLIER = 0.0f;

        [Header("Mood & Priority")]
        [Tooltip("Which core mood category this asset represents.")]
        [SerializeField] private CoreMood _coreMood = CoreMood.Neutral;

        [Tooltip("Higher values take precedence over lower-priority moods when multiple moods are triggered.")]
        [SerializeField] private int _priority = DEFAULT_PRIORITY;

        [Header("Timing & Speed")]
        [Tooltip("How long (in seconds) this mood stays active before reverting to the default mood.")]
        [SerializeField] private float _duration = DEFAULT_DURATION;

        [Tooltip("Multiplier applied to base movement speed while this mood is active (1.0 = normal speed).")]
        [SerializeField] private float _speedMultiplier = DEFAULT_SPEED_MULTIPLIER;

        [Header("Visuals")]
        [Tooltip("Optional material applied to the NPC when this mood is active.")]
        [SerializeField] private Material _moodMaterial;

        [Header("Objective & Navigation Access")]
        [Tooltip("Optional objective asset that takes over while this mood is active; leave empty to keep the NPC's default objective.")]
        [SerializeField] private NpcObjectiveSo _linkedObjective;

        [Tooltip("Additional NavMesh areas unlocked while this mood is active, combined with the NPC's base physical limits.")]
        [SerializeField] private NavMeshAreaOption _additionalAllowedAreas = NavMeshAreaOption.None;

        public CoreMood CoreMood
        {
            get
            {
                return _coreMood;
            }
        }

        public int Priority
        {
            get
            {
                return _priority;
            }
        }

        public float Duration
        {
            get
            {
                return _duration;
            }
        }

        public float SpeedMultiplier
        {
            get
            {
                return _speedMultiplier;
            }
        }

        // AT THE MOMENT
        // we just pass in the mood material - this is for bean faces
        // if we customise this for other npc types we may also want to specify a slot
        // like an enum value of available slots to make the npc generic
        public Material MoodMaterial
        {
            get
            {
                return _moodMaterial;
            }
        }

        public NpcObjectiveSo LinkedObjective
        {
            get
            {
                return _linkedObjective;
            }
        }

        public NavMeshAreaOption AdditionalAllowedAreas
        {
            get
            {
                return _additionalAllowedAreas;
            }
        }

        public int AdditionalAreaMask
        {
            get
            {
                return (int)_additionalAllowedAreas;
            }
        }

        private void OnValidate()
        {
            _duration = Mathf.Max(MIN_DURATION, _duration);
            _speedMultiplier = Mathf.Max(MIN_SPEED_MULTIPLIER, _speedMultiplier);
        }
    }
}