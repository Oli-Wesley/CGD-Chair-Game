using UnityEngine;

namespace Game.NpcNavigation
{
    // physical limits of the npc type - fastest speed possible (in neutral mode), turning angle etc
    // particularly relevant to vehicles
    [CreateAssetMenu(fileName = "NpcPhysicalLimits", menuName = "Game/NPC/Physical Limits")]
    public class NpcPhysicalLimitsSo : ScriptableObject
    {
        private const float DEFAULT_MOVEMENT_SPEED = 3.5f;
        private const float DEFAULT_ACCELERATION = 8.0f;
        private const float DEFAULT_ANGULAR_SPEED = 120.0f;
        private const float DEFAULT_STOPPING_DISTANCE = 0.25f;

        [Header("Speed & Turning")]
        [Tooltip("Base top movement speed (in meters per second) before mood speed multipliers are applied.")]
        [SerializeField] private float _movementSpeed = DEFAULT_MOVEMENT_SPEED;

        [Tooltip("How quickly the NPC accelerates up to its target speed (in meters per second squared).")]
        [SerializeField] private float _acceleration = DEFAULT_ACCELERATION;

        [Tooltip("Maximum turning rate (in degrees per second) when rotating toward a movement direction.")]
        [SerializeField] private float _angularSpeed = DEFAULT_ANGULAR_SPEED;

        [Header("Arrival & Navigation")]
        [Tooltip("Distance from the destination (in meters) at which the NPC is considered to have reached its target.")]
        [SerializeField] private float _stoppingDistance = DEFAULT_STOPPING_DISTANCE;

        [Tooltip("NavMesh areas this NPC is allowed to traverse (for example, Pavement for people or Road for cars).")]
        [SerializeField] private NavMeshAreaOption _allowedAreas = NavMeshAreaOption.Walkable | NavMeshAreaOption.Pavement;

        public float MovementSpeed
        {
            get
            {
                return _movementSpeed;
            }
        }

        public float Acceleration
        {
            get
            {
                return _acceleration;
            }
        }

        public float AngularSpeed
        {
            get
            {
                return _angularSpeed;
            }
        }

        public float StoppingDistance
        {
            get
            {
                return _stoppingDistance;
            }
        }

        public int AllowedAreaMask
        {
            get
            {
                return (int)_allowedAreas;
            }
        }
    }
}