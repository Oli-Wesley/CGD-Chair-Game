using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;

public class KillVolume : MonoBehaviour
{
    [Serializable]
    public enum Tags
    {
        Player,
        Rubbish,
        Npc
    }
    [SerializeField] private List<Tags> tagsList = new List<Tags>();
    [SerializeField] private Vector3 bounds;
    [SerializeField] private bool active = true;
    
    private BoxCollider _collider;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _collider = transform.AddComponent<BoxCollider>();
        _collider.isTrigger = true;
        _collider.size = bounds;
        _collider.center = transform.position;
    }
    
    //TODO: figure out how to stop this drawing over the entire scene.
    private void OnDrawGizmosSelected()
    {
#if UNITY_EDITOR 
        // Set the color with custom alpha.
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f); 

        // Draw the cube.
        Gizmos.DrawCube(transform.position, bounds);

        // Draw wire cube outline.
        Gizmos.color = Color.black;
        Gizmos.DrawWireCube(transform.position, bounds);
#endif
    }

    public bool HasTag(Tags tag)
    {
        return tagsList.Contains(tag);
    }
}
