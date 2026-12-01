using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;



public class SceneLoader : MonoBehaviour
{
    [Serializable]
    private struct Data
    {
        public string scene_name;
        public List<WinCondition> winConditions;
    }
    
    
    [Header("SCENE SETTINGS")]
    [SerializeField] private List<Data> scenes = new List<Data>();

    [SerializeField] private int current_scene_index = 0;

    private bool busy;
    
    public void LoadScene(int index)
    {
        if (index < 0 || index >= scenes.Count)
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
    
    public List<WinCondition> getWinConditions(int scene_index)
    {
        return scenes[scene_index].winConditions;
    }

    private IEnumerator SwitchScene(int index)
    {
        busy = true;

        yield return UnloadScene(scenes[current_scene_index].scene_name);

        current_scene_index = index;
        Debug.unityLogger.Log($"Switch scene index {index}");
        yield return LoadSceneAdditively(scenes[current_scene_index].scene_name);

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

        //TODO: default new object creation to new scene? do we want this?
        //SceneManager.SetActiveScene(scene);
    }

    private IEnumerator UnloadScene(string sceneName)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.isLoaded) yield break;

        Debug.Log($"Unloading additive scene: {sceneName}");
        var op = SceneManager.UnloadSceneAsync(scene);
        if (op != null) yield return op;
    }
}
