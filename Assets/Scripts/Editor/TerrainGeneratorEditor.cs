using UnityEditor;
using UnityEngine;
using Unity.AI.Navigation;

[CustomEditor(typeof(TerrainGenerator))]
public class TerrainGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        TerrainGenerator gen = (TerrainGenerator)target;
        Terrain terrain = gen.GetComponent<Terrain>();

        EditorGUILayout.Space(8);

        if (terrain.terrainData == null)
            EditorGUILayout.HelpBox(
                "No TerrainData assigned — one will be created automatically at Assets/TerrainData.asset when you click Generate.",
                MessageType.Warning);

        if (GUILayout.Button("Generate Terrain", GUILayout.Height(30)))
        {
            if (terrain.terrainData != null)
                Undo.RecordObject(terrain.terrainData, "Generate Terrain");
            gen.Generate();
            RebakeNavMesh();
        }

        EditorGUILayout.Space(2);

        if (GUILayout.Button("Randomize Seed + Generate"))
        {
            Undo.RecordObject(gen, "Randomize Seed");
            if (terrain.terrainData != null)
                Undo.RecordObject(terrain.terrainData, "Generate Terrain");
            gen.RandomizeSeed();
            gen.Generate();
            RebakeNavMesh();
        }
    }

    private static void RebakeNavMesh()
    {
        NavMeshSurface surface = FindAnyObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            Debug.LogWarning("[TerrainGenerator] No NavMeshSurface found — skipping bake. Add a NavMeshSurface component to the Terrain.");
            return;
        }
        surface.BuildNavMesh();
        Debug.Log("[TerrainGenerator] NavMesh rebaked.");
    }
}
