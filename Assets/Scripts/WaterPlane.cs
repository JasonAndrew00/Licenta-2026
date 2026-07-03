using UnityEngine;

[ExecuteAlways]
public class WaterPlane : MonoBehaviour
{
    public TerrainGenerator terrainGenerator;

    public Color waterColor = new Color(0.08f, 0.35f, 0.65f, 1f);

    private GameObject _plane;

    // derived from the terrain, not set by hand, so the water always matches the generated height
    public float WaterWorldY =>
        terrainGenerator.transform.position.y +
        terrainGenerator.waterNormalizedLevel * terrainGenerator.terrainHeight;

    public void Generate()
    {
        if (terrainGenerator == null)
        {
            Debug.LogError("[WaterPlane] Assign a TerrainGenerator reference.");
            return;
        }

        if (_plane == null)
            _plane = GameObject.Find("_WaterPlane");

        if (_plane == null)
        {
            _plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _plane.name = "_WaterPlane";
            _plane.transform.SetParent(transform);

#if UNITY_EDITOR
            DestroyImmediate(_plane.GetComponent<Collider>());
#else
            Destroy(_plane.GetComponent<Collider>());
#endif
        }

        float w = terrainGenerator.terrainWidth;
        float l = terrainGenerator.terrainLength;

        Vector3 terrainOrigin = terrainGenerator.transform.position;
        _plane.transform.position = new Vector3(terrainOrigin.x + w * 0.5f, WaterWorldY, terrainOrigin.z + l * 0.5f);
        _plane.transform.localScale = new Vector3(w / 10f, 1f, l / 10f); // Unity's Plane is 10x10, so /10 to match terrain size

        Material mat = new Material(Shader.Find("Standard"));
        mat.color = waterColor;
        _plane.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }
}
