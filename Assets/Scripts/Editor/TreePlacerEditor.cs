using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TreePlacer))]
public class TreePlacerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(8);

        TreePlacer placer = (TreePlacer)target;

        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("Generate Trees", GUILayout.Height(38)))
            placer.GenerateInEditor();

        GUI.backgroundColor = new Color(0.9f, 0.4f, 0.4f);
        if (GUILayout.Button("Clear Trees", GUILayout.Height(28)))
            placer.ClearInEditor();

        GUI.backgroundColor = Color.white;

        if (placer.spots != null && placer.spots.Length > 0)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox($"{placer.spots.Length} tree spots saved.", MessageType.Info);
        }
    }
}
