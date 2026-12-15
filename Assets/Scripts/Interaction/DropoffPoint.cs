using System;
using System.Collections.Generic;
using UnityEngine;
using InteractionTypes;

namespace Interaction
{
    [RequireComponent(typeof(Collider))]
    public class DropoffPoint : MonoBehaviour
    {
        [Header("Drop Off Point Settings")]
        [Tooltip("The type of rubbish that can be dropped off here")]
        public RubbishType acceptedType;
    
        [Tooltip("The size of the drop off area")]
        public Vector3 zoneSize;

        [Header("Particles")]
        
        [Tooltip("Should this bin emit particles when an item is dropped off?")]
        [SerializeField] private bool useParticles = true;
        
        [Tooltip("The particles to emit")]
        [SerializeField] private ParticleSystem rubbishDropOffParticles;
        
        [Tooltip("Amount of particle emitters to have in the pool. (Recommend to leave at 2-4)")]
        [SerializeField] [Range(0, 8)] private int rubbishDropOffParticleCount = 2;
        
        [Tooltip("The parent for the particle pool. (Auto created if null)")]
        [SerializeField] private GameObject rubbishDropOffParticleParent;
        
        [Header("Visual Flight Settings")]
        [Tooltip("The speed items fly towards the bin")]
        [SerializeField] private float flySpeed = 12f;
        
        [Tooltip("Height of the arc that items take when flying towards the bin")]
        [SerializeField] private float arcHeight = 2f;
        
        [Tooltip("How high above the player should items spawn")]
        [SerializeField] private float spawnHeightOffset = 1.5f;
        
        [Tooltip("Distance to the bin that they count as 'dropped off'")]
        [SerializeField] [Min(0.15f)] private float arriveDistance = 0.25f;
        
        [Tooltip("Scale multiplier when the item reaches the bin (0 = invisible, 1 = no shrinking)")]
        [SerializeField] [Range(0f, 1f)] private float minArriveScale = 0.2f;
        
        [Header("Stream & Speed Ramp Settings")]
        [Tooltip("Base time in seconds between launching each item")]
        [SerializeField] private float dropInterval = 0.08f;

        [Tooltip("Seconds standing in the zone to reach max drop-off speed")]
        [SerializeField] private float rampDuration = 1.2f;

        [Tooltip("Speed multiplier once fully ramped up")]
        [SerializeField] private float maxRampMultiplier = 3f;

        [Tooltip("Caps simultaneous visuals for huge inventory dumps")]
        [SerializeField] [Min(1)] private int maxVisualsPerDump = 20;
        
        #region Events

        /// <summary>
        /// Event called whenever the player enters a drop off point.
        /// Passes the DropoffPoint object and player ID
        /// </summary>
        public static event Action<DropoffPoint, int> OnDropOffPointEntered;
    
        /// <summary>
        /// Event called whenever a player exits a drop off point
        /// Passes the DropoffPoint object and player ID
        /// </summary>
        public static event Action<DropoffPoint, int> OnDropOffPointExited;
        
        public static event Action<RubbishType, int> OnRubbishDroppedOff;

        #endregion

        #region Helper Classes

        private class FlyingItem
        {
            public GameObject visual;
            public Vector3 startPos;
            public Vector3 initialScale;
            public float progress;
            public int itemCount;
        }
        
        private class ActiveDropOff
        {
            public PlayerInventory inventory;
            public Transform playerTransform;
            public float spawnTimer;
            public float timeInZone;
            public int pendingItemsInFlight;
            public bool isPlayerInZone = true;
            public readonly List<FlyingItem> inFlight = new();
        }

        #endregion

        #region Variables

        private readonly Dictionary<PlayerInventory, ActiveDropOff> _playersInZone = new Dictionary<PlayerInventory, ActiveDropOff>();
        private readonly List<PlayerInventory> _sessionToRemove = new List<PlayerInventory>();

        private ParticlePool _dropOffParticlePool;

        #endregion

        #region Setup
        
        private void Awake() => UpdateZoneSize();
        private void OnValidate() => UpdateZoneSize();

        private void Start()
        {
            if (!useParticles) return;
            
            if (rubbishDropOffParticleParent == null)
            {
                GameObject pool = new GameObject("!! ParticlePool");
                pool.transform.SetParent(transform, false);
                pool.transform.localPosition = new Vector3(0f, 1f, 0f);
                
                rubbishDropOffParticleParent = pool;
            }
            _dropOffParticlePool = new ParticlePool(rubbishDropOffParticles, rubbishDropOffParticleCount, rubbishDropOffParticleParent);
        }

        private void OnDisable()
        {
            foreach (var kvp in _playersInZone)
            {
                CancelActiveVisual(kvp.Value);
            }
            _playersInZone.Clear();
        }

        #endregion
        
        #region Trigger Detection

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            if (!other.TryGetComponent<PlayerInventory>(out var playerInventory))
            {
                Debug.LogError("[DropoffPoint] PlayerInventory not found on player", other);
                return;
            } 
            
            OnDropOffPointEntered?.Invoke(this, playerInventory.GetInventoryPlayerID());

            if (_playersInZone.TryGetValue(playerInventory, out var existingSession))
            {
                existingSession.isPlayerInZone = true;
                existingSession.playerTransform = other.transform;
            }

            if (!_playersInZone.ContainsKey(playerInventory))
            {
                _playersInZone[playerInventory] = new ActiveDropOff
                {
                    inventory = playerInventory,
                    playerTransform = other.transform,
                    spawnTimer = 0f,
                    timeInZone = 0f,
                    isPlayerInZone = true
                };
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            
            if (other.TryGetComponent<PlayerInventory>(out var playerInventory))
            {
                if (_playersInZone.TryGetValue(playerInventory, out var session))
                {
                    session.isPlayerInZone = false;
                }
                OnDropOffPointExited?.Invoke(this, playerInventory.GetInventoryPlayerID());
            }
            else
            {
                Debug.LogError("[DropoffPoint] PlayerInventory not found in player");
                return;
            }
        }
        
        #endregion

        #region Update

        private void Update()
        {
            if (_playersInZone.Count == 0) return;
            
            float arriveSqr = arriveDistance * arriveDistance;
            Vector3 binPos = transform.position;
            _sessionToRemove.Clear();

            foreach (var kvp in _playersInZone)
            {
                ActiveDropOff session = kvp.Value;

                if (session.inventory == null || (session.isPlayerInZone && session.playerTransform == null))
                {
                    CancelActiveVisual(session);
                    _sessionToRemove.Add(kvp.Key);
                    continue;
                }

                int totalInInventory = session.inventory.GetRubbishCountForType(acceptedType);

                int availableToLaunch = session.isPlayerInZone
                    ? totalInInventory - session.pendingItemsInFlight
                    : 0;
                
                // Count time in zone
                if (availableToLaunch > 0 || session.inFlight.Count > 0)
                {
                    session.timeInZone += Time.deltaTime;
                }
                else
                {
                    session.timeInZone = 0f;
                    session.spawnTimer = 0f;
                    if (!session.isPlayerInZone)
                    {
                        _sessionToRemove.Add(kvp.Key);
                    }
                    continue;
                }
                
                // Speed ramp
                float rampT = rampDuration > 0f ? Mathf.Clamp01(session.timeInZone / rampDuration) : 1f;
                float rampMultiplier = Mathf.Lerp(1f, maxRampMultiplier, rampT);
                
                // New visual spawning
                session.spawnTimer -= Time.deltaTime;
                if (session.spawnTimer <= 0f && availableToLaunch > 0)
                {
                    int batchSize = Mathf.Max(1, Mathf.CeilToInt((float)availableToLaunch / maxVisualsPerDump));
                    batchSize = Mathf.Min(batchSize, availableToLaunch);
                    
                    SpawnVisualForSession(session, batchSize);
                    session.spawnTimer = dropInterval / rampMultiplier;
                }
                
                // Update current flying
                float currentFlySpeed = flySpeed * Mathf.Lerp(1f, 1.5f, rampT);

                bool itemCompletedThisFrame = false;
                for (int i = session.inFlight.Count - 1; i >= 0; i--)
                {
                    FlyingItem flight = session.inFlight[i];
                    if (flight.visual == null)
                    {
                        session.pendingItemsInFlight = Mathf.Max(0, session.pendingItemsInFlight - flight.itemCount);
                        session.inFlight.RemoveAt(i);
                        itemCompletedThisFrame = true;
                        continue;
                    }

                    float totalDist = Mathf.Max(0.01f, Vector3.Distance(flight.startPos, binPos));
                    flight.progress = Mathf.MoveTowards(flight.progress, 1f,
                        (currentFlySpeed / totalDist) * Time.deltaTime);

                    Vector3 arcPos = Vector3.Lerp(flight.startPos, binPos, flight.progress);
                    arcPos.y += Mathf.Sin(flight.progress * Mathf.PI) * arcHeight;
                    flight.visual.transform.position = arcPos;

                    float shrinkT = flight.progress * flight.progress;
                    flight.visual.transform.localScale = Vector3.Lerp(
                        flight.initialScale,
                        flight.initialScale * minArriveScale,
                        shrinkT
                    );
                    
                    // Drop off
                    if (flight.progress >= 1f || (arcPos - binPos).sqrMagnitude <= arriveSqr)
                    {
                        RubbishManager.Instance?.Despawn(flight.visual);
                        session.pendingItemsInFlight = Mathf.Max(0, session.pendingItemsInFlight - flight.itemCount);
                        session.inFlight.RemoveAt(i);
                        itemCompletedThisFrame = true;

                        if (session.inventory.DropOffItem(acceptedType, flight.itemCount))
                        {
                            int playerID = session.inventory.GetInventoryPlayerID();
                            for (int n = 0; n < flight.itemCount; n++)
                            {
                                OnRubbishDroppedOff?.Invoke(acceptedType, playerID);
                            }
                        }
                    }
                }

                if (itemCompletedThisFrame && session.inFlight.Count == 0 && availableToLaunch <= 0 && useParticles)
                {
                    _dropOffParticlePool.Play(rubbishDropOffParticleParent.transform.position);
                }

                if (!session.isPlayerInZone && session.inFlight.Count == 0)
                {
                    _sessionToRemove.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _sessionToRemove.Count; i++)
            {
                _playersInZone.Remove(_sessionToRemove[i]);
            }
        }

        #endregion
        
        #region Helpers
        
        private void UpdateZoneSize()
        {
            BoxCollider col = transform.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.size = zoneSize;
                col.isTrigger = true;
            }
        }

        private void SpawnVisualForSession(ActiveDropOff session, int batchSize)
        {
            if (RubbishManager.Instance == null) return;
            
            Vector3 spawnPos = session.playerTransform.position + Vector3.up * spawnHeightOffset;
            GameObject obj = RubbishManager.Instance.Spawn(spawnPos, Quaternion.identity, acceptedType, true);
            if (obj == null) return;
            
            Vector3 initialScale = obj.transform.localScale;
            if (RubbishManager.Instance.TryGetInteractable(obj, out var interactable))
            {
                interactable.CanBePickedUp = false;
                interactable.IsBeingPulled = true;
                initialScale = interactable.InitialScale;
            }
            
            session.pendingItemsInFlight += batchSize;
            session.inFlight.Add(new FlyingItem
            {
                visual = obj,
                startPos = spawnPos,
                initialScale = initialScale,
                progress = 0f,
                itemCount = batchSize
            });
        }
        
        private void CancelActiveVisual(ActiveDropOff session)
        {
            for (int i = session.inFlight.Count - 1; i >= 0; i--)
            {
                if (session.inFlight[i].visual != null)
                {
                    RubbishManager.Instance?.Despawn(session.inFlight[i].visual);
                }
            }

            session.inFlight.Clear();
            session.pendingItemsInFlight = 0;
        }
        #endregion
        
    }
}

