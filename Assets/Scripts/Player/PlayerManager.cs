using System;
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
    [Header("RespawnSettings")]
    [SerializeField] private float respawnInvulnerableTime = 1.6f;
    [SerializeField] private float respawnPulseSpeed = 0.2f;
    [SerializeField] private LayerMask respawnDontCollideLayerMask;
    private bool _isRespawning;
    private float _respawnTime;

    public int PlayerCount { get; set; }

    private Color _playerColor; 
    public Color PlayerColor   
    {
        get { return _playerColor; }  
        set
        {
            _playerColor = value;
            #if  UNITY_EDITOR 
                EditorApplication.RepaintHierarchyWindow();
            #endif
        }  
    }
    
    private SceneInfo _sceneInfo;
    private CinemachineTargetGroup  _targetGroup = null;
    private InteractionManager _interactionManager = null;
    private PlayerCollisionManager _playerCollisionManager = null;
    // used to color the chair!
    private PlayerColourHelper _playerColourHelper = null;
    
    private List<Collider> _playerColliders = new List<Collider>();
    
    private void Start()
    {
        transform.name = $"Player: ({PlayerCount})";
        _playerColourHelper = GetComponent<PlayerColourHelper>();
        
        // get all colliders
        GetComponentsInChildren(true, _playerColliders);

        _playerColourHelper.BackColor = _playerColor;
        _playerColourHelper.SeatColor = _playerColor;
        _playerColourHelper.BeanColor = _playerColor;
    }
    
    public void SpawnPlayer()
    {
        _sceneInfo = GameObject.Find("@ SCENE INFO").GetComponent<SceneInfo>();
        SetPlayerActive(true);
        // spawn at the designated player start spawn points
        var target =  _sceneInfo.GetSpawnLocation(PlayerCount);
        Teleport(target.position, target.rotation);
        gameObject.GetComponent<InteractionManager>().resetInventory();
        gameObject.GetComponent<PlayerController>().reset();
        
        print("Spawned player (" + PlayerCount + ")");
    }
    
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

        if (TryGetComponent(out InteractionManager im)) im.enabled = active;
    }

    public int GetPlayerScore()
    {
        //TODO: this will need changing when we refactor the interaction manager stuff. this is just a nice location to get all the information from the player for UI and the such.
        //keep the function, but just replace how it finds the score.
        if (!_interactionManager) _interactionManager = gameObject.GetComponent<InteractionManager>();
        return _interactionManager.GetTotalRubbishDroppedOff();
    }

    public int GetPlayerCarrying()
    {
        //TODO: this will need changing when we refactor the interaction manager stuff. this is just a nice location to get all the information from the player for UI and the such.
        //keep the function, but just replace how it finds the score.
        if (!_interactionManager) _interactionManager = gameObject.GetComponent<InteractionManager>();
        return _interactionManager.GetRubbishCount();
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
    }
    
    private void OnTriggerEnter(Collider collider)
    {
        var killVolume = collider.gameObject.GetComponent<KillVolume>();
        if (killVolume == null)
            return;
        if (!killVolume.WillKill(KillVolume.Tags.KillPlayer)) return;
        if (!_playerCollisionManager) 
            _playerCollisionManager= gameObject.GetComponent<PlayerCollisionManager>();
            
        // throw it all (if the kill volume says so)!
        if (killVolume.WillMakePlayerDropItems())
            _playerCollisionManager.ThrowItems(GetPlayerCarrying());
        RespawnPlayer();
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
    
    
    
    // Colors this object's row in the Hierarchy window, runs when EditorApplication.RepaintHierarchyWindow(); happens
    // only happens if in editor
#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void HookHierarchy()
    {
        EditorApplication.hierarchyWindowItemOnGUI += (id, rect) =>
        {
            var gameObject = EditorUtility.EntityIdToObject(id) as GameObject;
            if (gameObject == null || !gameObject.TryGetComponent(out PlayerManager playerManager)) return;

            EditorGUI.DrawRect(rect, playerManager.PlayerColor);
            EditorGUI.LabelField(rect, gameObject.name, new GUIStyle(EditorStyles.label)
            {
                normal = { textColor = Color.black },
                fontStyle = FontStyle.Bold
            });
        };
    }
#endif
    
   
}
}