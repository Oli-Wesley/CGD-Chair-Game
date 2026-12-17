using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;

public class MovingPlatform : MonoBehaviour
{
    private enum MovementTypes
    {
        PingPong,
        Loop, 
        Teleport
    }
    
    [Header("Platform Setup")]
    [SerializeField] private GameObject platformGameObject;

    [Tooltip("Moves the platform in the world offset to help match surfaces together.")]
    [SerializeField] private Vector3 platformOffset = Vector3.zero;
    [Tooltip("Extra rotation in degrees, e.g if sideways use 90 or -90.")]
    [SerializeField] private Vector3 platformRotationOffsetDegrees = Vector3.zero;
    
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
    
    [Header("Phyiscs settings")] 
    //TODO: move this onto a component so different objects can have different slides e.g player slowly and rubbish much more instantly. 
    [Tooltip("How gently riders pick up the platform's speed, in seconds. 0 = instantly, higher = more slide.")]
    [SerializeField, Min(0.0f)] private float riderSmoothTime = 0.15f;
    

    
    // 0 = moving, 1 = waiting at position
    private bool is_waiting = false;
    private float waitingTimer = 0.0f;
    
    private int _nextTargetIndex = 0;
    private bool _isMovingForward = true; // forward for going up the game object list

    private Rigidbody _platformBody;
    private RiderTracker _riderTracker;

    private void Start()
    {
        // make sure the model starts at the first target position.
        var startTarget = targets[startingTargetIndex].transform;
        var startPosition = GetTargetPosition(startingTargetIndex);
        var startRotation = ApplyRotationOffset(startTarget.rotation);
        platformGameObject.transform.SetPositionAndRotation(startPosition, startRotation);
        _nextTargetIndex = startingTargetIndex;
        
        _isMovingForward = startForwards;

        // a kinematic rigidbody for the physics engine=.
        _platformBody = platformGameObject.GetComponent<Rigidbody>();
        if (_platformBody == null) _platformBody = platformGameObject.AddComponent<Rigidbody>();
        _platformBody.isKinematic = true;
        _platformBody.interpolation = RigidbodyInterpolation.Interpolate;
        _platformBody.position = startPosition;
        _platformBody.rotation = startRotation;

        // collision messages go to the model 
        _riderTracker = platformGameObject.AddComponent<RiderTracker>();
    }

    private void FixedUpdate()
    {
        var newPosition = _platformBody.position;
        var newRotation = _platformBody.rotation;

        if (!is_waiting)
        {
            // get things
            var targetPosition = GetTargetPosition(_nextTargetIndex);
            var movementDirection = targetPosition - newPosition;
        
            // update positions (MoveTowards never overshoots the target)
            newPosition = Vector3.MoveTowards(newPosition, targetPosition, movementSpeed * Time.deltaTime);
            var distance = Vector3.Distance(targetPosition, newPosition);
            
            // turn to face the movement direction, at rotationSpeed degrees per second
            if (rotateWithMovementDirection)
            {
                // ignore height so the platform stays level
                movementDirection.y = 0.0f;
                // no horizontal movement means there is no direction to face
                if (movementDirection.sqrMagnitude > 0.0001f)
                {
                    newRotation = Quaternion.RotateTowards(
                        newRotation,
                        ApplyRotationOffset(Quaternion.LookRotation(movementDirection)),
                        rotationSpeed * Time.deltaTime);
                }
            }

            if (distance <= nearEnoughDistance)
            {
                // force the model to the actual position
                newPosition = targetPosition;
                is_waiting = true;
                waitingTimer = 0.0f;
                if (PickNextTarget()) return;
            }
        }
        else
        {
            waitingTimer += Time.deltaTime;
            if (waitingTimer >= waitAtWaypointTime)
                is_waiting = false;
        }
        // move riders with new offset. 
        CarryRiders(newPosition, newRotation);
        _platformBody.MovePosition(newPosition);
        _platformBody.MoveRotation(newRotation);
    }

    // where the platform should be when it is at this target, including the offset
    private Vector3 GetTargetPosition(int index) => targets[index].transform.position + platformOffset;

    // turns the model relative to the direction it would normally face
    private Quaternion ApplyRotationOffset(Quaternion rotation) => rotation * Quaternion.Euler(platformRotationOffsetDegrees);

    // chooses where to go next, returns true if the platform teleported
    private bool PickNextTarget()
    {
        if (targets.Count <= 1) return false;
        // step forward or back
        var step = _isMovingForward ? 1 : -1;
        var next = _nextTargetIndex + step;
        var pastEnd = next < 0 || next >= targets.Count;
        var teleported = false;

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
                // set the first target as the next position.
                next = (next + targets.Count) % targets.Count;
                break;
            case MovementTypes.Teleport:
                // jump to the first target and target second
                if (pastEnd)
                {
                    int start = _isMovingForward ? 0 : targets.Count - 1;
                    _platformBody.position = GetTargetPosition(start);
                    _riderTracker.Riders.Clear(); // riders are left behind
                    next = start + step;
                    teleported = true;
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(movementType), movementType, null);
        }
        _nextTargetIndex = next;
        return teleported;
    }

    // brings things on the platform up to the velocity
    private void CarryRiders(Vector3 newPosition, Quaternion newRotation)
    {
        var turn = newRotation * Quaternion.Inverse(_platformBody.rotation);
        var riders = _riderTracker.Riders;
        // how much of the speed difference to change
        var blend = riderSmoothTime > 0.0f ? 1.0f - Mathf.Exp(-Time.deltaTime / riderSmoothTime) : 1.0f;

        for (var i = riders.Count - 1; i >= 0; i--)
        {
            var rider = riders[i];
            // destroyed or disabled riders never send a collision exit, remove if its not there anymore.
            if (rider.Body == null || !rider.Body.gameObject.activeInHierarchy)
            {
                riders.RemoveAt(i);
                continue;
            }

            // how fast the platform is moving underneath the rider
            var riderPosition = rider.Body.position;
            var carriedPosition = newPosition + turn * (riderPosition - _platformBody.position);
            var platformVelocity = (carriedPosition - riderPosition) / Time.deltaTime;

            if (rider.JustLanded)
            {
                var flatVelocity = new Vector3(platformVelocity.x, 0.0f, platformVelocity.z);
                var alreadyMoving = Vector3.Dot(rider.Body.linearVelocity, flatVelocity.normalized);
                rider.CarriedVelocity = flatVelocity.normalized * Mathf.Clamp(alreadyMoving, 0.0f, flatVelocity.magnitude);
                rider.CarriedVelocity.y = platformVelocity.y;
                rider.JustLanded = false;
            }

            var carriedVelocity = Vector3.Lerp(rider.CarriedVelocity, platformVelocity, blend);
            carriedVelocity.y = platformVelocity.y;
            var change = carriedVelocity - rider.CarriedVelocity;

            // stop the rider's damping from dragging it backwards off the platform
            var damping = Mathf.Min(rider.Body.linearDamping * Time.deltaTime, 0.9f);
            change += carriedVelocity * (damping / (1.0f - damping));

            // only touch the rider when needed, so it can still go to sleep
            if (change.sqrMagnitude > 0.0f) rider.Body.linearVelocity += change;
            rider.CarriedVelocity = carriedVelocity;
        }
    }

    private class Rider
    {
        public Rigidbody Body;
        public Vector3 CarriedVelocity; // how much of the platform's velocity it has been given so far
        public bool JustLanded = true;
    }

    // added to the platform model when the game starts, keeps a list of what is standing on it
    private class RiderTracker : MonoBehaviour
    {
        public readonly List<Rider> Riders = new List<Rider>();

        private void OnCollisionEnter(Collision collision) => TryAdd(collision);
        private void OnCollisionStay(Collision collision) => TryAdd(collision);
        private void OnCollisionExit(Collision collision) => Riders.RemoveAll(rider => rider.Body == collision.rigidbody);

        private void TryAdd(Collision collision)
        {
            var body = collision.rigidbody;
            if (body == null || body.isKinematic) return;
            if (Riders.Exists(rider => rider.Body == body)) return;

            for (var i = 0; i < collision.contactCount; i++)
            {
                // the contact must be underneath, so touching the sides doesn't count
                var up = (body.worldCenterOfMass - collision.GetContact(i).point).normalized;
                if (up.y < 0.5f) continue;
                Riders.Add(new Rider { Body = body });
                return;
            }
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
            Gizmos.DrawWireSphere(GetTargetPosition(i) - platformOffset, nearEnoughDistance);
        }

        // ping pong travels both ways 
        var bothWays = movementType == MovementTypes.PingPong;
        
        for (var i = 0; i < targets.Count - 1; i++)
            DrawPathLine(i, i + 1, Color.yellow, bothWays);

        if (targets.Count > 1)
        {
            if (movementType == MovementTypes.Loop)
                DrawPathLine(targets.Count - 1, 0, Color.yellow, false);
            else if (movementType == MovementTypes.Teleport)
                DrawPathLine(targets.Count - 1, 0, Color.red, false); // red = instant jump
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
        var fromPosition = GetTargetPosition(from) - platformOffset;
        var toPosition = GetTargetPosition(to) - platformOffset;

        Gizmos.color = color;
        Gizmos.DrawLine(fromPosition, toPosition);

        if (bothWays || startForwards) DrawArrowHead(fromPosition, toPosition);
        if (bothWays || !startForwards) DrawArrowHead(toPosition, fromPosition);
    }

    // draws an arrow head part way along the line, with the direction pointing to the to object. 
    private static void DrawArrowHead(Vector3 from, Vector3 to)
    {
        var line = to - from;
        // if its tiny dont show
        if (line.sqrMagnitude < 0.0001f) return;
        
        // draws arrows past the midpoint
        var tip = Vector3.Lerp(from, to, 0.7f);
        var size = Mathf.Min(0.75f, line.magnitude * 0.2f);
        var rotation = Quaternion.LookRotation(line);

        // four lines angled backwards
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(0, 150, 0) * Vector3.forward * size);
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(0, -150, 0) * Vector3.forward * size);
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(150, 0, 0) * Vector3.forward * size);
        Gizmos.DrawRay(tip, rotation * Quaternion.Euler(-150, 0, 0) * Vector3.forward * size);
    }
#endif
}