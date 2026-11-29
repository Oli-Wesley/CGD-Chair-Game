using UnityEngine;

namespace Game.NpcNavigation
{
    // waypoint asset bound to a live scene marker transform
    [CreateAssetMenu(fileName = "NpcWaypoint", menuName = "Game/NPC/Waypoint")]
    public class WaypointSo : ScriptableObject
    {
        // live scene marker transform bound at runtime
        private Transform _runtimeTarget;

        // check has target (return as bool)
        public bool HasRuntimeTarget => _runtimeTarget != null;

        // public position
        public Vector3 Position => _runtimeTarget != null ? _runtimeTarget.position : Vector3.zero;

        // establish a link between the So exposed transform and the in game object (waypoint)
        public void BindSceneTransform(Transform markerTransform)
        {
            _runtimeTarget = markerTransform;
        }

        // break the link between the So exposed transform and the in game object (waypoint)
        // if item deleted? ie car drives off map....
        public void UnbindSceneTransform(Transform markerTransform)
        {
            if (_runtimeTarget == markerTransform)
            {
                _runtimeTarget = null;
            }
        }
    }
}