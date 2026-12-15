using System.Collections.Generic;
using UnityEngine;
using InteractionTypes;

namespace Interaction
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class Interactable : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RubbishVisualConfig rubbishVisualConfig;
        [SerializeField] private Transform modelParent;
        [SerializeField] private RubbishType initialRubbishType = RubbishType.NONE;

        #region Variables

        private static readonly Dictionary<RubbishType, Queue<GameObject>> _modelPools =
            new Dictionary<RubbishType, Queue<GameObject>>();
        
        private static Transform _poolRoot;
        private const int MAX_POOL_PER_TYPE = 16;
        
        private Rigidbody _rigidbody;
        private GameObject _activeModel;
        private RubbishType _activeType;
        private bool _hasActiveModel;
        
        public bool CanBePickedUp { get; set; }
        
        // Movement Flare Vars
        private bool _isBeingPulled;
        
        public bool IsBeingPulled
        {
            get => _isBeingPulled;
            set
            {
                if (_isBeingPulled == value) return;
                _isBeingPulled = value;

                if (_rigidbody != null)
                {
                    _rigidbody.isKinematic = value;
                    if (!value)
                    {
                        _rigidbody.linearVelocity = Vector3.zero;
                        _rigidbody.angularVelocity = Vector3.zero;
                    }
                }
            }
        }
        public Vector3 PullStartPos { get; set; }
        public float PullProgress { get; set; }
        public Vector3 InitialScale { get; private set; }
        public bool IsDropoffVisual = false;
        
        #endregion

        #region Setup

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            InitialScale = transform.localScale;
            
            EnsurePoolRoot();

            if (modelParent == null)
            {
                GameObject slot = new GameObject("ModelSlot");
                slot.transform.SetParent(transform, false);
                modelParent = slot.transform;
            }
        }

        private static void EnsurePoolRoot()
        {
            if (_poolRoot != null) return;

            GameObject rootObj = new GameObject("!! RubbishModelPool");
            DontDestroyOnLoad(rootObj);
            _poolRoot = rootObj.transform;
        }

        private void Start()
        {
            if (!_hasActiveModel && initialRubbishType != RubbishType.NONE)
            {
                SetType(initialRubbishType);
                CanBePickedUp = true;
            }
        }
        
        private void OnDisable()
        {
            ReleaseCurrentModel();
            CanBePickedUp = false;
        }
        #endregion

        #region Trigger Handlers

        private void OnTriggerEnter(Collider other)
        { 
            // Kill Volume
            if (other.TryGetComponent<KillVolume>(out var killVolume) && 
                killVolume.WillKill(KillVolume.Tags.KillRubbish))
            {
                RubbishManager.Instance?.Despawn(gameObject);
                CanBePickedUp = false;
            }
        }

        #endregion

        #region Pool Funcs

        public void OnPoolSpawn()
        {
            IsBeingPulled = false;
            PullProgress = 0f;
            transform.localScale = InitialScale;
            CanBePickedUp = true;
            IsDropoffVisual = false;
            
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = false;
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }
        }

        public void OnPoolDespawn()
        {
            CanBePickedUp = false;
            IsBeingPulled = false;
            PullProgress = 0f;
            ReleaseCurrentModel();
            transform.localScale = InitialScale;
        }

        #endregion
        
        #region Polymorphic Model Logic
        
        private void ReleaseCurrentModel()
        {
            if (!_hasActiveModel || _activeModel == null) return;

            if (!_modelPools.TryGetValue(_activeType, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                _modelPools[_activeType] = queue;
            }

            if (queue.Count >= MAX_POOL_PER_TYPE)
            {
                Destroy(_activeModel);
            }
            else
            {
                _activeModel.SetActive(false);
                _activeModel.transform.SetParent(_poolRoot, false);
                queue.Enqueue(_activeModel);
            }
            
            _activeModel = null;
            _activeType = RubbishType.NONE;
            _hasActiveModel = false;
        }
        
        private static GameObject GetFromPool(RubbishType type, GameObject prefab)
        {
            if (_modelPools.TryGetValue(type, out Queue<GameObject> queue) && queue.Count > 0)
            {
                GameObject pooled = queue.Dequeue();
                if (pooled != null)
                {
                    return pooled;
                }
            }

            return Instantiate(prefab, _poolRoot);
        }
        
        #endregion
        
        #region Setters & Getters

        public RubbishType GetRubbishType() => _activeType;
        
        public void SetType(RubbishType rubbishType)
        {
            if (_hasActiveModel && _activeType == rubbishType) return;

            ReleaseCurrentModel();
            
            if (rubbishVisualConfig == null || !rubbishVisualConfig.TryGetDefinition(rubbishType, out RubbishModelEntry def))
                return;

            if (def.model == null)
                return;
            
            GameObject instance = GetFromPool(rubbishType, def.model);
            instance.transform.SetParent(modelParent, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = def.localScale;
            instance.SetActive(true);

            _activeModel = instance;
            _activeType = rubbishType;
            _hasActiveModel = true;
            CanBePickedUp = true;
        }
        
        #endregion
        
    }
}


