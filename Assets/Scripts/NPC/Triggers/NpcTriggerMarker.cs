using System.Collections.Generic;
using UnityEngine;

namespace Game.NpcNavigation
{
    // component to attach to an object in the scene to broadcast an NpcTriggerSo within its radius
    public class NpcTriggerMarker : MonoBehaviour
    {
        private const int MaxOverlapsPerTick = 16;
        private static readonly Color TriggerGizmoColor = new Color(1f, 0.35f, 0.1f, 0.45f);

        [SerializeField] private NpcTriggerSo _trigger;

        // reused buffer avoids allocating a new collider array every physics step
        private readonly Collider[] _overlappingColliders = new Collider[MaxOverlapsPerTick];
        private readonly Dictionary<NPCBrain, float> _nextAllowedTriggerTimeByNpc = new();

        private void FixedUpdate()
        {
            if (!HasValidTrigger())
            {
                return;
            }

            int hitCount = FindOverlappingColliders();

            for (int i = 0; i < hitCount; i++)
            {
                NPCBrain npcBrain = _overlappingColliders[i].GetComponentInParent<NPCBrain>();
                if (npcBrain == null || IsOnCooldown(npcBrain))
                {
                    continue;
                }

                if (_trigger.TryTrigger(npcBrain))
                {
                    _nextAllowedTriggerTimeByNpc[npcBrain] = Time.time + _trigger.PerNpcCooldown;
                }
            }
        }

        // wire sphere in the scene view so trigger placement and radius visible
        private void OnDrawGizmos()
        {
            if (!HasValidTrigger())
            {
                return;
            }

            Gizmos.color = TriggerGizmoColor;
            Gizmos.DrawWireSphere(transform.position, _trigger.Radius);
        }

        // check we have a trigger asset and radias
        private bool HasValidTrigger()
        {
            return _trigger != null && _trigger.Radius > 0f;
        }

        // do we have overlapping objects with colliders (detection layers to improve pefromance - need to decide on npc layer)
        private int FindOverlappingColliders()
        {
            return Physics.OverlapSphereNonAlloc(
                transform.position,
                _trigger.Radius,
                _overlappingColliders,
                _trigger.DetectionLayers,
                QueryTriggerInteraction.Ignore
            );
        }

        // check to see if we are still on a cool down of another trigger (npc)
        private bool IsOnCooldown(NPCBrain npcBrain)
        {
            if (!_nextAllowedTriggerTimeByNpc.TryGetValue(npcBrain, out float nextAllowedTime))
            {
                return false;
            }

            return Time.time < nextAllowedTime;
        }
    }
}