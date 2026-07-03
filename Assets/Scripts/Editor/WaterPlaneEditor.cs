using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WaterPlane))]
public class WaterPlaneEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(8);

        if (GUILayout.Button("Generate Water", GUILayout.Height(30)))
            ((WaterPlane)target).Generate();
    }
}
