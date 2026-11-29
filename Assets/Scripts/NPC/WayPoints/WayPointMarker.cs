using UnityEngine;

namespace Game.NpcNavigation
{
    // binds a scene marker transform to a WaypointSo asset
    // ensure has live transform on enable
    [ExecuteAlways]
    public class WaypointMarker : MonoBehaviour
    {
        // the linked waypoint Scriptable Object
        [SerializeField] private WaypointSo _waypointAsset;

        // when enabled bind the transform
        private void OnEnable()
        {
            if (_waypointAsset != null)
            {
                _waypointAsset.BindSceneTransform(transform);
            }
        }

        // when disabled unbind the transform
        private void OnDisable()
        {
            if (_waypointAsset != null)
            {
                _waypointAsset.UnbindSceneTransform(transform);
            }
        }

        // make marker visible - gizmo
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}