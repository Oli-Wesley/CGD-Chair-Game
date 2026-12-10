using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;


public class SceneLoader : MonoBehaviour
{
    [Serializable]
    private struct Data
    {
        public string prettySceneName;
#if UNITY_EDITOR
        public SceneAsset sceneAsset;       
#endif
        [HideInInspector] public string sceneName; 
        public List<WinCondition> winConditions;
    }
    
    
    [FormerlySerializedAs("scenes")]
    [Header("SCENE SETTINGS")]
    [SerializeField] private List<Data> _scenes = new List<Data>();

    private int _currentSceneIndex = 0;
    private bool busy;
    
#if UNITY_EDITOR
    private void OnValidate()
    {
        for (int i = 0; i < _scenes.Count; i++)
        {
            var d = _scenes[i];
            d.sceneName = d.sceneAsset != null ? d.sceneAsset.name : "";
            _scenes[i] = d;   // write back: Data is a struct
        }
    }
#endif
    
    
    public void LoadScene(int index)
    {
        if (index < 0 || index >= _scenes.Count)
        {
            Debug.LogError($"Scene index {index} out of range", this);
            return;
        }
        if (busy)
        {
            Debug.LogWarning("Scene change already in progress", this);
            return;
        }
        StartCoroutine(SwitchScene(index));
    }

    public int GetSceneCount()
    {
        return _scenes.Count;
    }

    public string GetSceneNameFromIndex(int index)
    {
        return _scenes[index].sceneName;
    }
    
    public string GetPrettySceneNameFromIndex(int index)
    {
        return _scenes[index].prettySceneName;
    }
    
    public List<WinCondition> GetWinConditions(int scene_index)
    {
        return _scenes[scene_index].winConditions;
    }

    private IEnumerator SwitchScene(int index)
    {
        busy = true;

        yield return UnloadScene(_scenes[_currentSceneIndex].sceneName);

        _currentSceneIndex = index;
        Debug.unityLogger.Log($"Switch scene index {index}");
        yield return LoadSceneAdditively(_scenes[_currentSceneIndex].sceneName);

        busy = false;
    }

    private IEnumerator LoadSceneAdditively(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("No scene name specified", this);
            yield break;
        }

        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.isLoaded)
        {
            Debug.Log($"Loading additive scene: {sceneName}");
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (op != null) yield return op;
            scene = SceneManager.GetSceneByName(sceneName);
        }
        else
        {
            Debug.LogWarning($"Scene '{sceneName}' is already loaded");
        }

        //default new object creation to new scene? do we want this? 
        //SceneManager.SetActiveScene(scene);
    }

    private IEnumerator UnloadScene(string sceneName)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.isLoaded)
            yield break;

        Debug.Log($"Unloading additive scene: {sceneName}");
        var op = SceneManager.UnloadSceneAsync(scene);
        if (op != null) yield return op;
    }
}
