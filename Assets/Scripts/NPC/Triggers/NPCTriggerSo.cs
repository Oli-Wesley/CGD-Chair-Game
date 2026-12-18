using UnityEngine;

namespace Game.NpcNavigation
{
    // SO defining a proximity reaction trigger across any NPC type
    [CreateAssetMenu(fileName = "NewNpcTrigger", menuName = "Game/NPC/Trigger Definition")]
    public class NpcTriggerSo : ScriptableObject
    {
        [SerializeField] private CoreMood _mood = CoreMood.Afraid;
        [SerializeField] private bool _forceMood;
        [SerializeField] private float _emotionalImpactDelta;
        [SerializeField] private float _radius = 4f;
        [SerializeField] private float _perNpcCooldown = 5f;
        [SerializeField] private LayerMask _detectionLayers = ~0;

        public float Radius => _radius;
        public float PerNpcCooldown => _perNpcCooldown;
        public LayerMask DetectionLayers => _detectionLayers;

        // if we have a brain try to apply the mood,
        public bool TryTrigger(NPCBrain brain)
        {
            if (brain == null || !brain.isActiveAndEnabled || !brain.TrySetMood(_mood, _forceMood)) return false;

            if (_emotionalImpactDelta != 0f) brain.ApplyEmotionalImpact(_emotionalImpactDelta);
            return true;
        }
    }
}