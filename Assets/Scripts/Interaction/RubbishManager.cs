using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using InteractionTypes;

namespace  Interaction
{
    public class RubbishManager : MonoBehaviour
    {
        public static RubbishManager Instance { get; private set; }

        [Header("Rubbish Manager Settings")] 
        [SerializeField] [Range(16, 2048)] private int maxRubbishCount = 256;
        [SerializeField] [Range(0, 64)] private int dropOffBuffer = 64;
        
        [SerializeField] GameObject rubbishPrefab;
        [SerializeField] private bool persistBetweenScenes = true;

        [Tooltip("Y Level at which interactables get killed")] 
        [SerializeField] private float killY = -10f;
        
        
        [Header("Player Interaction Settings (Pickup)")]
        [Tooltip("The distance to the player interactables are acted upon")]
        [SerializeField] private float interactionRange = 5f;

        [Tooltip("Scale multiplier when the item reaches the player (0 = invisible, 1 = no shrinking)")]
        [SerializeField] [Range(0f, 1f)] private float minCollectScale = 0.15f;

        [Tooltip("The speed at which the interactables fly towards the player")] 
        [SerializeField] private float flySpeed = 10f;

        [Tooltip("The height of the arc the rubbish follows")] 
        [SerializeField] private float arcHeight = 3f;

        [Tooltip("The distance from the player that the interactables are added to the inventory")] 
        [SerializeField] private float minCollectDistance = 1f;
        
        [Header("Player Interaction Settings (Rejection)")]
        [Tooltip("Horizontal speed applied when an airborne item is rejected")]
        [SerializeField] private float rejectHorizontalForce = 4f;

        [Tooltip("Vertical speed applied when an airborne item is rejected")]
        [SerializeField] private float rejectUpwardForce = 3f;

        #region Variables

        private ObjectPool<GameObject> _pool;
        private readonly Dictionary<GameObject, Interactable> _lookup = new Dictionary<GameObject, Interactable>();

        private readonly List<Interactable> _activeInteractables = new List<Interactable>();
        private readonly Dictionary<Transform, PlayerInventory> _players = new Dictionary<Transform, PlayerInventory>();
        private readonly List<RubbishGrabber> _grabbers = new List<RubbishGrabber>();
        
        private int _poolAllocatedSize;
        private bool _isPrewarming;
        private int _prewarmSize;

        private int _activeDropoffVisualCount;

        #endregion
        
        #region Setup

        private void Awake()
        {
            // Singleton
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (persistBetweenScenes)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }

            if (rubbishPrefab == null)
            {
                Debug.LogError($"{nameof(RubbishManager)}: {nameof(rubbishPrefab)} is not assigned.", this);
                return;
            }

            // Create & Prewarm Pool
            _prewarmSize = Mathf.RoundToInt(maxRubbishCount * 0.2f);
            CreatePool();
            
            // Auto-Register Grabbers
            foreach (var grabber in FindObjectsByType<RubbishGrabber>(FindObjectsSortMode.None))
            {
                if (grabber.isActiveAndEnabled)
                {
                    RegisterGrabber(grabber);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            _pool?.Dispose();
            _lookup.Clear();
            _activeInteractables.Clear();
            _activeDropoffVisualCount = 0;
            _players.Clear();
            _grabbers.Clear();
        }

        #endregion

        #region Interactable Movement

        private void Update()
        {
            if (_activeInteractables.Count == 0) return;

            float radiusSqr = interactionRange * interactionRange;
            float collectSqr = minCollectDistance * minCollectDistance;

            for (int i = _activeInteractables.Count - 1; i >= 0; i--)
            {
                Interactable item = _activeInteractables[i];
                
                if (item.transform.position.y < killY)
                {
                    Despawn(item.gameObject);
                    continue;
                }
                
                if (!item.CanBePickedUp) continue;
                if (_players.Count == 0 && _grabbers.Count == 0) continue;
                
                RubbishType rubbishType = item.GetRubbishType();
                
                Transform nearestPlayer = GetNearestPlayer(
                    item.transform.position,
                    radiusSqr,
                    rubbishType,
                    out PlayerInventory inventory,
                    out float playerDistSqr);

                RubbishGrabber nearestGrabber = GetNearestGrabber(
                    item.transform.position,
                    rubbishType,
                    out float grabberDistSqr
                );
                
                bool useGrabber = nearestGrabber != null && (nearestPlayer == null || grabberDistSqr < playerDistSqr);

                if (nearestPlayer == null && !useGrabber)
                {
                    if (item.IsBeingPulled)
                    {
                        Transform anyPlayer = GetNearestPlayer(
                            item.transform.position,
                            float.MaxValue,
                            rubbishType,
                            out _,
                            out _,
                            ignoreCapacity: true);

                        Vector3 pushOrigin = anyPlayer != null ? anyPlayer.position : item.transform.position;
                        RejectMidAirItem(item, pushOrigin);
                    }

                    continue;
                }
                
                Transform targetTransform = useGrabber ? nearestGrabber.TargetTransform : nearestPlayer;
                float targetDistSqr = useGrabber ? grabberDistSqr : playerDistSqr;
                float activeFlySpeed = useGrabber ? flySpeed * nearestGrabber.PullSpeedMultiplier : flySpeed;
                float activeArcHeight = useGrabber ? nearestGrabber.ArcHeight : arcHeight;
                float activeCollectSqr = useGrabber ? nearestGrabber.ConsumeDistanceSqr : collectSqr;
                
                if (!item.IsBeingPulled)
                {
                    item.IsBeingPulled = true;
                    item.PullStartPos = item.transform.position;
                    item.PullProgress = 0f;
                }

                // Move Towards Player In Arc
                float totalDist = Mathf.Max(0.01f, Vector3.Distance(item.PullStartPos, targetTransform.position));
                item.PullProgress = Mathf.MoveTowards(item.PullProgress, 1f, (activeFlySpeed / totalDist) * Time.deltaTime);

                Vector3 arcPos = Vector3.Lerp(item.PullStartPos, targetTransform.position, item.PullProgress);
                arcPos.y += Mathf.Sin(item.PullProgress * Mathf.PI) * activeArcHeight;
                item.transform.position = arcPos;

                float shrinkT = item.PullProgress * item.PullProgress;
                item.transform.localScale = 
                    Vector3.Lerp(
                        item.InitialScale, 
                        item.InitialScale * minCollectScale, 
                        shrinkT);

                if (item.PullProgress >= 1f || targetDistSqr <= activeCollectSqr)
                {
                    if (useGrabber)
                    {
                        nearestGrabber.NotifyGrabbed(rubbishType);
                        Despawn(item.gameObject);
                    }
                    else if (inventory.AddToInventory(rubbishType))
                    {
                        Despawn(item.gameObject);
                    }
                    else
                    {
                        RejectMidAirItem(item, nearestPlayer.position);
                    }
                }
            }
        }

        private Transform GetNearestPlayer(
            Vector3 itemPos,
            float maxRadiusSqr,
            RubbishType rubbishType,
            out PlayerInventory inventory,
            out float closestDistSqr,
            bool ignoreCapacity = false)
        {
            Transform nearest = null;
            inventory = null;
            closestDistSqr = maxRadiusSqr;

            foreach (var kvp in _players)
            {
                Transform player = kvp.Key;
                PlayerInventory playerInventory = kvp.Value;
                if (player == null || playerInventory == null) continue;

                if (!player.gameObject.activeInHierarchy) continue;
                if (!ignoreCapacity && !playerInventory.CanAdd(rubbishType)) continue;

                float dx = player.position.x - itemPos.x;
                float dz = player.position.z - itemPos.z;
                float distSqr = dx * dx + dz * dz;

                if (distSqr < closestDistSqr)
                {
                    closestDistSqr = distSqr;
                    nearest = player;
                    inventory = kvp.Value;
                }
            }

            return nearest;
        }


        private void RejectMidAirItem(Interactable item, Vector3 playerPos)
        {
            item.IsBeingPulled = false;
            item.PullProgress = 0f;
            item.transform.localScale = item.InitialScale;

            if (item.TryGetComponent<Rigidbody>(out var rb))
            {
                Vector3 awayDir = (item.transform.position - playerPos);
                awayDir.y = 0;
                if (awayDir.sqrMagnitude < 0.001f)
                {
                    awayDir = UnityEngine.Random.insideUnitSphere;
                    awayDir.y = 0;
                }
                awayDir.Normalize();

                rb.linearVelocity = awayDir * rejectHorizontalForce + Vector3.up * rejectUpwardForce;
            }
        }

        private RubbishGrabber GetNearestGrabber(Vector3 itemPos, RubbishType rubbishType, out float closestDistSqr)
        {
            RubbishGrabber nearestGrabber = null;
            closestDistSqr = float.MaxValue;

            for (int i = 0; i < _grabbers.Count; i++)
            {
                RubbishGrabber grabber = _grabbers[i];
                if (grabber == null || !grabber.isActiveAndEnabled) continue;
                if (!grabber.CanAccept(rubbishType)) continue;
                
                Vector3 targetPos = grabber.TargetTransform.position;
                float dx = targetPos.x - itemPos.x;
                float dz = targetPos.z - itemPos.z;
                float distSqr = dx * dx + dz * dz;

                if (distSqr <= grabber.GrabRadiusSqr && distSqr < closestDistSqr)
                {
                    closestDistSqr = distSqr;
                    nearestGrabber = grabber;
                }
            }
            
            return nearestGrabber;
        }
        #endregion

        #region Pool Logic

        private void CreatePool()
        {
            _poolAllocatedSize = maxRubbishCount + dropOffBuffer;
            
            _pool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    GameObject obj = Instantiate(rubbishPrefab, transform);
                    if (obj.TryGetComponent<Interactable>(out var interactable))
                    {
                        _lookup[obj] = interactable;
                    }

                    return obj;
                },
                actionOnGet: obj =>
                {
                    obj.SetActive(true);
                    if (!_isPrewarming && _lookup.TryGetValue(obj, out var interactable))
                    {
                        interactable.OnPoolSpawn();
                    }
                },
                actionOnRelease: obj =>
                {
                    if (!_isPrewarming && _lookup.TryGetValue(obj, out var interactable))
                    {
                        interactable.OnPoolDespawn();
                    }

                    obj.SetActive(false);
                },
                actionOnDestroy: obj =>
                {
                    _lookup.Remove(obj);
                    Destroy(obj);
                },
                collectionCheck: true,
                defaultCapacity: _prewarmSize,
                maxSize: _poolAllocatedSize
            );

            PrewarmPool();
        }

        private void PrewarmPool()
        {
            _isPrewarming = true;
            var temp = new GameObject[_prewarmSize];

            for (int i = 0; i < _prewarmSize; i++)
            {
                temp[i] = _pool.Get();
            }

            for (int i = 0; i < _prewarmSize; i++)
            {
                _pool.Release(temp[i]);
            }

            _isPrewarming = false;
        }

        #endregion

        #region Public API

        /// <summary>
        /// Registers the player and their inventory for interactions
        /// </summary>
        /// <param name="player">The transform of the player</param>
        /// <param name="inventory">The inventory component of the player</param>
        public void RegisterPlayer(Transform player, PlayerInventory inventory)
        {
            if (player != null && inventory != null)
            {
                _players[player] = inventory;
            }
        }

        /// <summary>
        /// Registers the player and their inventory
        /// </summary>
        /// <param name="player">The transform of the player</param>
        public void UnregisterPlayer(Transform player)
        {
            if (player != null)
            {
                _players.Remove(player);
            }
        }

        /// <summary>
        /// Register a new grabber
        /// This shouldn't really be called outside of the RubbishGrabber comp
        /// </summary>
        /// <param name="grabber">Grabber to register</param>
        public void RegisterGrabber(RubbishGrabber grabber)
        {
            if (grabber != null && !_grabbers.Contains(grabber))
            {
                _grabbers.Add(grabber);
            }
        }
        
        /// <summary>
        /// Unregisters a  grabber
        /// This shouldn't really be called outside of the RubbishGrabber comp
        /// </summary>
        /// <param name="grabber">Grabber to unregister</param>
        public void UnregisterGrabber(RubbishGrabber grabber)
        {
            if (grabber != null)
            {
                _grabbers.Remove(grabber);
            }
        }
        
        /// <summary>
        /// Spawns rubbish from the pool
        /// </summary>
        /// <param name="position">Position to spawn the rubbish</param>
        /// <param name="rotation">Rotation to spawn the rubbish</param>
        /// <param name="type">Type of rubbish to spawn</param>
        /// <param name="isDropoffVisual">Is it being used for drop off (this should almost always be false)</param>
        /// <returns>The Object Spawned</returns>
        public GameObject Spawn(Vector3 position, Quaternion rotation, RubbishType type, bool isDropoffVisual = false)
        {
            if (!isDropoffVisual)
            {
                int activeWorldCount = _activeInteractables.Count - _activeDropoffVisualCount;

                if (activeWorldCount >= maxRubbishCount)
                {
                    // Recycle oldest item
                    for (int i = 0; i < _activeInteractables.Count; i++)
                    {
                        Interactable candidate = _activeInteractables[i];
                        if (!candidate.IsDropoffVisual && !candidate.IsBeingPulled)
                        {
                            Despawn(candidate.gameObject);
                            break;
                        }
                    }
                    
                    if (_activeInteractables.Count - _activeDropoffVisualCount >= maxRubbishCount)
                    {
                        return null;
                    }
                }
            }
            GameObject obj = _pool.Get();
            obj.transform.SetPositionAndRotation(position, rotation);

            if (_lookup.TryGetValue(obj, out var interactable))
            {
                interactable.IsDropoffVisual = isDropoffVisual;
                if (isDropoffVisual)
                {
                    _activeDropoffVisualCount++;
                }

                interactable.SetType(type);
                _activeInteractables.Add(interactable);
            }

            return obj;
        }

        /// <summary>
        /// Despawns rubbish back into pool
        /// </summary>
        /// <param name="obj">Object to despawn</param>
        public void Despawn(GameObject obj)
        {
            if (obj == null || !obj.activeSelf) return;

            if (_lookup.TryGetValue(obj, out var interactable))
            {
                if (interactable.IsDropoffVisual)
                {
                    _activeDropoffVisualCount = Mathf.Max(0, _activeDropoffVisualCount - 1);
                    interactable.IsDropoffVisual = false;
                }
                
                int index = _activeInteractables.IndexOf(interactable);
                if (index >= 0)
                {
                    int last = _activeInteractables.Count - 1;
                    _activeInteractables[index] = _activeInteractables[last];
                    _activeInteractables.RemoveAt(last);
                }
            }

            _pool.Release(obj);
        }

        /// <summary>
        /// Despawns all the rubbish and resets the pool
        /// </summary>
        public void DespawnAll()
        {
            for (int i = _activeInteractables.Count - 1; i >= 0; i--)
            {
                Interactable interactable = _activeInteractables[i];
                if (interactable != null && interactable.gameObject.activeSelf)
                {
                    _pool.Release(interactable.gameObject);
                }
            }

            _activeInteractables.Clear();
            _activeDropoffVisualCount = 0;
        }

        /// <summary>
        /// Returns the interactable component of the input object
        /// </summary>
        /// <param name="hitObject">Object to get comp of</param>
        /// <param name="interactable">OUT inventory component</param>
        /// <returns>bool - Was it successful</returns>
        public bool TryGetInteractable(GameObject hitObject, out Interactable interactable)
        {
            if (hitObject != null && hitObject.activeInHierarchy && _lookup.TryGetValue(hitObject, out interactable))
            {
                return true;
            }

            interactable = null;
            return false;
        }

        /// <summary>
        /// Returns the standard pool cap
        /// </summary>
        /// <returns>int</returns>
        public int GetPoolCap() => maxRubbishCount;
        
        /// <summary>
        /// Returns the standard pool cap + drop off buffer
        /// </summary>
        /// <returns>int</returns>
        public int GetAbsolutePoolCap() => maxRubbishCount + dropOffBuffer;


        /// <summary>
        /// Returns the current number of pickupable items in the world
        /// </summary>
        /// <returns></returns>
        public int GetCurrentlyActiveRubbish() => _activeInteractables.Count - _activeDropoffVisualCount;
        
        /// <summary>
        /// Sets the pool cap
        /// This SHOULD NOT be called during gameplay
        /// </summary>
        /// <param name="cap">New Cap</param>
        /// <param name="despawnExcess">Should the excess over the new cap be despawned</param>
        public void SetPoolCap(int cap, bool despawnExcess = true)
        {
            maxRubbishCount = Mathf.Clamp(cap, 16, 2048);
            _prewarmSize = Mathf.RoundToInt(maxRubbishCount * 0.2f);

            if (despawnExcess)
            {
                for (int i = 0; i < _activeInteractables.Count && (_activeInteractables.Count - _activeDropoffVisualCount) > maxRubbishCount; i++)
                {
                    Interactable candidate = _activeInteractables[i];
                    if (!candidate.IsDropoffVisual && !candidate.IsBeingPulled)
                    {
                        Despawn(candidate.gameObject);
                        i--;
                    }
                }
            }
            
            int requriredPoolSize = maxRubbishCount + dropOffBuffer;
            if (_pool == null || requriredPoolSize > _poolAllocatedSize)
            {
                if (_activeInteractables.Count == 0)
                {
                    _pool?.Dispose();
                    CreatePool();
                }
            }
        }

        #endregion

    }
}
