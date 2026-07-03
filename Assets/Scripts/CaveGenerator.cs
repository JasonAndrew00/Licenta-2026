using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(TerrainGenerator))]
public class CaveGenerator : MonoBehaviour
{
    [Header("References")]
    public Material caveMaterial;

    [Header("Grid")]
    [Tooltip("World units per voxel. 6 = fine, 8 = fast. Regenerate after changing.")]
    public float voxelSize = 8f;

    [Header("Cave Noise")]
    [Tooltip("Noise coordinate scale. Smaller = larger caves. Try 0.015–0.03.")]
    public float noiseScale = 0.020f;
    [Range(1, 4)]
    public int octaves = 2;
    [Range(0f, 1f)]
    [Tooltip("Density threshold — higher = less cave volume. Try 0.48–0.55.")]
    public float threshold = 0.50f;
    [Tooltip("How much to warp input coordinates before sampling. Creates twisting tunnels.")]
    public float warpStrength = 0.9f;

    [Header("Cave Placement")]
    [Tooltip("Exact number of caves to generate.")]
    [Min(1)] public int caveCount = 2;
    [Tooltip("Radius in world units around each cave centre that cave noise is active.")]
    public float caveRadius = 250f;
    [Tooltip("How many world units of fade at the edge of each cave region (soft boundary).")]
    public float caveEdgeFade = 40f;

    [Header("Depth")]
    [Tooltip("Max cave depth in world units below the local surface. Caves can breach upward to the surface.")]
    public float maxCaveDepth = 50f;
    [Tooltip("Fade-out zone in world units at the bottom of the cave band.")]
    public float fadeZone = 6f;

    [Header("Terrain Holes & Ramps")]
    [Tooltip("Max depth below surface (world units) to look for a near-surface cave voxel.")]
    public float holeDepth = 12f;
    [Tooltip("The cave must extend at least this many world units below the surface voxel to be treated as a real entrance (filters surface noise).")]
    public float minCaveExtent = 20f;
    [Tooltip("Maximum number of holes punched into the terrain. 1 = single entrance regardless of how wide the cave is. Must be >= 1.")]
    [Min(1)] public int maxEntrances = 1;
    [Tooltip("Radius of the circular hole punched in the terrain (world units).")]
    public float holeRadius = 10f;
    [Tooltip("Radius of the sloped bowl carved into the terrain around each entrance so the player can walk in and out (world units). Should be larger than holeRadius.")]
    public float rampRadius = 30f;

    [Header("Entrance Placement")]
    [Range(0.30f, 0.85f)]
    [Tooltip("How far down the slope the cave centre is placed (0 = water level, 1 = peak). Lower = entrance further down the mountain.")]
    public float entranceSlopeTarget = 0.65f;

    [HideInInspector] public Mesh bakedMesh;

#if UNITY_EDITOR
    public void GenerateInEditor()
    {
        var tg = GetComponent<TerrainGenerator>();
        if (tg == null) { Debug.LogError("[CaveGenerator] Needs TerrainGenerator on the same GameObject."); return; }
        Terrain terrain = GetComponent<Terrain>();
        if (terrain == null || terrain.terrainData == null) { Debug.LogError("[CaveGenerator] No TerrainData found."); return; }

        ClearInEditor();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        Mesh mesh = GenerateMesh(terrain, tg);
        if (mesh == null) return;

        string assetPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/CaveMesh.asset");
        UnityEditor.AssetDatabase.CreateAsset(mesh, assetPath);
        UnityEditor.AssetDatabase.SaveAssets();
        bakedMesh = mesh;

        var go = new GameObject("Caves");
        go.transform.SetParent(transform, false);
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Generate Caves");

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = caveMaterial;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;

        UnityEditor.EditorUtility.SetDirty(this);
        sw.Stop();
        Debug.Log($"[CaveGenerator] {mesh.vertexCount} verts, {mesh.triangles.Length / 3} tris — {sw.ElapsedMilliseconds} ms");
    }

    public void ClearInEditor()
    {
        var existing = transform.Find("Caves");
        if (existing != null) UnityEditor.Undo.DestroyObjectImmediate(existing.gameObject);

        if (bakedMesh != null)
        {
            string p = UnityEditor.AssetDatabase.GetAssetPath(bakedMesh);
            if (!string.IsNullOrEmpty(p)) UnityEditor.AssetDatabase.DeleteAsset(p);
            bakedMesh = null;
        }

        var tg2 = GetComponent<TerrainGenerator>();
        tg2?.Generate();
        Terrain t = GetComponent<Terrain>();
        if (t?.terrainData != null)
        {
            int res   = t.terrainData.holesResolution;
            var solid = new bool[res, res];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                    solid[z, x] = true;
            t.terrainData.SetHoles(0, 0, solid);
        }

        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    private Mesh GenerateMesh(Terrain terrain, TerrainGenerator tg)
    {
        TerrainData td     = terrain.terrainData;
        Vector3     origin = terrain.transform.position;
        float tw = td.size.x, tl = td.size.z;

        float yMin = 0f;
        float yMax = td.size.y;

        int gx = Mathf.CeilToInt(tw / voxelSize) + 1;
        int gy = Mathf.CeilToInt((yMax - yMin) / voxelSize) + 1;
        int gz = Mathf.CeilToInt(tl / voxelSize) + 1;

        long voxelCount = (long)gx * gy * gz;
        if (voxelCount > 25_000_000)
        {
            Debug.LogError($"[CaveGenerator] Grid {gx}×{gy}×{gz} ({voxelCount / 1_000_000}M voxels) is too large. Increase voxelSize.");
            return null;
        }
        if (voxelCount > 10_000_000)
            Debug.LogWarning($"[CaveGenerator] Grid {gx}×{gy}×{gz} ({voxelCount / 1_000_000}M voxels) is large — generation may be slow.");

        Vector2[] centers = FindMountainEntrances(terrain, tg, tw, tl);
        Debug.Log($"[CaveGenerator] Sampling {gx}×{gy}×{gz} grid — {centers.Length} cave centre(s) on mountain slope(s).");

        float[] d         = SampleDensity(gx, gy, gz, origin, tw, tl, yMin, terrain, tg.seed, centers);
        var     entrances = CollectEntrances(d, gx, gy, gz, origin, tw, tl, yMin, terrain);
        Mesh    mesh      = MarchCubes(d, gx, gy, gz, origin, yMin);
        if (mesh != null) mesh = TrimEntranceCaps(mesh, entrances, terrain);
        ApplyTerrainHoles(entrances, origin, tw, tl, terrain);

        if (mesh == null)
        {
            int above = 0, below = 0;
            foreach (float v in d) { if (v >= threshold) above++; else below++; }
            Debug.LogWarning($"[CaveGenerator] No geometry. Voxels above threshold: {above}, below: {below}. " +
                $"Cave centres: {centers.Length}. " +
                (above == 0  ? "All solid — cave centre may be over a low/underwater area, or maxCaveDepth is too small for your terrain scale." :
                 below == 0  ? "All air — threshold is too low, raise it toward 0.50." :
                               "Mixed field but no surface found — check MarchingTables."));
        }
        return mesh;
    }

    private List<(float wx, float wz, float depth)> CollectEntrances(
        float[] d, int gx, int gy, int gz,
        Vector3 origin, float tw, float tl, float yMin, Terrain terrain)
    {
        var candidates = new List<(float wx, float wz, float depth, float extent)>();

        for (int iz = 0; iz < gz; iz++)
        for (int ix = 0; ix < gx; ix++)
        {
            float wx    = origin.x + ix * voxelSize;
            float wz    = origin.z + iz * voxelSize;
            float surfY = origin.y + terrain.SampleHeight(new Vector3(wx, 0f, wz));

            int topIy = -1;
            for (int iy = gy - 1; iy >= 0; iy--)
            {
                float depth = surfY - (origin.y + yMin + iy * voxelSize);
                if (depth < 0f)        continue;
                if (depth > holeDepth) break;
                if (d[ix + iz * gx + iy * gx * gz] >= threshold) { topIy = iy; break; }
            }
            if (topIy < 0) continue;

            float topDepth = surfY - (origin.y + yMin + topIy * voxelSize);
            float extent   = 0f;
            for (int iy = topIy - 1; iy >= 0; iy--)
            {
                if (d[ix + iz * gx + iy * gx * gz] < threshold) break;
                extent = (surfY - (origin.y + yMin + iy * voxelSize)) - topDepth;
            }
            if (extent < minCaveExtent) continue;

            candidates.Add((wx + voxelSize * 0.5f, wz + voxelSize * 0.5f, topDepth, extent));
        }

        candidates.Sort((a, b) => b.extent.CompareTo(a.extent));
        int   limit  = Mathf.Max(1, maxEntrances);
        float mergeR = holeRadius * 4f;
        var   accepted = new List<(float wx, float wz, float depth)>(limit);

        foreach (var c in candidates)
        {
            if (accepted.Count >= limit) break;
            bool tooClose = false;
            foreach (var a in accepted)
            {
                float ddx = c.wx - a.wx, ddz = c.wz - a.wz;
                if (ddx * ddx + ddz * ddz < mergeR * mergeR) { tooClose = true; break; }
            }
            if (!tooClose) accepted.Add((c.wx, c.wz, c.depth));
        }

        Debug.Log($"[CaveGenerator] {accepted.Count}/{candidates.Count} entrance(s) selected (maxEntrances={limit}).");
        return accepted;
    }

    // marching cubes leaves a "lid" of triangles where the cave air meets the forced-solid
    // band at the surface. drop the ones inside an entrance footprint so you can see/walk in.
    // doing it as a mesh pass avoids spawning above-ground tube geometry.
    private Mesh TrimEntranceCaps(Mesh source,
        List<(float wx, float wz, float depth)> entrances, Terrain terrain)
    {
        if (entrances.Count == 0) return source;

        Vector3[] verts   = source.vertices;
        int[]     srcTris = source.triangles;
        var       keep    = new List<int>(srcTris.Length);
        float     capR2   = (holeRadius + voxelSize) * (holeRadius + voxelSize);

        for (int i = 0; i < srcTris.Length; i += 3)
        {
            Vector3 c = (verts[srcTris[i]] + verts[srcTris[i + 1]] + verts[srcTris[i + 2]]) / 3f;

            bool isCap = false;
            foreach (var (ewx, ewz, _) in entrances)
            {
                float dx = c.x - ewx, dz = c.z - ewz;
                if (dx * dx + dz * dz > capR2) continue;

                float surfY = terrain.transform.position.y
                            + terrain.SampleHeight(new Vector3(c.x, 0f, c.z));
                if (c.y >= surfY - voxelSize) { isCap = true; break; }
            }

            if (!isCap)
            {
                keep.Add(srcTris[i]);
                keep.Add(srcTris[i + 1]);
                keep.Add(srcTris[i + 2]);
            }
        }

        var mesh = new Mesh { name = "CaveMesh", indexFormat = source.indexFormat };
        mesh.vertices = verts;
        mesh.SetTriangles(keep, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void ApplyTerrainHoles(List<(float wx, float wz, float depth)> entrances,
        Vector3 origin, float tw, float tl, Terrain terrain)
    {
        TerrainData td       = terrain.terrainData;
        int         holesRes = td.holesResolution;
        int         hradius  = Mathf.Max(1, Mathf.RoundToInt((holeRadius / tw) * holesRes));

        var holes = new bool[holesRes, holesRes];
        for (int z = 0; z < holesRes; z++)
            for (int x = 0; x < holesRes; x++)
                holes[z, x] = true;

        foreach (var (wx, wz, _) in entrances)
        {
            float ncx = (wx - origin.x) / tw;
            float ncz = (wz - origin.z) / tl;
            int   hcx = Mathf.RoundToInt(ncx * holesRes);
            int   hcz = Mathf.RoundToInt(ncz * holesRes);

            for (int dz = -hradius; dz <= hradius; dz++)
            for (int dx = -hradius; dx <= hradius; dx++)
            {
                if (dx * dx + dz * dz > hradius * hradius) continue;
                holes[Mathf.Clamp(hcz + dz, 0, holesRes - 1),
                      Mathf.Clamp(hcx + dx, 0, holesRes - 1)] = false;
            }
        }

        td.SetHoles(0, 0, holes);
        CarveEntranceRamps(entrances, origin, tw, tl, terrain);
    }

    // scoop a sloped bowl into the heightmap around each hole so the player can just walk in
    // instead of dropping straight down a vertical shaft
    private void CarveEntranceRamps(
        System.Collections.Generic.List<(float wx, float wz, float depth)> entrances,
        Vector3 origin, float tw, float tl, Terrain terrain)
    {
        if (rampRadius <= 0f || entrances.Count == 0) return;

        TerrainData td   = terrain.terrainData;
        int         hRes = td.heightmapResolution;
        float       th   = td.size.y;

        float hRadCells  = (holeRadius / tw) * (hRes - 1);
        float rRadCells  = (rampRadius  / tw) * (hRes - 1);
        float bandCells  = Mathf.Max(1f, rRadCells - hRadCells);

        foreach (var (wx, wz, depth) in entrances)
        {
            float ncx = (wx - origin.x) / tw;
            float ncz = (wz - origin.z) / tl;
            int   cx  = Mathf.RoundToInt(ncx * (hRes - 1));
            int   cz  = Mathf.RoundToInt(ncz * (hRes - 1));
            int   rad = Mathf.CeilToInt(rRadCells);

            int x0 = Mathf.Max(0, cx - rad), x1 = Mathf.Min(hRes - 1, cx + rad);
            int z0 = Mathf.Max(0, cz - rad), z1 = Mathf.Min(hRes - 1, cz + rad);

            float[,] h         = td.GetHeights(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
            float    normDepth = depth / th;

            for (int dz = 0; dz < z1 - z0 + 1; dz++)
            for (int dx = 0; dx < x1 - x0 + 1; dx++)
            {
                float dist = Mathf.Sqrt((x0 + dx - cx) * (x0 + dx - cx) +
                                        (z0 + dz - cz) * (z0 + dz - cz));

                if (dist > rRadCells) continue;
                if (dist < hRadCells) { h[dz, dx] = Mathf.Max(0f, h[dz, dx] - normDepth); continue; }

                float t      = 1f - Mathf.Clamp01((dist - hRadCells) / bandCells);
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                h[dz, dx]    = Mathf.Max(0f, h[dz, dx] - normDepth * smooth);
            }

            td.SetHeights(x0, z0, h);
        }
    }

    private float[] SampleDensity(int gx, int gy, int gz, Vector3 origin,
        float tw, float tl, float yMin, Terrain terrain, int seed, Vector2[] centers)
    {
        float[] d    = new float[gx * gy * gz];
        float   sOff = seed * 0.317f;

        for (int iz = 0; iz < gz; iz++)
        for (int iy = 0; iy < gy; iy++)
        for (int ix = 0; ix < gx; ix++)
        {
            float wx = origin.x + ix * voxelSize;
            float wy = origin.y + yMin + iy * voxelSize;
            float wz = origin.z + iz * voxelSize;

            float localX = wx - origin.x;
            float localZ = wz - origin.z;
            float minDist = float.MaxValue;
            foreach (var c in centers)
            {
                float dx = localX - c.x, dz = localZ - c.y;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist < minDist) minDist = dist;
            }

            // outside every cave region, or above ground / below the cave band -> solid rock
            if (minDist >= caveRadius) { d[ix + iz * gx + iy * gx * gz] = 0f; continue; }

            float surfY = origin.y + terrain.SampleHeight(new Vector3(wx, 0f, wz));
            float depth = surfY - wy;

            if (depth < 0f || depth > maxCaveDepth)
            {
                d[ix + iz * gx + iy * gx * gz] = 0f;
                continue;
            }

            // fade toward solid at the bottom of the band only – no ceiling fade, so caves
            // are allowed to break through to the surface and make natural skylights
            float fade   = Mathf.Clamp01((maxCaveDepth - depth) / fadeZone);

            float depthT = Mathf.Clamp01(depth / maxCaveDepth);

            // warp the sample coords before reading noise – gives twisting tunnels instead of blobs

            float px = wx * noiseScale + sOff;
            float py = wy * noiseScale + sOff + 17.3f;
            float pz = wz * noiseScale + sOff + 31.7f;

            float wx2 = (Noise3D(px + 1.7f,  py + 9.2f,  pz + 3.4f) - 0.5f) * warpStrength;
            float wy2 = (Noise3D(px + 8.3f,  py + 2.8f,  pz + 5.1f) - 0.5f) * warpStrength;
            float wz2 = (Noise3D(px + 4.1f,  py + 6.7f,  pz + 1.9f) - 0.5f) * warpStrength;

            float n = Noise3D(px + wx2, py + wy2, pz + wz2);
            if (octaves >= 2) n = n * 0.6f + Noise3D(px * 2.1f + wx2, py * 2.1f + wy2, pz * 2.1f + wz2) * 0.3f
                                            + Noise3D(px * 4.3f,       py * 4.3f,       pz * 4.3f)       * 0.1f;

            float regionFade = caveEdgeFade > 0f
                ? Mathf.Clamp01((caveRadius - minDist) / caveEdgeFade)
                : 1f;

            d[ix + iz * gx + iy * gx * gz] = (n + depthT * 0.1f) * fade * regionFade;
        }
        return d;
    }

    // pick each cave centre by finding a high peak, then walking downhill until we're partway
    // down the slope. that puts entrances on the mountainside, not on the summit or in a valley.
    private Vector2[] FindMountainEntrances(Terrain terrain, TerrainGenerator tg, float tw, float tl)
    {
        TerrainData td   = terrain.terrainData;
        Vector3     orig = terrain.transform.position;
        float waterH = tg.waterNormalizedLevel * td.size.y;
        float minH   = waterH + maxCaveDepth + holeDepth;
        float margin = Mathf.Max(50f, caveRadius * 0.5f);
        float step   = voxelSize * 1.5f;

        var result = new List<Vector2>(caveCount);

        for (int ci = 0; ci < caveCount; ci++)
        {
            int   scanRes = 100;
            float peakH   = -1f;
            float peakX   = tw * 0.5f, peakZ = tl * 0.5f;

            for (int sz = 0; sz <= scanRes; sz++)
            for (int sx = 0; sx <= scanRes; sx++)
            {
                float wx = margin + (tw - 2f * margin) * sx / scanRes;
                float wz = margin + (tl - 2f * margin) * sz / scanRes;

                bool tooClose = false;
                foreach (var c in result)
                {
                    float ddx = wx - c.x, ddz = wz - c.y;
                    if (ddx * ddx + ddz * ddz < caveRadius * caveRadius) { tooClose = true; break; }
                }
                if (tooClose) continue;

                float h = terrain.SampleHeight(orig + new Vector3(wx, 0f, wz));
                if (h > peakH) { peakH = h; peakX = wx; peakZ = wz; }
            }

            if (peakH < minH)
            {
                Debug.LogWarning($"[CaveGenerator] Cave {ci + 1}: no terrain above minimum height " +
                    $"({minH:F0} units). Try reducing maxCaveDepth or holeDepth.");
                break;
            }

            float targetH = Mathf.Lerp(waterH, peakH, entranceSlopeTarget);
            float cx = peakX, cz = peakZ;
            float saveX = cx, saveZ = cz;

            for (int i = 0; i < 4000; i++)
            {
                float h = terrain.SampleHeight(orig + new Vector3(cx, 0f, cz));
                if (h >= minH) { saveX = cx; saveZ = cz; } // remember the last spot with enough rock below it
                if (h <= targetH) break;

                // steepest-descent step to the lowest neighbour
                float bestDrop = 0f, bx = cx, bz = cz;
                for (int dz2 = -1; dz2 <= 1; dz2++)
                for (int dx2 = -1; dx2 <= 1; dx2++)
                {
                    if (dx2 == 0 && dz2 == 0) continue;
                    float nx = cx + dx2 * step, nz = cz + dz2 * step;
                    if (nx < margin || nx > tw - margin || nz < margin || nz > tl - margin) continue;
                    float nh   = terrain.SampleHeight(orig + new Vector3(nx, 0f, nz));
                    float drop = h - nh;
                    if (drop > bestDrop) { bestDrop = drop; bx = nx; bz = nz; }
                }

                if (bx == cx && bz == cz) break;
                cx = bx; cz = bz;
            }

            result.Add(new Vector2(saveX, saveZ));
            float placed = terrain.SampleHeight(orig + new Vector3(saveX, 0f, saveZ));
            Debug.Log($"[CaveGenerator] Cave {ci + 1} → ({saveX:F0}, {saveZ:F0}), " +
                $"height {placed:F0}  (peak {peakH:F0}, slope target {targetH:F0}).");
        }

        if (result.Count < caveCount)
            Debug.LogWarning($"[CaveGenerator] Only placed {result.Count}/{caveCount} caves — " +
                "terrain may lack enough high ground. Try a larger terrain or smaller caveCount.");

        return result.ToArray();
    }

    // get 3D perlin noise by sampling multiple 2D layers
    private static float Noise3D(float x, float y, float z) =>
        (Mathf.PerlinNoise(x,        y)        +
         Mathf.PerlinNoise(y + 43.7f, z)        +
         Mathf.PerlinNoise(x + 17.3f, z + 8.1f) +
         Mathf.PerlinNoise(y + 31.2f, x + 55.4f)) * 0.25f;

    private static readonly Vector3[] CornerOffsets =
    {
        new(0,0,0), new(1,0,0), new(1,1,0), new(0,1,0),
        new(0,0,1), new(1,0,1), new(1,1,1), new(0,1,1)
    };

    private static readonly int[,] EdgeCorners =
    {
        {0,1},{1,2},{2,3},{3,0},
        {4,5},{5,6},{6,7},{7,4},
        {0,4},{1,5},{2,6},{3,7}
    };

    private Mesh MarchCubes(float[] d, int gx, int gy, int gz, Vector3 origin, float yMin)
    {
        var verts = new List<Vector3>(65536);
        var tris  = new List<int>(65536);

        float[] cube = new float[8];

        for (int iz = 0; iz < gz - 1; iz++)
        for (int iy = 0; iy < gy - 1; iy++)
        for (int ix = 0; ix < gx - 1; ix++)
        {
            cube[0] = d[ ix      +  iz      * gx +  iy      * gx * gz];
            cube[1] = d[(ix + 1) +  iz      * gx +  iy      * gx * gz];
            cube[2] = d[(ix + 1) +  iz      * gx + (iy + 1) * gx * gz];
            cube[3] = d[ ix      +  iz      * gx + (iy + 1) * gx * gz];
            cube[4] = d[ ix      + (iz + 1) * gx +  iy      * gx * gz];
            cube[5] = d[(ix + 1) + (iz + 1) * gx +  iy      * gx * gz];
            cube[6] = d[(ix + 1) + (iz + 1) * gx + (iy + 1) * gx * gz];
            cube[7] = d[ ix      + (iz + 1) * gx + (iy + 1) * gx * gz];

            int cfg = 0;
            for (int i = 0; i < 8; i++)
                if (cube[i] >= threshold) cfg |= 1 << i;

            if (cfg == 0 || cfg == 255) continue;

            int eMask = MarchingTables.EdgeTable[cfg];
            if (eMask == 0) continue;

            float bx = origin.x + ix * voxelSize;
            float by = origin.y + yMin + iy * voxelSize;
            float bz = origin.z + iz * voxelSize;
            var   b  = new Vector3(bx, by, bz);

            var ev = new Vector3[12];
            for (int e = 0; e < 12; e++)
            {
                if ((eMask & (1 << e)) == 0) continue;
                int ca = EdgeCorners[e, 0], cb = EdgeCorners[e, 1];
                float da = cube[ca], db = cube[cb];
                float t  = Mathf.Approximately(db - da, 0f) ? 0.5f
                         : Mathf.Clamp01((threshold - da) / (db - da));
                ev[e] = b + Vector3.Lerp(CornerOffsets[ca], CornerOffsets[cb], t) * voxelSize;
            }

            int[] row = MarchingTables.TriTable[cfg];
            for (int i = 0; i < row.Length && row[i] != -1; i += 3)
            {
                int vb = verts.Count;
                verts.Add(ev[row[i]]);
                verts.Add(ev[row[i + 1]]);
                verts.Add(ev[row[i + 2]]);
                tris.Add(vb); tris.Add(vb + 1); tris.Add(vb + 2);
            }
        }

        if (verts.Count == 0) return null;

        var mesh = new Mesh { name = "CaveMesh", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
