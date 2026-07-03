using System.Collections.Generic;
using UnityEngine;

// base for scattering things on the terrain (rocks, loose items, …) handles the grid scatter,
// height/slope/water filtering and spacing; subclasses just say what to place and where.
// deliberately doesn't read the terrain generator's noise – suitability comes from
// GetPlacementWeight, which subclasses override however they like
public abstract class WorldDetailPlacer : MonoBehaviour
{
    [Header("Terrain")]
    [Tooltip("Terrain to scatter on. If left empty, a Terrain on this object or in the scene is used.")]
    public Terrain terrain;

    [Header("Placement")]
    [Tooltip("Target details per 10 000 m² (1 hectare). Actual count depends on valid terrain area.")]
    public float detailsPerHectare = 20f;
    [Tooltip("Reject spots steeper than this (degrees).")]
    public float maxSlope = 30f;
    [Tooltip("Lower normalised-height bound (0 = sea floor, 1 = highest peak). Also clamped above water.")]
    [Range(0f, 1f)] public float minNormHeight = 0f;
    [Tooltip("Upper normalised-height bound. Nothing is placed above this.")]
    [Range(0f, 1f)] public float maxNormHeight = 0.7f;
    [Tooltip("Grid cell size in world units — also the minimum spacing between details.")]
    public float minSpacing = 5f;
    [Tooltip("Random seed for this placer's scatter (independent of the terrain seed).")]
    public int seed = 1234;
    [Tooltip("Auto-generate this placer when a world starts (new or loaded), like trees. Off = editor button only.")]
    public bool populateOnWorldStart = true;
    [Tooltip("Mix the active world's seed in so each world scatters differently. Off = identical layout every world.")]
    public bool useWorldSeed = true;

    [Header("Water")]
    [Tooltip("Normalised height (0-1) of the water surface. Nothing is placed at or below it.")]
    [Range(0f, 1f)] public float waterNormalizedLevel = 0.2f;

    [Tooltip("Name of the child GameObject the spawned details are parented under.")]
    public string groupName = "Details";

    [Header("Generated Data — do not edit manually")]
    public DetailSpot[] spots = new DetailSpot[0];

    protected Transform _parent;

    protected abstract int VariantCount { get; }

    protected abstract GameObject GetPrefab(int variantIndex);

    protected virtual float GetPlacementWeight(float nx, float nz, float normHeight) => 1f;

    protected virtual float PlacementThreshold => 0f;

    protected virtual int SelectVariant(float normHeight, float weight, System.Random rng)
        => VariantCount > 0 ? rng.Next(VariantCount) : -1;

    protected virtual void OnSpawned(GameObject instance, int spotIndex, int variantIndex) { }

    public void Populate()
    {
        List<DetailSpot> list = ComputeSpots();
        if (list == null) return;

        ClearSpawned();
        spots = list.ToArray();
        EnsureParent();
        for (int i = 0; i < spots.Length; i++)
            SpawnRuntime(i);

        Debug.Log($"[{GetType().Name}] Populated {spots.Length} details at runtime.");
    }

    protected List<DetailSpot> ComputeSpots()
    {
        Terrain t = ResolveTerrain();
        if (t == null)               { Debug.LogError($"[{GetType().Name}] No Terrain found."); return null; }
        if (VariantCount == 0)       { Debug.LogError($"[{GetType().Name}] No prefab variants assigned."); return null; }

        TerrainData td = t.terrainData;
        if (td == null)              { Debug.LogError($"[{GetType().Name}] Terrain has no TerrainData."); return null; }

        Vector3 origin = t.transform.position;
        float   tw = td.size.x, tl = td.size.z, th = td.size.y;
        int     hRes = td.heightmapResolution;

        float spacing = Mathf.Max(minSpacing, 1f);
        int   cellsX  = Mathf.FloorToInt(tw / spacing);
        int   cellsZ  = Mathf.FloorToInt(tl / spacing);
        if ((long)cellsX * cellsZ > 1_000_000)
        {
            Debug.LogWarning($"[{GetType().Name}] Grid too large ({cellsX}x{cellsZ} = {(long)cellsX * cellsZ} cells). Increase Min Spacing.");
            return null;
        }

        float placeProbability = Mathf.Clamp01(detailsPerHectare * (spacing * spacing) / 10000f);

        // fold in the world seed so each world scatters differently, but a given world is
        // always the same. in the editor there's no active world, so the preview stays stable.
        int rngSeed = seed;
        if (useWorldSeed && WorldManager.ActiveWorld != null)
            rngSeed = seed ^ (WorldManager.ActiveWorld.seed * 397);

        var rng  = new System.Random(rngSeed);
        var list = new List<DetailSpot>();

        for (int cx = 0; cx < cellsX; cx++)
        {
            for (int cz = 0; cz < cellsZ; cz++)
            {
                if (rng.NextDouble() > placeProbability) continue;

                float nx = (cx + (float)rng.NextDouble()) / cellsX;
                float nz = (cz + (float)rng.NextDouble()) / cellsZ;

                float normH = td.GetHeight(
                    Mathf.RoundToInt(nx * (hRes - 1)),
                    Mathf.RoundToInt(nz * (hRes - 1))) / th;

                if (normH <= waterNormalizedLevel) continue;
                if (normH <  minNormHeight)        continue;
                if (normH >  maxNormHeight)        continue;
                if (td.GetSteepness(nx, nz) > maxSlope) continue;

                float weight = GetPlacementWeight(nx, nz, normH);
                if (weight < PlacementThreshold) continue;

                int variant = SelectVariant(normH, weight, rng);
                if (variant < 0 || variant >= VariantCount) continue;

                float wx  = origin.x + nx * tw;
                float wz  = origin.z + nz * tl;
                float wy  = t.SampleHeight(new Vector3(wx, 0f, wz)) + origin.y;
                float rot = (float)(rng.NextDouble() * 360.0);

                list.Add(new DetailSpot { position = new Vector3(wx, wy, wz), yRotation = rot, prefabIndex = variant });
            }
        }

        return list;
    }

    protected Terrain ResolveTerrain()
    {
        if (terrain == null)
            terrain = GetComponent<Terrain>() ?? FindFirstObjectByType<Terrain>();
        return terrain;
    }

    protected string GroupName => string.IsNullOrEmpty(groupName) ? "Details" : groupName;

    protected void EnsureParent()
    {
        if (_parent != null) return;
        Transform existing = transform.Find(GroupName);
        if (existing != null) { _parent = existing; return; }
        var go = new GameObject(GroupName);
        go.transform.SetParent(transform, false);
        _parent = go.transform;
    }

    protected void ClearSpawned()
    {
        Transform existing = transform.Find(GroupName);
        if (existing == null) { _parent = null; return; }
        for (int i = existing.childCount - 1; i >= 0; i--)
            Destroy(existing.GetChild(i).gameObject);
        _parent = existing;
    }

    private void SpawnRuntime(int index)
    {
        DetailSpot spot   = spots[index];
        GameObject prefab = GetPrefab(spot.prefabIndex);
        if (prefab == null) return;

        GameObject inst = Instantiate(prefab, spot.position,
            Quaternion.Euler(0f, spot.yRotation, 0f), _parent);
        OnSpawned(inst, index, spot.prefabIndex);
    }

#if UNITY_EDITOR
    public void GenerateInEditor()
    {
        List<DetailSpot> list = ComputeSpots();
        if (list == null) return;

        ClearInEditor();
        spots = list.ToArray();

        var parentGO = new GameObject(GroupName);
        parentGO.transform.SetParent(transform, false);
        UnityEditor.Undo.RegisterCreatedObjectUndo(parentGO, "Generate Details");
        _parent = parentGO.transform;

        for (int i = 0; i < spots.Length; i++)
        {
            DetailSpot spot   = spots[i];
            GameObject prefab = GetPrefab(spot.prefabIndex);
            if (prefab == null) continue;

            GameObject inst = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(_parent, true);
            inst.transform.SetPositionAndRotation(spot.position, Quaternion.Euler(0f, spot.yRotation, 0f));
            OnSpawned(inst, i, spot.prefabIndex);
        }

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[{GetType().Name}] Placed {spots.Length} details.");
    }

    public void ClearInEditor()
    {
        Transform existing = transform.Find(GroupName);
        if (existing != null)
            UnityEditor.Undo.DestroyObjectImmediate(existing.gameObject);
        _parent = null;
        spots   = new DetailSpot[0];
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
