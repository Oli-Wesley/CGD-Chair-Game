using System;
using System.Collections;
using System.Collections.Generic;
using Interaction;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace Player{
public class PlayerManager : MonoBehaviour
{
    public int playerCount;
    public Color playerColor;
    private SceneInfo _sceneInfo;
    private CinemachineTargetGroup  _targetGroup = null;
    private PlayerInventory _playerInventory = null;
    private PlayerCollisionManager _playerCollisionManager = null;
    [Header("RespawnSettings")]
    [SerializeField] private float respawnInvulnerableTime = 1.6f;
    [SerializeField] private float respawnPulseSpeed = 1f;
    [SerializeField] private LayerMask respawnDontCollideLayerMask;
    [SerializeField] private SphereCollider bodyCollider;
    private bool _isRespawning;
    private float _respawnTimer;

    public int PlayerCount { get; set; }
    private SceneInfo _sceneInfo;
    private CinemachineTargetGroup  _targetGroup = null;
    private InteractionManager _interactionManager = null;
    private PlayerColourHelper _playerColourHelper = null;
    private List<Collider> _playerColliders = new List<Collider>();
    private readonly Collider[] _hits = new Collider[8];
    
    private Coroutine _respawnRoutine;
    
    private readonly Collider[] _overlapResults = new Collider[16];
   
    private void Start()
    {
        transform.name = $"Player: ({PlayerCount})";
        _playerColourHelper = GetComponent<PlayerColourHelper>();
        
        // get all colliders
        GetComponentsInChildren(true, _playerColliders);
    }
    
    public void SpawnPlayer()
    {
        _sceneInfo = GameObject.Find("@ SCENE INFO").GetComponent<SceneInfo>();
        SetPlayerActive(true);
        // spawn at the designated player start spawn points
        var target =  _sceneInfo.GetSpawnLocation(PlayerCount);
        Teleport(target.position, target.rotation);
        
        PlayerInventory playerInv = gameObject.GetComponent<PlayerInventory>();
        playerInv?.ResetInventory();
        playerInv?.SetInventoryPlayerID(playerCount);
        
        gameObject.GetComponent<PlayerController>().reset();
    }
    
    /// <summary>
    /// Enables or Disables the player
    /// </summary>
    /// <param name="active"></param>
    public void SetPlayerActive(bool active)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = active;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = active;

        if (TryGetComponent(out Rigidbody rb))
        {
            if (active)
            {
                rb.isKinematic = false;
            }
            else
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        if (TryGetComponent(out PlayerInput input))
        {
            if (active) input.ActivateInput();
            else input.DeactivateInput(); 
        }

        if (TryGetComponent(out PlayerInventory pi)) pi.enabled = active;
    }
    
    /// <summary>
    /// Gets the score (dropped off rubbish)
    /// </summary>
    /// <returns>int: score</returns>
    public int GetPlayerScore()
    {
        // TODO: this will need changing when we refactor the interaction manager stuff.
        // this is just a nice location to get all the information from the player for UI and the such.
        // keep the function, but just replace how it finds the score.
        if (!_playerInventory) _playerInventory = gameObject.GetComponent<PlayerInventory>();
        return _playerInventory.GetTotalRubbishDroppedOff();

    }

    /// <summary>
    /// get the amount of rubbish the player is holding
    /// </summary>
    /// <returns>int: Total rubbish count the player is holding</returns>
    public int GetPlayerCarrying()
    {
        // TODO: this will need changing when we refactor the interaction manager stuff.
        // this is just a nice location to get all the information from the player for UI and the such.
        // keep the function, but just replace how it finds the score.
        if (!_playerInventory) _playerInventory = gameObject.GetComponent<PlayerInventory>();
        return _playerInventory.GetTotalRubbishCount();
    }
    
    /// <summary>
    /// Respawn player, if spawnInvulnerable is true, it spawns without being able to collide with other players
    /// </summary>
    /// <param name="spawnInvulnerable"></param>
    public void RespawnPlayer(bool spawnInvulnerable = false)
    {
        if (!_targetGroup)
        {
            _targetGroup = GameObject.Find("Target Group").GetComponent<CinemachineTargetGroup>();
        }
        var target = _sceneInfo.GetNearestSpawnPoint(_targetGroup.Transform);
        Teleport(target.position, target.rotation);
        
        if (spawnInvulnerable)
        {
            //start respawn coroutine.
            _respawnTimer = 0f;
        }
        else
        {
            _respawnTimer = respawnInvulnerableTime;
        }
        _playerColourHelper.StartPulsing(respawnPulseSpeed, 0.5f, 0.8f);
        foreach (var collider in _playerColliders)
        {
            collider.excludeLayers = respawnDontCollideLayerMask;
        }
        // don't run two at once if respawned again
        if (_respawnRoutine != null)
        {
            StopCoroutine(_respawnRoutine);   
        }
        _respawnRoutine = StartCoroutine(RespawnInvulnerabilityEnder());
    }

    private IEnumerator RespawnInvulnerabilityEnder()
    {
        // wait untill respawn timer is over, and respawn area is empty
        while (_respawnTimer < respawnInvulnerableTime || !IsRespawnAreaEmpty())
        {
            yield return new WaitForFixedUpdate();;
            _respawnTimer += Time.fixedDeltaTime;
        }

        // stop pulsing, re-enable colliders
        _playerColourHelper.StopPulsing();
        foreach (var collider in _playerColliders)
        {
            collider.excludeLayers &= ~respawnDontCollideLayerMask;
        }
        _respawnRoutine = null;
    }
    
    private void Teleport(Vector3 position, Quaternion rotation)
    {
        if (TryGetComponent(out CharacterController cc))
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
        }
        else if (TryGetComponent(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = position;
            rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }
        else
        {
            transform.SetPositionAndRotation(position, rotation);
        }
    }
    
    // thanks internet!
    private bool IsRespawnAreaEmpty()
    {
        var centre = bodyCollider.bounds.center;
        var radius = bodyCollider.radius * MaxAbs(bodyCollider.transform.lossyScale);

        var count = Physics.OverlapSphereNonAlloc(centre, radius, _hits,
            respawnDontCollideLayerMask, QueryTriggerInteraction.Ignore);

        for (var i = 0; i < count; i++)
        {
            if (_hits[i] != bodyCollider)
                return false;
        }
        return true;
    }
    private static float MaxAbs(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
}
}