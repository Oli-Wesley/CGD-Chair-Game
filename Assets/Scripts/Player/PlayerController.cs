using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player
{


    public enum PushType
    {
        Original,
        Acceleration,
        Adjustable
    };

    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")] // headers for easier navigation
        [SerializeField] float acceleration = 10f;
        [SerializeField] float maxSpeed = 20f;
        [Tooltip("Drag, lower = slidier chair")]
        [SerializeField] float slideDrag = 0.5f;

        [Header("Rotation")]
        [Tooltip("Stick must past this before the chair turns")]
        [SerializeField] float deadzone = 0.2f;
        [SerializeField] float turnSpeed = 6f;

        [Header("Drifting")]
        [SerializeField] float driftAngleMin = 30f;
        [SerializeField] float driftAngleMax = 100f;
        [SerializeField] float driftSpeedMin = 3f;

        [Header("Ground check and tilt")]
        [Tooltip("Max distance to the floor that still counts as grounded")]
        [SerializeField] private float groundCheckDistance = 1.1f;
        [SerializeField] float maxNormalAngle = 30f;
        [SerializeField] float normalSmoothing = 30f;
        [SerializeField] LayerMask groundMask;

        [Header("Push/Dash")]
        // push mode choice
        [SerializeField] private PushType pushType = PushType.Original;

        [Header("Original mode")]
        [Range(20f, 100f)]
        [Tooltip("40f was used for Alpha")]
        [SerializeField] private float pushAmount = 40f;
        [Range(0.2f, 1.5f)]
        [SerializeField] private float pushCooldown = 1f;

        [Header("Acceleration mode")]
        [SerializeField] private float acceleratePushAmount = 10f;
        [Tooltip("Acceleration mode: size of the boost meter")]
        [SerializeField] private float pushMeterMax = 100f;
        [Tooltip("Acceleration mode: meter lost per second while holding push")]
        [SerializeField] private float pushMeterDrainRate = 40f;
        [Tooltip("Acceleration mode: meter regained per second while NOT holding push")]
        [SerializeField] private float pushMeterRegenRate = 15f;

        [Header("Adjustable mode")]
        [Tooltip("Adjustable mode: boost you get from a quick tap / button spam")]
        [Range(2f, 40f)]
        [SerializeField] private float minPushAmount = 10f;
        [Range(200f, 500f)]
        [SerializeField] private float maxPushAmount = 300f;
        [Range(0f, 1f)]
        [Tooltip("Adjustable mode: Here to avoid spamming min boost, on 0f would be too strong")]
        [SerializeField] private float adjustablePushCooldown = 0.6f;
        [Tooltip("Adjustable mode: seconds of holding needed to reach the max boost")]
        [SerializeField] private float maxChargeTime = 1.2f;
        [Tooltip("Adjustable mode: particles emitted on a minimum-charge push")]
        [SerializeField] private int minBurstCount = 5;
        [Tooltip("Adjustable mode: particles emitted on a full-charge push")]
        [SerializeField] private int maxBurstCount = 40;

        [Header("Other")]
        [SerializeField] private float respawnHoldTime = 0.75f;
        [SerializeField] private PlayerStateController _stateController;

        // References set up in Awake()
        private GameObject _characterModel;
        private Rigidbody _rb;
        private PlayerInput _playerInput;
        private PlayerManager _playerManager;
        private InputAction _moveAction;
        private InputAction _pushAction;
        private InputAction _respawnAction;
        private ParticleSystem _driftParticles;
        private ParticleSystem _dashParticles;
        private ParticleSystem _boostParticles;
        private Material _modelMaterial;
        private Color _normalColor;

        // State
        private Vector3 _facingDirection = Vector3.forward; // direction the chair visually faces
        private Vector3 _targetFacing = Vector3.forward;    // last direction the stick was pushed 
        private Vector3 _smoothedUp = Vector3.up;           // used to tilt the model
        private bool _grounded = true;
        private float _nextPushTime;
        private float _respawnHoldTime;

        private Vector3 _movingDirection = Vector3.zero;
        private Vector3 _flatVel = Vector3.zero;

        private bool PushOnCooldown => Time.time < _nextPushTime;

        // for new dash mechanics
        private float _pushMeter;
        private bool _isCharging;
        private float _chargeStartTime;

        // for UI later? // TODO: include UI into the dash mechanic
        public float PushMeter01 => _pushMeter / pushMeterMax;
        public float PushCharge01 => _isCharging ? Mathf.Clamp01((Time.time - _chargeStartTime) / maxChargeTime) : 0f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _playerInput = GetComponent<PlayerInput>();
            _playerManager = GetComponent<PlayerManager>();
            // PLAYER STATE
            _stateController = GetComponent<PlayerStateController>();
        }

        private void Start()
        {
            _characterModel = transform.Find("Player Model").gameObject;

            _driftParticles = _characterModel.transform.Find("DriftParticles").gameObject.GetComponent<ParticleSystem>();
            _dashParticles = _characterModel.transform.Find("DashParticles").gameObject.GetComponent<ParticleSystem>();
            _boostParticles = _characterModel.transform.Find("BoostParticles").gameObject.GetComponent<ParticleSystem>();
            _driftParticles.Stop();
            _dashParticles.Stop();
            _boostParticles.Stop();

            _moveAction = _playerInput.actions["Move"];
            _pushAction = _playerInput.actions["Push"];
            _respawnAction = _playerInput.actions["Respawn"];

            // MeshRenderer on purpose: GetComponentInChildren<Renderer> could grab the particle renderer.
            // Use SkinnedMeshRenderer instead if the chair model is rigged.
            MeshRenderer meshRenderer = _characterModel.GetComponentInChildren<MeshRenderer>();
            if (meshRenderer != null)
            {
                _modelMaterial = meshRenderer.material;
                _normalColor = _modelMaterial.color;
            }

            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _pushMeter = pushMeterMax; // so the meter starts at full
        }

        // Movement Logic
        private void FixedUpdate()
        {
            // if the rigidbody isn't kinematic, the player is disabled by the spawning script, so can just return.
            if (_rb.isKinematic)
            {
                return;
            }

            if (!_grounded)
                return;

            // keep pushing the chair in the input direction
            _rb.AddForce(ReadMoveInput() * acceleration, ForceMode.Acceleration);

            Vector3 vel = _rb.linearVelocity;
            _flatVel = new Vector3(vel.x, 0f, vel.z);

            // slidey drag on the floor plane only (so gravity/falling is unaffected)
            _flatVel *= Mathf.Clamp01(1f - slideDrag * Time.fixedDeltaTime);

            // speed cap
            _flatVel = Vector3.ClampMagnitude(_flatVel, maxSpeed);

            _rb.linearVelocity = new Vector3(_flatVel.x, vel.y, _flatVel.z);
        }

        private void Update()
        {
            // if the rigidbody isnt kinematic, the player is disabled by the spawning script, so can just return.
            if (_rb.isKinematic)
            {
                return;
            }
            UpdateGroundState();

            // input check for _pushAction
            switch (pushType)
            {
                case PushType.Original:
                    if (_pushAction.WasPressedThisFrame())
                    {
                        PushOriginal();
                    }
                    break;
                case PushType.Acceleration:
                    PushAcceleration();
                    break;
                case PushType.Adjustable:
                    PushAdjustable();
                    break;
            }

            UpdateMovementState();
            UpdateFacing();
            UpdateDriftParticles();


            if (_respawnAction.IsPressed() && _respawnHoldTime != -1)
            {
                _respawnHoldTime += Time.deltaTime;
                if (!(_respawnHoldTime >= respawnHoldTime)) return;
                _playerManager.RespawnPlayer();
                _respawnHoldTime = -1;

            }
            else if (_respawnAction.WasReleasedThisFrame())
            {
                _respawnHoldTime = 0;
            }
        }

        private void PushOriginal()
        {
            if (!_grounded || PushOnCooldown)
                return;

            _nextPushTime = Time.time + pushCooldown;
            _dashParticles.Play();
            // PLAYER STATE
            _stateController?.SetState(PlayerStateEnum.ReleaseBoost);

            // Shove the way the chair is facing, along the ground.
            Vector3 pushDirection = Vector3.ProjectOnPlane(_facingDirection, _smoothedUp).normalized;
            _rb.AddForce(pushDirection * pushAmount, ForceMode.Impulse);
        }

        private void PushAcceleration()
        {
            bool holding = _pushAction.IsPressed();
            bool canBoost = holding && _grounded && _pushMeter > 0f;

            if (canBoost)
            {
                _pushMeter = Mathf.Max(0f, _pushMeter - pushMeterDrainRate * Time.deltaTime);
                _nextPushTime = Time.time + pushCooldown;

                if (!_boostParticles.isPlaying) _boostParticles.Play();
                // PLAYER STATE
                _stateController?.SetState(PlayerStateEnum.ReleaseBoost);

                Vector3 pushDirection = Vector3.ProjectOnPlane(_facingDirection, _smoothedUp).normalized;
                _rb.AddForce(pushDirection * acceleratePushAmount, ForceMode.Acceleration);
            }
            else
            {
                // let existing particles fade out instead of vanishing instantly
                if (_boostParticles.isPlaying)
                    _boostParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

                if (!holding)
                    _pushMeter = Mathf.Min(pushMeterMax, _pushMeter + pushMeterRegenRate * Time.deltaTime);
            }
        }

        private void PushAdjustable()
        {
            // Button down: start charging
            if (_pushAction.WasPressedThisFrame() && _grounded)
            {
                _isCharging = true;
                _chargeStartTime = Time.time;
                _stateController?.SetState(PlayerStateEnum.BuildBoost);
            }

            // Button up: release the boost
            if (_isCharging && _pushAction.WasReleasedThisFrame())
            {
                _isCharging = false;

                if (!_grounded || PushOnCooldown)
                    return; // left the ground while charging, cancel

                _nextPushTime = Time.time + adjustablePushCooldown;
                // PLAYER STATE
                _stateController?.SetState(PlayerStateEnum.ReleaseBoost);

                float heldTime = Time.time - _chargeStartTime;
                float t = Mathf.Clamp01(heldTime / maxChargeTime);
                float amount = Mathf.Lerp(minPushAmount, maxPushAmount, t);

                int count = Mathf.RoundToInt(Mathf.Lerp(minBurstCount, maxBurstCount, t));
                _dashParticles.Emit(count);

                Vector3 pushDirection = Vector3.ProjectOnPlane(_facingDirection, _smoothedUp).normalized;
                _rb.AddForce(pushDirection * amount, ForceMode.Impulse);
            }
        }

        private void UpdateMovementState()
        {
            if (_stateController == null)
                return;

            if (!_grounded)
            {
                _stateController.SetState(PlayerStateEnum.Falling);
                return;
            }

            // keep Boosting active while boosting/on push cooldown
            if (PushOnCooldown || (pushType == PushType.Acceleration && _pushAction.IsPressed() && _pushMeter > 0f))
            {
                _stateController.SetState(PlayerStateEnum.ReleaseBoost);
                return;
            }

            Vector3 input = ReadMoveInput();
            if (input.sqrMagnitude <= deadzone * deadzone)
            {
                _stateController.SetState(PlayerStateEnum.Idle);
                return;
            }

            // determine directional movement state relative to facing direction
            Vector3 flatInput = new Vector3(input.x, 0f, input.z).normalized;
            Vector3 flatForward = Vector3.ProjectOnPlane(_facingDirection, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = Vector3.forward;

            float signedAngle = Vector3.SignedAngle(flatForward, flatInput, Vector3.up);
            if (signedAngle < -35f)
                _stateController.SetState(PlayerStateEnum.Left);
            else if (signedAngle > 35f)
                _stateController.SetState(PlayerStateEnum.Right);
            else
                _stateController.SetState(PlayerStateEnum.Forward);
        }

        private Vector3 ReadMoveInput()
        {
            Vector2 input = _moveAction.ReadValue<Vector2>();
            return new Vector3(input.x, 0f, input.y);
        }

        private void UpdateGroundState()
        {
            if (!Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit,
                    groundCheckDistance * 2f, groundMask, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            _grounded = hit.distance <= groundCheckDistance;

            // Very steep slopes are treated as flat so the model doesn't tilt wildly.
            Vector3 normal = Vector3.Angle(hit.normal, Vector3.up) > maxNormalAngle ? Vector3.up : hit.normal;
            _smoothedUp = Vector3.Slerp(_smoothedUp, normal, normalSmoothing * Time.deltaTime);
        }


        // Facing & model
        private void UpdateFacing()
        {
            // Only turn towards the stick when it's past the deadzone, otherwise keep the last facing.
            Vector3 input = ReadMoveInput();
            if (input.sqrMagnitude > deadzone * deadzone)
                _targetFacing = input.normalized;

            _facingDirection = Vector3.Slerp(_facingDirection, _targetFacing, turnSpeed * Time.deltaTime);

            Vector3 forward = Vector3.ProjectOnPlane(_facingDirection, _smoothedUp);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.ProjectOnPlane(_characterModel.transform.forward, _smoothedUp);

            _characterModel.transform.rotation = Quaternion.LookRotation(forward, _smoothedUp);
        }
        // Drifting
        private void UpdateDriftParticles()
        {
            if (!_grounded)
            {
                return;
            }
            _movingDirection = Vector3.ProjectOnPlane(_rb.linearVelocity, _smoothedUp);

            float driftAngle = Vector3.Angle(_movingDirection, _facingDirection);
            if (driftAngle > driftAngleMin && driftAngle < driftAngleMax
                                           && _grounded
                                           && _flatVel.magnitude >= driftSpeedMin)
            {
                _driftParticles.Play();
            }
            else
            {
                _driftParticles.Stop();
            }
        }

        public bool isDashing() //TODO: change to PascalCase
        {
            return PushOnCooldown;
        }

        public void reset()  // TODO: change to PascalCase
        {
            _nextPushTime = Time.time + pushCooldown;
            _driftParticles.Stop();
            _dashParticles.Stop();
            _boostParticles.Stop();
            _rb.angularVelocity = Vector3.zero;
            _rb.linearVelocity = Vector3.zero;
            _stateController?.SetState(PlayerStateEnum.Idle);
        }
    }
}