using System;
using System.Collections.Generic;
using Interaction;
using InteractionTypes;
using UnityEngine;
using UnityEngine.Pool;

public class RubbishManager : MonoBehaviour
{
    public static RubbishManager Instance { get; private set; }

    [Header("Rubbish Manager Settings")] 
    [SerializeField][Range(16, 2048)] private int maxRubbishCount = 256;
    [SerializeField] GameObject rubbishPrefab;
    [SerializeField] private bool persistBetweenScenes = true;

    #region Variables

    private ObjectPool<GameObject> _pool;
    private Dictionary<GameObject, Interactable> _lookup = new Dictionary<GameObject, Interactable>();
    private bool _isPrewarming;
    private int _prewarmSize;

    #endregion
    
    #region Setup

    private void Awake()
    {
        // Singleton
        if (Instance != null && Instance != this) {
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
    }

    private void OnDestroy()
    { 
        if (Instance == this) Instance = null;
        
        _pool?.Dispose();
        _lookup.Clear();
    }

    #endregion

    #region Pool Logic

    private void CreatePool()
    {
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
            maxSize: maxRubbishCount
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

    public GameObject Spawn(Vector3 position, Quaternion rotation, RubbishType type)
    {
        GameObject obj = _pool.Get();
        obj.transform.SetPositionAndRotation(position, rotation);
        if (TryGetInteractable(obj, out var interactable)) interactable.SetType(type);
        
        return obj;
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return;
        _pool.Release(obj);
    }
    
    public bool TryGetInteractable(GameObject hitObject, out Interactable interactable)
    {
        if (hitObject != null && hitObject.activeInHierarchy && _lookup.TryGetValue(hitObject, out interactable))
        {
            return true;
        }

        interactable = null;
        return false;
    }

    #endregion
}
