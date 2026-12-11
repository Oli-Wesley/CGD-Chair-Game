using System;
using InteractionTypes;
using UnityEngine;
using System.Collections.Generic;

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

        private GameObject _activeModel;
        private RubbishType _activeType;
        private bool _hasActiveModel;
        
        public bool IsBeingPulled { get; set; }
        public Vector3 PullStartPos { get; set; }
        public float PullProgress { get; set; }
        
        #endregion

        #region Setup

        private void Awake()
        {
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
            _poolRoot = rootObj.transform;
        }

        private void Start()
        {
            if (initialRubbishType != RubbishType.NONE) SetType(initialRubbishType);
        }
        
        private void OnDisable()
        {
            ReleaseCurrentModel();
        }
        #endregion

        #region Trigger Handlers

        private void OnTriggerEnter(Collider other)
        { 
            // Kill Volume
            var killVolume = other.gameObject.GetComponent<KillVolume>();
            
            if (killVolume == null)
                return;
            if (killVolume.WillKill(KillVolume.Tags.KillRubbish))
                RubbishManager.Instance?.Despawn(this.gameObject);
        }

        #endregion

        #region Pool Funcs

        public void OnPoolSpawn()
        {
            IsBeingPulled = false;
            PullProgress = 0f;
            SetType(initialRubbishType);
        }

        public void OnPoolDespawn()
        {
            ReleaseCurrentModel();
        }

        #endregion

        #region Polymorphic Model Logic
        
        private void ReleaseCurrentModel()
        {
            if (!_hasActiveModel || _activeModel == null) return;
            
            _activeModel.SetActive(false);
            _activeModel.transform.SetParent(_poolRoot, false);
            
            if (!_modelPools.TryGetValue(_activeType, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                _modelPools[_activeType] = queue;
            }

            queue.Enqueue(_activeModel);
            _activeModel = null;
            _hasActiveModel = false;
        }
        
        private static GameObject GetFromPool(RubbishType type, GameObject prefab)
        {
            if (_modelPools.TryGetValue(type, out Queue<GameObject> queue) && queue.Count > 0)
            {
                GameObject pooled = queue.Dequeue();
                if (pooled != null)
                    return pooled;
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
        }
        
        #endregion
        
    }
}


