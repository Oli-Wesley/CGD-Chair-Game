using Interaction;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
    
    public void SpawnPlayer()
    {
        _sceneInfo = GameObject.Find("@ SCENE INFO").GetComponent<SceneInfo>();
        SetPlayerActive(true);
        // spawn at the designated player start spawn points
        var target =  _sceneInfo.GetSpawnLocation(playerCount);
        Teleport(target.position, target.rotation);
        
        PlayerInventory playerInv = gameObject.GetComponent<PlayerInventory>();
        playerInv?.ResetInventory();
        playerInv?.SetInventoryPlayerID(playerCount);
        
        gameObject.GetComponent<PlayerController>().reset();
        
        print("Spawned player (" + playerCount + ")");

    }
    public void RespawnPlayer()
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
        if (killVolume.WillKill(KillVolume.Tags.KillPlayer))
        {
            if (!_playerCollisionManager) 
                _playerCollisionManager= gameObject.GetComponent<PlayerCollisionManager>();
            
            // throw it all (if the kill volume says so)!
            if (killVolume.WillMakePlayerDropItems())
                _playerCollisionManager.ThrowItems(GetPlayerCarrying());
            RespawnPlayer();
            
        }
            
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

    public int GetPlayerScore()
    {
        // TODO: this will need changing when we refactor the interaction manager stuff.
        // this is just a nice location to get all the information from the player for UI and the such.
        // keep the function, but just replace how it finds the score.
        if (!_playerInventory) _playerInventory = gameObject.GetComponent<PlayerInventory>();
        return _playerInventory.GetTotalRubbishDroppedOff();

    }

    public int GetPlayerCarrying()
    {
        // TODO: this will need changing when we refactor the interaction manager stuff.
        // this is just a nice location to get all the information from the player for UI and the such.
        // keep the function, but just replace how it finds the score.
        if (!_playerInventory) _playerInventory = gameObject.GetComponent<PlayerInventory>();
        return _playerInventory.GetTotalRubbishCount();
    }
}
}