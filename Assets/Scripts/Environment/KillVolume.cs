using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.Rendering;
#endif

[ExecuteAlways] // so the debug cube also exists in edit mode
public class KillVolume : MonoBehaviour
{
    [Serializable]
    public enum Tags
    {
        KillPlayer,
        KillRubbish,
        KillNpc
    }

    [Header("Kill settings")]
    [SerializeField] private List<Tags> killList = new List<Tags>();
    [SerializeField] private bool makePlayerDropItems = true;
    
    [Header("Volume settings")]
    [SerializeField] private Vector3 bounds = Vector3.one;
    [SerializeField] private bool active = true;

    [Header("Editor Debug")]
    [Tooltip("A transparent material, e.g. Toon RP/Unlit set to Transparent. Falls back to Hidden/Debug/TransparentUnlit if empty.")]
    [SerializeField] private Material debugMaterial;
    [SerializeField] private bool showOnlyWhenSelected = true;
    [SerializeField] private Color activeColor = new Color(1f, 0f, 0f, 0.3f);
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 0f, 0.3f);

    private BoxCollider _collider;

    void Start()
    {
        // ExecuteAlways makes Start run in edit mode too; don't add colliders to the saved scene.
        if (!Application.isPlaying) return;

        _collider = gameObject.AddComponent<BoxCollider>();
        _collider.isTrigger = true;
        _collider.size = bounds;
        _collider.center = Vector3.zero; // center is local space; transform.position here would offset it
    }

    public bool WillKill(Tags tag)
    {
        return killList.Contains(tag);
    }

    public bool WillMakePlayerDropItems()
    {
        return makePlayerDropItems;
    }
    
    
    // DEBUG VIEW (THE RENDER PIPELINE DOENST LIKE NORMAL CUBE RENDERING!!!!)
    // thanks AI for making this to debug view idk, i cant be bothered to wrestle with the render pipeline for something 
    // that will only be seen in editor.
    private void OnDrawGizmosSelected()
    {
        // Outline only. Gizmos ignore depth in Toon RP, so the filled volume is drawn by the debug cube.
        Gizmos.color = Color.black;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, bounds);
    }

#if UNITY_EDITOR
    // ---------------- Editor-only debug cube ----------------

    private const string FallbackShader = "Hidden/Debug/TransparentUnlit";
    private static readonly string[] ColorProperties = { "_MainColor", "_BaseColor", "_Color" };
    private static Material s_FallbackMaterial;

    private GameObject _debugCube;
    private MeshRenderer _debugRenderer;
    private MaterialPropertyBlock _mpb;

    private void OnEnable()  => EditorApplication.update += UpdateDebugCube;
    private void OnDisable()
    {
        EditorApplication.update -= UpdateDebugCube;
        DestroyDebugCube();
    }

    private void UpdateDebugCube()
    {
        if (this == null) return;

        Material mat = debugMaterial != null ? debugMaterial : GetFallbackMaterial();
        if (mat == null) return;

        if (_debugCube == null) CreateDebugCube();
        if (_debugRenderer.sharedMaterial != mat) _debugRenderer.sharedMaterial = mat;

        // Match the BoxCollider exactly: same position, rotation and scale as the transform.
        Transform t = _debugCube.transform;
        t.SetPositionAndRotation(transform.position, transform.rotation);
        t.localScale = Vector3.Scale(bounds, transform.lossyScale);

        _debugRenderer.enabled = !showOnlyWhenSelected || IsSelected();

        _mpb ??= new MaterialPropertyBlock();
        _mpb.Clear();
        foreach (string prop in ColorProperties)
        {
            if (!mat.HasProperty(prop)) continue;
            _mpb.SetColor(prop, active ? activeColor : inactiveColor);
            break;
        }
        _debugRenderer.SetPropertyBlock(_mpb);
    }

    private void CreateDebugCube()
    {
        _debugCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _debugCube.name = $"{name} (KillVolume Debug)";
        _debugCube.tag = "EditorOnly";
        _debugCube.hideFlags = HideFlags.HideAndDontSave;
        DestroyImmediate(_debugCube.GetComponent<Collider>());

        _debugRenderer = _debugCube.GetComponent<MeshRenderer>();
        _debugRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _debugRenderer.receiveShadows = false;

        SceneVisibilityManager.instance.DisablePicking(_debugCube, false);
    }

    private void DestroyDebugCube()
    {
        if (_debugCube != null) DestroyImmediate(_debugCube);
        _debugCube = null;
        _debugRenderer = null;
    }

    private bool IsSelected()
    {
        foreach (Transform selected in Selection.transforms)
            if (transform.IsChildOf(selected))
                return true;
        return false;
    }

    private static Material GetFallbackMaterial()
    {
        if (s_FallbackMaterial != null) return s_FallbackMaterial;
        Shader shader = Shader.Find(FallbackShader);
        if (shader == null) return null;
        s_FallbackMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return s_FallbackMaterial;
    }
#endif
}