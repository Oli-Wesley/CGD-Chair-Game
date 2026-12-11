using System;
using System.Collections.Generic;
using Interaction;
using InteractionTypes;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using UnityEngine.Splines.Interpolators;

public class InventoryDisplay : MonoBehaviour
{
    [Serializable]
    private class Data
    {
        public RubbishType type;
        public Color color;
        [HideInInspector] public float percentage;
        [HideInInspector] public float displayPercentage;
        [HideInInspector] public GameObject fan;
        
        [NonSerialized] public Mesh mesh;
    }

    [SerializeField] private List<Data> targetSlices;
    [SerializeField] private InteractionManager interactionManager;
    [SerializeField] private float rotationSpeed = 30;

    [SerializeField] private float innerDiameter = 0.5f;
    [SerializeField] private float outerDiameter = 1f;
    [SerializeField] private Material sliceMaterial;         
    [SerializeField, Range(1f, 30f)] private float degreesPerSegment = 5f;
    [SerializeField] private ShadowCastingMode _castShadows =  ShadowCastingMode.Off;
    [SerializeField] private float lerpSpeed = 2;

    private int max_rubish = 0;
    private float currentSpinAngle = 0f;
    
    private void Start()
    {
        // if max count -1 dont use this.
        max_rubish = interactionManager.GetMaxRubbishCount();
        if (max_rubish == -1)
        {
            Destroy(this);
        }
        
        // create fan gameObjects
        foreach (var data in targetSlices)
        {
            data.fan = new GameObject(data.type.ToString());
            data.fan.tag = gameObject.tag;
            data.fan.layer = gameObject.layer;
            data.fan.transform.SetParent(transform, false);
            data.fan.transform.localPosition = Vector3.zero;
            data.fan.transform.localRotation = Quaternion.identity;

            data.mesh = new Mesh { name = data.type + "_Fan" };
            data.mesh.MarkDynamic();
            data.fan.AddComponent<MeshFilter>().sharedMesh = data.mesh;

            var renderer = data.fan.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = _castShadows;
            var mat = new Material(sliceMaterial);
            mat.SetColor("_MainColor", data.color);
            renderer.sharedMaterial = mat;
        }
    }

    private void Update()
    {
        // calculate percentages and check if something changed 
        var didChange = false;
        foreach (var data in targetSlices)
        {
            var old_percentage = data.displayPercentage;
            data.percentage = (float)interactionManager.GetRubbishCountForType(data.type) / max_rubish;
            data.displayPercentage = Mathf.Lerp(data.displayPercentage, data.percentage, Time.deltaTime * lerpSpeed);
            // when near enough just set it.
            if (Mathf.Abs(data.displayPercentage - data.percentage) < 0.002)
            {
                data.displayPercentage = data.percentage;
            }

            if (data.displayPercentage != old_percentage)
                didChange = true;
        }
        if (!didChange)
            return;
        
        var startAngle = 0f;
        foreach (var data in targetSlices)
        {
            var sweep = Mathf.Clamp(data.displayPercentage, 0f, 1f) * 360f;
            sweep = Mathf.Min(sweep, 360f - startAngle); // never overflow the full circle
            
            BuildRingSegment(data.mesh, startAngle, sweep);

            data.fan.SetActive(sweep > 0.01f);
            startAngle += sweep;
        }
    }

    private void LateUpdate()
    {
        // stay level regardless of player rotation, while spinning around world up
        currentSpinAngle = (currentSpinAngle + rotationSpeed * Time.deltaTime) % 360f;
        transform.rotation = Quaternion.AngleAxis(currentSpinAngle, Vector3.up);
    }
    
    /// <summary>
    /// Builds a flat donut slice on the local XZ plane, facing +Y.
    /// Angles are in degrees, 0 = +Z (12 o'clock), increasing clockwise when viewed from above.
    /// this is very much a Claude special, I don't really know how this works!
    /// I've read it and somewhat understand but no way was I making this - Oli
    /// </summary>
    private void BuildRingSegment(Mesh mesh, float startAngleDegrees, float sweepAngleDegrees)
    {
        mesh.Clear();
        if (sweepAngleDegrees <= 0f) return;

        var innerRadius = innerDiameter * 0.5f;
        var outerRadius = outerDiameter * 0.5f;

        var segmentCount = Mathf.Max(1, Mathf.CeilToInt(sweepAngleDegrees / degreesPerSegment));
        var vertexCount = (segmentCount + 1) * 2;

        var vertices = new Vector3[vertexCount];
        var normals = new Vector3[vertexCount];
        var uvs = new Vector2[vertexCount];
        var triangles = new int[segmentCount * 6];

        for (var stepIndex = 0; stepIndex <= segmentCount; stepIndex++)
        {
            var progress = (float)stepIndex / segmentCount;
            var angleRadians = (startAngleDegrees + sweepAngleDegrees * progress) * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Sin(angleRadians), 0f, Mathf.Cos(angleRadians));

            var innerVertexIndex = stepIndex * 2;
            var outerVertexIndex = innerVertexIndex + 1;

            vertices[innerVertexIndex] = direction * innerRadius;
            vertices[outerVertexIndex] = direction * outerRadius;
            normals[innerVertexIndex] = Vector3.up;
            normals[outerVertexIndex] = Vector3.up;
            uvs[innerVertexIndex] = new Vector2(progress, 0f);
            uvs[outerVertexIndex] = new Vector2(progress, 1f);
        }

        for (var segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
        {
            var currentInner = segmentIndex * 2;
            var currentOuter = currentInner + 1;
            var nextInner = currentInner + 2;
            var nextOuter = currentInner + 3;
            var triangleStart = segmentIndex * 6;

            // clockwise winding seen from above → front face points up
            triangles[triangleStart + 0] = currentInner;
            triangles[triangleStart + 1] = currentOuter;
            triangles[triangleStart + 2] = nextOuter;

            triangles[triangleStart + 3] = currentInner;
            triangles[triangleStart + 4] = nextOuter;
            triangles[triangleStart + 5] = nextInner;
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        foreach (var data in targetSlices)
        {
            if (data.mesh != null) Destroy(data.mesh);
            if (data.fan != null)
            {
                var r = data.fan.GetComponent<MeshRenderer>();
                if (r != null) Destroy(r.sharedMaterial);
            }
        }
    }
}