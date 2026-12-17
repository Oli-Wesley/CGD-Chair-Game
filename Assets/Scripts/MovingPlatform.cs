using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    private enum MovementTypes
    {
        PingPong,
        Loop, 
        Teleport
    }

    [Header("Platform Setup")]
    [SerializeField] private GameObject platformModel;
    
    [Header("Path Setup")]
    [Tooltip("Positions to move through, will move in order of these positions.")]
    [SerializeField] private List<GameObject> targets = new List<GameObject>();
    [SerializeField] private int startingTargetIndex = 0;
    
    [Header("Movement Settings")]
    [Tooltip("Will bounce backwards and forwards or just teleport back to the start")]
    [SerializeField] private MovementTypes movementType = MovementTypes.PingPong;
    [SerializeField] private float movementSpeed = 10.0f;
    [SerializeField] private bool startForwards = true;
    [SerializeField] private float waitAtWaypointTime = 0.5f;
    
    [Header("Rotation Settings")] 
    [SerializeField] private bool rotateWithMovementDirection = true;
    [SerializeField] private float rotationSpeed = 10.0f;
    [SerializeField] private float nearEnoughDistance = 0.2f;
    

    
    // 0 = moving, 1 = waiting at position
    private bool is_waiting = false;
    private float waitingTimer = 0.0f;
    
    private int _nextTargetIndex = 0;
    private bool _isMovingForward = true; // forward for going up the game object list

    
    private void Start()
    {
        // make sure the model starts at the first target position.
        platformModel.transform.position = targets[startingTargetIndex].transform.position;
        platformModel.transform.rotation = targets[startingTargetIndex].transform.rotation;
        _nextTargetIndex = startingTargetIndex;
        
        _isMovingForward = startForwards;
    }

    // Update is called once per frame
    private void Update()
    {
        if (!is_waiting){
            // get things
            var targetPosition = targets[_nextTargetIndex].transform.position;
            var currentPosition = platformModel.transform.position;
            var movementDirection = targetPosition - currentPosition;
        
            // update positions (MoveTowards never overshoots the target)
            currentPosition = Vector3.MoveTowards(currentPosition, targetPosition, movementSpeed * Time.deltaTime);
            platformModel.transform.position = currentPosition;
            var distance = Vector3.Distance(targetPosition, currentPosition);
            
            // turn to face the movement direction, at rotationSpeed degrees per second
            if (rotateWithMovementDirection)
            {
                // ignore height so the platform stays level
                movementDirection.y = 0.0f;
                // no horizontal movement means there is no direction to face
                if (movementDirection.sqrMagnitude > 0.0001f)
                {
                    platformModel.transform.rotation = Quaternion.RotateTowards(
                        platformModel.transform.rotation,
                        Quaternion.LookRotation(movementDirection),
                        rotationSpeed * Time.deltaTime);
                }
            }

            if (distance <= nearEnoughDistance)
            {
                // force the model to the actual position
                platformModel.transform.position = targetPosition;
                is_waiting = true;
                waitingTimer = 0.0f;
                if (targets.Count <= 1) return;
                // step forward or back
                var step = _isMovingForward ? 1 : -1;
                var next = _nextTargetIndex + step;
                var pastEnd = next < 0 || next >= targets.Count;

                switch (movementType)
                {
                    case MovementTypes.PingPong:
                        // reverse direction at either end
                        if (pastEnd)
                        {
                            _isMovingForward = !_isMovingForward;
                            next = _nextTargetIndex - step;
                        }
                        break;
                    case MovementTypes.Loop:
                        // travel from the last target back to the first
                        next = (next + targets.Count) % targets.Count;
                        break;
                    case MovementTypes.Teleport:
                        // jump to the first target, then head for the second
                        if (pastEnd)
                        {
                            var start = _isMovingForward ? 0 : targets.Count - 1;
                            platformModel.transform.position = targets[start].transform.position;
                            platformModel.transform.rotation = targets[start].transform.rotation;
                            next = start + step;
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(movementType), movementType, null);
                }
                _nextTargetIndex = next;
            }
        }
        else
        {
            waitingTimer += Time.deltaTime;
            if (waitingTimer >= waitAtWaypointTime)
                is_waiting = false;
        } 
    }

    
    // draws the platform's path in the Scene view
    // only  draws if it or children is selected. 
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (targets == null || !IsSelfOrChildSelected()) return;

        // a sphere at each target, green for the starting one
        for (var i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null) continue;
            Gizmos.color = i == startingTargetIndex ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(targets[i].transform.position, nearEnoughDistance);
        }

        // ping pong travels both ways 
        var bothWays = movementType == MovementTypes.PingPong;
        
        for (var i = 0; i < targets.Count - 1; i++)
            DrawPathLine(i, i + 1, Color.yellow, bothWays);

        if (targets.Count <= 1) return;
        switch (movementType)
        {
            case MovementTypes.Loop:
                DrawPathLine(targets.Count - 1, 0, Color.yellow, false);
                break;
            case MovementTypes.Teleport:
                DrawPathLine(targets.Count - 1, 0, Color.red, false); // red = instant jump
                break;
            case MovementTypes.PingPong:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    // checks if selected in heirarchy. 
    private bool IsSelfOrChildSelected()
    {
        return UnityEditor.Selection.transforms.Any(selected => selected.IsChildOf(transform));
    }

    
    // draws line and calls for arrows to be drawn
    private void DrawPathLine(int from, int to, Color color, bool bothWays)
    {
        // skip empty slots in the list
        if (targets[from] == null || targets[to] == null) return;
        var fromPosition = targets[from].transform.position;
        var toPosition = targets[to].transform.position;

        Gizmos.color = color;
        Gizmos.DrawLine(fromPosition, toPosition);

        if (bothWays || startForwards) DrawArrowHead(fromPosition, toPosition);
        if (bothWays || !startForwards) DrawArrowHead(toPosition, fromPosition);
    }

    // draws an arrow head part way along the line, with the direction pointing to the to object. 
    private static void DrawArrowHead(Vector3 from, Vector3 to)
    {
        var line = to - from;
        // targets in the same place have no direction
        if (line.sqrMagnitude < 0.0001f) return;

        // past the middle, so opposite arrows on the same line don't overlap
        var tip = Vector3.Lerp(from, to, 0.7f);
        var size = Mathf.Min(0.75f, line.magnitude * 0.2f);
        var rotation = Quaternion.LookRotation(line);

        // four lines angled backwards, so it is visible from any side
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(0, 150, 0) * Vector3.forward * size);
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(0, -150, 0) * Vector3.forward * size);
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(150, 0, 0) * Vector3.forward * size);
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(-150, 0, 0) * Vector3.forward * size);
    }
#endif
}