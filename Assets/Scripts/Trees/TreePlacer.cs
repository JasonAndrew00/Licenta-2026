using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TreeType
{
    public string     label       = "Tree";
    public GameObject prefab;
    [Tooltip("Density noise range this type appears in (from TerrainGenerator.treeDensityThreshold up to 1).")]
    [Range(0f, 1f)] public float minDensity    = 0f;
    [Range(0f, 1f)] public float maxDensity    = 1f;
    [Tooltip("Normalised terrain height range for this type.")]
    [Range(0f, 1f)] public float minNormHeight = 0.20f;
    [Range(0f, 1f)] public float maxNormHeight = 0.65f;
}

public class TreePlacer : MonoBehaviour
{
    public static TreePlacer Instance { get; private set; }

    [Header("References")]
    public TerrainGenerator terrainGenerator;

    [Header("Tree Types")]
    [Tooltip("Each type defines a prefab and the height/density band it occupies.")]
    public TreeType[] treeTypes;

    [Header("Placement")]
    [Tooltip("Target trees per 10 000 m² (1 hectare). Actual count depends on valid terrain area.")]
    public float treesPerHectare = 30f;
    public float maxSlope        = 30f;
    [Tooltip("Global upper height cutoff (normalised 0-1). No trees above this — mountain peaks stay bare.")]
    public float maxNormHeight   = 0.65f;
    [Tooltip("Grid cell size in world units — also acts as minimum spacing between trees.")]
    public float minSpacing      = 4f;
    public int   seed            = 42;

    [Header("Beach Falloff")]
    [Tooltip("Normalised height above water where the sigmoid midpoint sits. Trees thin out below this.")]
    [Range(0.01f, 0.15f)] public float beachWidth     = 0.03f;
    [Tooltip("Steepness of the forest-to-beach transition. Higher = sharper edge.")]
    [Range(5f, 80f)]      public float beachSharpness = 35f;

    [Header("Regrowth")]
    [Tooltip("In-game hours before a chopped tree starts regrowing.")]
    public float regrowthHours = 6f;
    [Tooltip("Real-time seconds for a sapling to reach full size.")]
    public float growDuration  = 12f;

    [Header("Generated Data — do not edit manually")]
    public TreeSpot[] spots = new TreeSpot[0];

    private Transform                  _treeParent;
    private Dictionary<int, WorldTree> _live    = new();  // spot index -> live tree
    private Dictionary<int, float>     _timers  = new();  // chopped spots -> in-game hours until regrowth
    private Dictionary<int, float>     _growing = new();  // sapling spots -> real seconds spent growing

    private void Awake()
    {
        Instance = this;
        Debug.Log($"[TreePlacer] Awake — regrowthHours={regrowthHours}, on '{gameObject.name}' (scene={gameObject.scene.name})");
        if (terrainGenerator == null)
            terrainGenerator = GetComponent<TerrainGenerator>();
    }

    private void Start()
    {
        _treeParent = transform.Find("Trees");
        if (_treeParent != null)
            foreach (var t in _treeParent.GetComponentsInChildren<WorldTree>())
                _live[t.spotIndex] = t;
    }

    private void Update()
    {
        if (TimeManager.Instance == null) return;
        float gameHoursDelta = Time.deltaTime * (24f / TimeManager.Instance.dayDuration) * TimeManager.Instance.TimeScale;

        // tick down regrowth timers; when one hits zero the tree comes back as sapling
        foreach (int key in new List<int>(_timers.Keys))
        {
            _timers[key] -= gameHoursDelta;
            if (_timers[key] <= 0f)
            {
                _timers.Remove(key);
                SpawnTree(key, sapling: true);
            }
        }

        foreach (int key in new List<int>(_growing.Keys))
        {
            _growing[key] += Time.deltaTime;
            float t = Mathf.Clamp01(_growing[key] / growDuration);
            if (_live.TryGetValue(key, out var tree))
                tree.transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, t);
            if (t >= 1f) _growing.Remove(key);
        }
    }

    public Dictionary<int, float> GetChoppedTimers() => new Dictionary<int, float>(_timers);

    public void LoadChoppedTimers(Dictionary<int, float> timers)
    {
        _timers.Clear();
        _growing.Clear();

        if (_treeParent != null)
            for (int i = _treeParent.childCount - 1; i >= 0; i--)
                Destroy(_treeParent.GetChild(i).gameObject);
        _live.Clear();

        EnsureTreeParent();

        for (int i = 0; i < spots.Length; i++)
            if (!timers.ContainsKey(i))
                SpawnTree(i, sapling: false);

        foreach (var kv in timers)
            _timers[kv.Key] = kv.Value;
    }

    public void OnTreeChopped(int spotIndex)
    {
        if (spotIndex < 0) { Debug.LogWarning($"[TreePlacer] Chop ignored — spotIndex {spotIndex} invalid."); return; }
        if (_live.TryGetValue(spotIndex, out var tree))
        {
            _live.Remove(spotIndex);
            Transform root = tree.transform;
            while (root.parent != null && root.parent != _treeParent)
                root = root.parent;
            Destroy(root.gameObject);
        }
        _timers[spotIndex] = regrowthHours;
        Debug.Log($"[TreePlacer] Spot {spotIndex} chopped — will regrow in {regrowthHours:F3} game hours ({regrowthHours * (TimeManager.Instance?.dayDuration ?? 1440f) / 24f:F1}s real time).");
    }

    private void SpawnTree(int idx, bool sapling)
    {
        if (spots == null || idx >= spots.Length) { Debug.LogWarning($"[TreePlacer] SpawnTree({idx}) — spots array too small ({spots?.Length ?? 0})."); return; }
        TreeSpot spot = spots[idx];
        if (treeTypes == null || spot.prefabIndex >= treeTypes.Length) { Debug.LogWarning($"[TreePlacer] SpawnTree({idx}) — prefabIndex {spot.prefabIndex} out of range (treeTypes.Length={treeTypes?.Length ?? 0})."); return; }
        GameObject prefab = treeTypes[spot.prefabIndex]?.prefab;
        if (prefab == null) { Debug.LogWarning($"[TreePlacer] SpawnTree({idx}) — prefab is null on treeType[{spot.prefabIndex}]."); return; }

        EnsureTreeParent();

        GameObject inst = Instantiate(prefab,
            spot.position, Quaternion.Euler(0f, spot.yRotation, 0f), _treeParent);

        WorldTree wt = inst.GetComponent<WorldTree>() ?? inst.AddComponent<WorldTree>();
        wt.spotIndex = idx;
        _live[idx] = wt;

        if (sapling) { inst.transform.localScale = Vector3.zero; _growing[idx] = 0f; }
    }

    private void EnsureTreeParent()
    {
        if (_treeParent != null) return;
        var go = new GameObject("Trees");
        go.transform.SetParent(transform, false);
        _treeParent = go.transform;
    }

    public void Populate()
    {
        if (terrainGenerator == null)
            terrainGenerator = GetComponent<TerrainGenerator>();
        if (terrainGenerator == null) { Debug.LogError("[TreePlacer] No TerrainGenerator found."); return; }
        if (treeTypes == null || treeTypes.Length == 0) { Debug.LogError("[TreePlacer] Assign at least one TreeType."); return; }

        Terrain terrain = terrainGenerator.GetComponent<Terrain>();
        if (terrain == null) { Debug.LogError("[TreePlacer] No Terrain component found."); return; }

        if (_treeParent != null)
            for (int i = _treeParent.childCount - 1; i >= 0; i--)
                Destroy(_treeParent.GetChild(i).gameObject);
        _live.Clear();
        _timers.Clear();
        _growing.Clear();

        TerrainData td     = terrain.terrainData;
        Vector3     origin = terrain.transform.position;
        float tw = td.size.x, tl = td.size.z, th = td.size.y;
        int   hRes = td.heightmapResolution;

        float waterLevel       = terrainGenerator.waterNormalizedLevel;
        float safeSpacing      = Mathf.Max(minSpacing, 2f);
        int   cellsX           = Mathf.FloorToInt(tw / safeSpacing);
        int   cellsZ           = Mathf.FloorToInt(tl / safeSpacing);
        if (cellsX * cellsZ > 200_000)
        {
            Debug.LogWarning($"[TreePlacer] Grid too large ({cellsX}x{cellsZ}). Increase Min Spacing.");
            return;
        }
        float placeProbability = Mathf.Clamp01(treesPerHectare * (safeSpacing * safeSpacing) / 10000f);

        var rng      = new System.Random(terrainGenerator.seed ^ (seed * 397));
        var newSpots = new List<TreeSpot>();

        EnsureTreeParent();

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

                if (normH <= waterLevel)    continue;
                if (normH >  maxNormHeight) continue;
                if (td.GetSteepness(nx, nz) > maxSlope) continue;

                // sigmoid that thins trees out near the shoreline no forests near the beaches- make toggable if amazonian/jungle island needed
                float heightAboveWater = normH - waterLevel;
                float coastalFactor    = 1f / (1f + Mathf.Exp(-beachSharpness * (heightAboveWater - beachWidth)));

                float density = terrainGenerator.GetTreeDensity(nx, nz) * coastalFactor;
                if (density < terrainGenerator.treeDensityThreshold) continue;

                int typeIndex = PickTreeType(normH, density, rng);
                if (typeIndex < 0) continue;

                float wx  = origin.x + nx * tw;
                float wz2 = origin.z + nz * tl;
                float wy  = terrain.SampleHeight(new Vector3(wx, 0f, wz2)) + origin.y;
                float rot = (float)(rng.NextDouble() * 360.0);

                newSpots.Add(new TreeSpot { position = new Vector3(wx, wy, wz2), yRotation = rot, prefabIndex = typeIndex });
            }
        }

        spots = newSpots.ToArray();
        for (int i = 0; i < spots.Length; i++)
            SpawnTree(i, sapling: false);

        Debug.Log($"[TreePlacer] Populated {spots.Length} trees at runtime.");
    }

    private int PickTreeType(float normH, float density, System.Random rng)
    {
        var candidates = new List<int>();
        for (int i = 0; i < treeTypes.Length; i++)
        {
            var t = treeTypes[i];
            if (t.prefab == null) continue;

            float maxH = t.maxNormHeight <= 0f ? 1f : t.maxNormHeight;
            float maxD = t.maxDensity    <= 0f ? 1f : t.maxDensity;

            if (normH  >= t.minNormHeight && normH  <= maxH &&
                density >= t.minDensity   && density <= maxD)
                candidates.Add(i);
        }
        if (candidates.Count == 0) return -1;
        return candidates[rng.Next(candidates.Count)];
    }

#if UNITY_EDITOR
    public void GenerateInEditor()
    {
        if (terrainGenerator == null)
            terrainGenerator = GetComponent<TerrainGenerator>();
        if (terrainGenerator == null) { Debug.LogError("[TreePlacer] No TerrainGenerator found."); return; }
        if (treeTypes == null || treeTypes.Length == 0) { Debug.LogError("[TreePlacer] Assign at least one TreeType."); return; }

        Terrain terrain = terrainGenerator.GetComponent<Terrain>();
        if (terrain == null) { Debug.LogError("[TreePlacer] No Terrain component found."); return; }

        ClearInEditor();

        TerrainData td     = terrain.terrainData;
        Vector3     origin = terrain.transform.position;
        float tw = td.size.x, tl = td.size.z, th = td.size.y;
        int   hRes = td.heightmapResolution;

        float waterLevel = terrainGenerator.waterNormalizedLevel;

        int   cellsX = Mathf.FloorToInt(tw / minSpacing);
        int   cellsZ = Mathf.FloorToInt(tl / minSpacing);
        float placeProbability = Mathf.Clamp01(treesPerHectare * (minSpacing * minSpacing) / 10000f);

        var rng      = new System.Random(seed);
        var newSpots = new List<TreeSpot>();

        var parentGO = new GameObject("Trees");
        parentGO.transform.SetParent(transform, false);
        UnityEditor.Undo.RegisterCreatedObjectUndo(parentGO, "Generate Trees");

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

                if (normH <= waterLevel)    continue;
                if (normH >  maxNormHeight) continue;

                if (td.GetSteepness(nx, nz) > maxSlope) continue;


                float heightAboveWater = normH - waterLevel;
                float coastalFactor    = 1f / (1f + Mathf.Exp(-beachSharpness * (heightAboveWater - beachWidth)));

                float density = terrainGenerator.GetTreeDensity(nx, nz) * coastalFactor;
                if (density < terrainGenerator.treeDensityThreshold) continue;

                int typeIndex = PickTreeType(normH, density, rng);
                if (typeIndex < 0) continue;

                float wx  = origin.x + nx * tw;
                float wz2 = origin.z + nz * tl;
                float wy  = terrain.SampleHeight(new Vector3(wx, 0f, wz2)) + origin.y;
                float rot = (float)(rng.NextDouble() * 360.0);
                int   idx = newSpots.Count;

                newSpots.Add(new TreeSpot { position = new Vector3(wx, wy, wz2), yRotation = rot, prefabIndex = typeIndex });

                GameObject inst = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(treeTypes[typeIndex].prefab);
                inst.transform.SetParent(parentGO.transform, true);
                inst.transform.SetPositionAndRotation(new Vector3(wx, wy, wz2), Quaternion.Euler(0f, rot, 0f));

                WorldTree wt = inst.GetComponent<WorldTree>() ?? inst.AddComponent<WorldTree>();
                wt.spotIndex = idx;
            }
        }

        spots = newSpots.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[TreePlacer] Placed {newSpots.Count} trees ({cellsX * cellsZ} cells evaluated).");
    }

    public void ClearInEditor()
    {
        Transform existing = transform.Find("Trees");
        if (existing != null)
            UnityEditor.Undo.DestroyObjectImmediate(existing.gameObject);
        spots = new TreeSpot[0];
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
