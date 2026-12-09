using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Add this component to any GameObject to colour its row in the Hierarchy window.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Utilities/Hierarchy Styler")]
public class HierarchyStyler : MonoBehaviour
{
    public Color backgroundColour = new Color(0.2f, 0.4f, 0.8f, 1f);
    public Color textColour = Color.white;

#if UNITY_EDITOR
    private void OnValidate()
    {
        EditorApplication.RepaintHierarchyWindow();
    }

    private void OnDestroy()
    {
        EditorApplication.RepaintHierarchyWindow();
    }
#endif
}

#if UNITY_EDITOR
[InitializeOnLoad]
internal static class HierarchyStylerDrawer
{
    private const float IconSize = 16f;

    static HierarchyStylerDrawer()
    {
        EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyGUI;
        EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyGUI;
    }

    private static void OnHierarchyGUI(int instanceID, Rect selectionRect)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        var go = EditorUtility.EntityIdToObject(instanceID) as GameObject;
        if (go == null)
            return;

        if (!go.TryGetComponent(out HierarchyStyler styler) || !styler.enabled)
            return;

        bool isSelected = Selection.Contains(instanceID);

        // Background (leave Unity's blue selection highlight alone when selected)
        if (!isSelected)
        {
            EditorGUI.DrawRect(selectionRect, styler.backgroundColour);
        }

        // Redraw the object's icon, since the background covers it
        var content = EditorGUIUtility.ObjectContent(go, typeof(GameObject));
        var iconRect = new Rect(selectionRect.x, selectionRect.y, IconSize, IconSize);
        if (content.image != null)
        {
            GUI.DrawTexture(iconRect, content.image, ScaleMode.ScaleToFit);
        }

        // Text, dimmed if the object is inactive
        Color textColour = styler.textColour;
        if (!go.activeInHierarchy)
            textColour.a *= 0.5f;

        var style = new GUIStyle(EditorStyles.label)
        {
            normal = { textColor = textColour },
            hover = { textColor = textColour },
            fontStyle = FontStyle.Normal
        };

        var labelRect = new Rect(
            selectionRect.x + IconSize + 2f,
            selectionRect.y,
            selectionRect.width - IconSize - 2f,
            selectionRect.height);

        EditorGUI.LabelField(labelRect, go.name, style);
    }
}
#endif
