using System;
using System.Collections.Generic;
using Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class SceneInfo : MonoBehaviour
{
    
    [Tooltip("The starting spawn locations of the player, player 1 will spawn in the first slot, 2 in the second ect...")]
    [SerializeField] public Transform[] spawnPoints;
    
    // [SerializeField] public SUPPORTEDGAMEMODES supportedModes;
    private GameObject[] _respawns;
    private PlayerSpawner _spawner;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        _respawns = GameObject.FindGameObjectsWithTag("Respawn"); 
        Debug.Log($"SceneInfoStart: found {_respawns.Length} spawn points");
        _spawner = FindFirstObjectByType<PlayerSpawner>();
        if (_spawner)
            _spawner.SpawnAllPlayers();
        else
        {
            SceneManager.LoadScene("Scenes/MainScene");
            
        }
    }

    private void OnDestroy()
    {
        if (_spawner)
           _spawner.DeSpawnAllPlayers();
    }

    public Transform GetNearestSpawnPoint(Transform targetPosition)
    {
        Transform currentShortest = null;
        var shortestDistance = float.MaxValue;
        
        foreach (var g in _respawns)
        {
            var dist = Vector3.Distance(targetPosition.position, g.transform.position);
            if (!(dist < shortestDistance)) continue;
            currentShortest = g.transform;
            shortestDistance = dist;
        }
        return currentShortest;
    }

    public Transform GetSpawnLocation(int playerID)
    {
        return spawnPoints[playerID];
    }
}

