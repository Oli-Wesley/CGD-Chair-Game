using System.Collections.Generic;
using Interaction;
using Player;
using UnityEngine;

public class PlayerCollisionManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("This player's inventory (auto-found on this object if left empty)")]
    [SerializeField] private PlayerInventory playerInventory;

    [Tooltip("Spawner used to throw rubbish out of this player (auto-found in children if left empty)")]
    [SerializeField] private InteractableSpawner dropSpawner;
    
    [Header("Settings")]
    [Tooltip("How much rubbish this player drops when hit")]
    [SerializeField] private int removalAmount = 10;
    
    [Tooltip("Seconds before this player can drop rubbish again (stops one bump firing several times)")]
    [SerializeField] private float hitCooldown = 1f;
    
    [Header("Particles")]
    [SerializeField] private ParticleSystem slowCollisionParticlesPrefab;
    [SerializeField] private ParticleSystem dashCollisionParticlesPrefab;
    [Tooltip("Maximum amount of collision particles a player can create")]
    [SerializeField] private int poolSize = 5;
    
    private ParticlePool _slowColPool;
    private ParticlePool _dashColPool;
    
    private float _lastHitTime = -999f;
    
    private PlayerManager playerManager;

    private void Awake()
    {
        if (!playerInventory) playerInventory = GetComponent<PlayerInventory>();
        if (!dropSpawner) dropSpawner = GetComponentInChildren<InteractableSpawner>();

        if (!playerInventory) Debug.LogError($"[PlayerCollisionManager ({name})] No PlayerInventory found");
        if (!dropSpawner) Debug.LogError($"[PlayerCollisionManager ({name})] No InteractableSpawner found");
        if (!interactionManager) Debug.LogError($"[PlayerCollisionManager ({name})] No InteractionManager found");
        if (!dropSpawner) Debug.LogError($"[PlayerCollisionManager ({name})] No IInteractableSpawner found");
        if (!playerManager) playerManager = GetComponent<PlayerManager>();
    }

    private void Start()
    {
        var poolTransform = GameObject.Find("@ ParticlePool");
        _slowColPool = new ParticlePool(slowCollisionParticlesPrefab, poolSize, poolTransform);
        _dashColPool = new ParticlePool(dashCollisionParticlesPrefab, poolSize, poolTransform);
    }
    
    private void OnDestroy()
    {
        _slowColPool?.Destroy();
        _dashColPool?.Destroy();
    }

    private void OnCollisionEnter(Collision other)
    {
        // check for player tag
        if (!other.gameObject.CompareTag("Player")) return;
        
        // normal collision
        Vector3 hitPos = other.GetContact(0).point;
        _slowColPool.Play(hitPos);
        
        if (Time.time - _lastHitTime < hitCooldown) return;

        
        if (!playerInventory || !dropSpawner) return;
        
        // only drop things if the other player is dashing.
        if (!other.gameObject.GetComponent<PlayerController>().isDashing()) return;

        // dash collision
        _dashColPool.Play(hitPos);
        
        _lastHitTime = Time.time;
        
        ThrowItems(removalAmount);

    }
    
    // Collider kill volume
    private void OnTriggerEnter(Collider collider)
    {
        var killVolume = collider.gameObject.GetComponent<KillVolume>();
        // If other Trigger is Kill volume
        if (killVolume){
            if (!killVolume.WillKill(KillVolume.Tags.KillPlayer)) return;
            // throw it all (if the kill volume says so)!
            if (killVolume.WillMakePlayerDropItems())
                ThrowItems(playerManager.GetPlayerCarrying());
            // respawn player with invulnerability. 
            playerManager.RespawnPlayer(true);
        }
    }

    public void ThrowItems(int itemCount)
    {
        var dropped = playerInventory.RemoveRandomFromInventory(itemCount);
        
        if (dropped.Count > 0) dropSpawner.SpawnSpecificRubbish(dropped, true);
    }
}