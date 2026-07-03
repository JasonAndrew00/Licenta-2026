using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

[System.Serializable]
public class TerrainColorBand
{
    public string name = "Band";
    public Color  color = Color.green;
    [Tooltip("Upper edge of this band as a fraction of full terrain height (0-1). Ignored for the top band.")]
    [Range(0f, 1f)] public float maxNormHeight = 1f;
}

[ExecuteAlways]
[RequireComponent(typeof(Terrain))]
public class TerrainGenerator : MonoBehaviour
{
    [Header("Seed")]
    public int seed = 42;

    [Header("Terrain")]
    [Tooltip("Must be 2^n + 1, e.g. 129, 257, 513, 1025. Nearest valid value is used.")]
    public int heightmapResolution = 1025;
    public float terrainWidth  = 3000f;
    public float terrainLength = 3000f;
    public float terrainHeight = 150f;

    [Header("Noise")]
    public NoiseType noiseType = NoiseType.Standard;
    [Tooltip("Zoom — larger = broader hills.")]
    public float scale = 250f;
    [Range(1, 8)]
    public int octaves = 6;
    [Range(0f, 1f)]
    public float persistence = 0.5f;
    public float lacunarity = 2f;

    [Header("Island Shape")]
    [Tooltip("Where the coastline sits as a fraction of the terrain half-width (0 = centre, 1 = edge). 0.65 leaves ocean visible around the whole island.")]
    [Range(0.1f, 1.2f)] public float coastRadius = 0.65f;
    [Tooltip("Steepness of the coast drop-off. Low (~4) = gradual beach slope. High (~30) = near-vertical cliff into ocean.")]
    [Range(1f, 50f)]    public float coastSharpness = 10f;
    [Tooltip("Raise normalised height to this power before applying falloff. Flattens lowlands, sharpens peaks. 3-4 gives convincing results.")]
    [Range(1f, 8f)]     public float redistributionPower = 3f;
    [Tooltip("Fraction of terrainHeight where the water plane sits. Only affects water position.")]
    [Range(0.05f, 0.5f)] public float waterNormalizedLevel = 0.2f;
    [Tooltip("Minimum normalized height of island terrain. Higher than waterNormalizedLevel = more land above water. Lower = coastal areas submerged.")]
    [Range(0.0f, 0.5f)]  public float islandBaseLevel = 0.2f;

    [Header("Rivers")]
    public bool enableRivers = true;
    [Tooltip("Flat-bed half-width in world units at narrow sections (tributaries). On a 3000-unit terrain, 20-40 is a good starting point.")]
    public float riverSourceWidth   = 25f;
    [Tooltip("Flat-bed half-width in world units at wide sections (main channel). On a 3000-unit terrain, 60-120 is a good starting point.")]
    public float riverMouthWidth    = 80f;
    [Range(0.001f, 0.05f)]
    [Tooltip("Fraction of terrain cells that must drain through a point to become a river. Lower = more branches; higher = only main valleys.")]
    public float riverDensity       = 0.005f;
    [Range(0.005f, 0.05f)]
    [Tooltip("Normalised depth of the channel bed below the water plane. Larger = bed sits more firmly under water (less z-fighting), but slightly stronger carving.")]
    public float riverChannelDepth  = 0.015f;
    [Range(1f, 12f)]
    [Tooltip("Horizontal metres of bank per vertical metre of drop. Higher = gentler banks (no canyon walls) but wider valleys. 4 ≈ 14° slope.")]
    public float riverBankSlope     = 4f;
    [Range(0.02f, 0.2f)]
    [Tooltip("Hard cap on bank footprint as a fraction of terrain side. Prevents brushes blowing up over very tall terrain.")]
    public float riverMaxBankFraction = 0.08f;

    [Header("Tree Density Noise")]
    [Tooltip("World-unit size of forest patches. 300 = patches ~300m wide.")]
    public float treeDensityScale     = 300f;
    [Range(1, 6)]
    public int   treeDensityOctaves   = 4;
    [Range(0f, 1f)]
    [Tooltip("Noise values below this are open ground — no trees.")]
    public float treeDensityThreshold = 0.45f;

    [Header("Colouring")]
    [Tooltip("Paint the terrain with height/slope based colours (splatmap) after generating.")]
    public bool enableColouring = true;
    [Tooltip("Height bands, low → high. Each becomes a TerrainLayer; adjacent bands cross-fade.")]
    public TerrainColorBand[] colorBands =
    {
        new TerrainColorBand { name = "Sand",  color = new Color(0.76f, 0.70f, 0.50f), maxNormHeight = 0.27f },
        new TerrainColorBand { name = "Grass", color = new Color(0.28f, 0.45f, 0.18f), maxNormHeight = 0.50f },
        new TerrainColorBand { name = "Rock",  color = new Color(0.42f, 0.38f, 0.34f), maxNormHeight = 0.72f },
        new TerrainColorBand { name = "Snow",  color = new Color(0.92f, 0.93f, 0.96f), maxNormHeight = 1.00f },
    };
    [Tooltip("Cross-fade half-width between bands, as a fraction of terrain height. Larger = softer transitions.")]
    [Range(0.005f, 0.2f)] public float bandBlend = 0.04f;
    [Tooltip("Colour used on steep slopes (cliffs), blended over the height bands.")]
    public Color slopeRockColor = new Color(0.34f, 0.30f, 0.27f);
    [Tooltip("Slope angle (degrees) where cliff rock starts fading in.")]
    [Range(0f, 90f)] public float slopeRockStartAngle = 28f;
    [Tooltip("Slope angle (degrees) where cliff rock fully takes over.")]
    [Range(0f, 90f)] public float slopeRockEndAngle = 45f;
    [Tooltip("Splatmap resolution. Higher = finer colour detail but more memory. Rounded to a power of two.")]
    public int alphamapResolution = 512;

    private TerrainLayer[] _runtimeLayers;

    public float GetTreeDensity(float normX, float normZ)
    {
        int   densitySeed = seed + 1000;
        float value = 0f, amplitude = 1f, frequency = 1f, maxVal = 0f;
        for (int i = 0; i < treeDensityOctaves; i++)
        {
            float px = normX * terrainWidth  / treeDensityScale * frequency + densitySeed * 0.137f;
            float pz = normZ * terrainLength / treeDensityScale * frequency + densitySeed * 0.137f + 31.7f;
            value  += Mathf.PerlinNoise(px, pz) * amplitude;
            maxVal += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return value / maxVal;
    }

    public void Generate()
    {
        Terrain terrain = GetComponent<Terrain>();

#if UNITY_EDITOR
        if (!Application.isPlaying)
            EnsureTerrainData(terrain);
#endif

        TerrainData data = terrain.terrainData;
        if (data == null)
        {
            Debug.LogError("[TerrainGenerator] No TerrainData assigned. Cannot generate.");
            return;
        }

        int res = NearestHeightmapResolution(heightmapResolution);

        if (data.heightmapResolution != res)
            data.heightmapResolution = res;

        data.size = new Vector3(terrainWidth, terrainHeight, terrainLength);

        float[,] heights = NoiseMap.Generate(res, res, seed, scale, octaves, persistence, lacunarity, noiseType);

        // copy the fields into locals – the Parallel.For threads can't touch MonoBehaviour state
        float halfRes              = (res - 1) * 0.5f;
        float capIslandBase        = islandBaseLevel;
        float capRedistribution    = redistributionPower;
        float capCoastSharpness    = coastSharpness;
        float capCoastRadius       = coastRadius;

        Parallel.For(0, res, y =>
        {
            for (int x = 0; x < res; x++)
            {
                float h       = heights[y, x];
                float islandH = Mathf.Lerp(capIslandBase, 1f, Mathf.Pow(h, capRedistribution));

                // radial sigmoid falloff pulls the edges down into ocean so we get an island
                float dx      = (x - halfRes) / halfRes;
                float dy      = (y - halfRes) / halfRes;
                float d       = Mathf.Sqrt(dx * dx + dy * dy);
                float falloff = 1f / (1f + Mathf.Exp(capCoastSharpness * (d - capCoastRadius)));

                heights[y, x] = Mathf.Clamp01(Mathf.Lerp(0f, islandH, falloff));
            }
        });

        if (enableRivers)
            TraceAndCarveRivers(heights, res);

        data.SetHeights(0, 0, heights);

        if (enableColouring)
            PaintSplatmap(data);

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            GetComponent<TreePlacer>()?.ClearInEditor();
            UnityEditor.EditorUtility.SetDirty(data);
            UnityEditor.AssetDatabase.SaveAssets();
        }
#endif
    }

    private void PaintSplatmap(TerrainData data)
    {
        if (colorBands == null || colorBands.Length == 0) return;

        int bandCount  = colorBands.Length;
        int rockLayer  = bandCount;
        int layerCount = bandCount + 1;

        EnsureTerrainMaterial(GetComponent<Terrain>());
        EnsureColorLayers(data, layerCount);

        int aRes = Mathf.Clamp(Mathf.ClosestPowerOfTwo(alphamapResolution), 16, 2048);
        if (data.alphamapResolution != aRes) data.alphamapResolution = aRes;

        int   w        = data.alphamapWidth;
        int   h        = data.alphamapHeight;
        float terrainY = data.size.y;

        float[,,] map = new float[h, w, layerCount];

        for (int y = 0; y < h; y++)
        {
            float ny = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float nx     = x / (float)(w - 1);
                float height = data.GetInterpolatedHeight(nx, ny) / terrainY;
                float slope  = data.GetSteepness(nx, ny);

                float total = 0f;
                for (int i = 0; i < bandCount; i++)
                {
                    float lower = (i == 0)              ? float.NegativeInfinity : colorBands[i - 1].maxNormHeight;
                    float upper = (i == bandCount - 1)  ? float.PositiveInfinity : colorBands[i].maxNormHeight;

                    float lowSide  = float.IsNegativeInfinity(lower) ? 1f : Smooth(lower - bandBlend, lower + bandBlend, height);
                    float highSide = float.IsPositiveInfinity(upper) ? 1f : 1f - Smooth(upper - bandBlend, upper + bandBlend, height);

                    float wgt = Mathf.Clamp01(lowSide * highSide);
                    map[y, x, i] = wgt;
                    total += wgt;
                }

                if (total <= 0.0001f) { map[y, x, 0] = 1f; total = 1f; } // fallback so a cell is never blank

                // fade cliff rock in over the height bands, then renormalise so weights sum to 1
                float rock = Smooth(slopeRockStartAngle, slopeRockEndAngle, slope);
                float inv  = (1f - rock) / total;
                for (int i = 0; i < bandCount; i++) map[y, x, i] *= inv;
                map[y, x, rockLayer] = rock;
            }
        }

        data.SetAlphamaps(0, 0, map);

        string matName = GetComponent<Terrain>()?.materialTemplate?.shader?.name ?? "<none>";
        Debug.Log($"[TerrainGenerator] Painted splatmap {w}x{h} with {layerCount} layers. Terrain shader = '{matName}'.");
    }

    // URP won't render terrain layers unless the material is an actual terrain shader bruh
    // swap in URP Terrain/Lit if whatever's assigned isn't one
    private void EnsureTerrainMaterial(Terrain terrain)
    {
        if (terrain == null) return;

        Material  mat    = terrain.materialTemplate;
        string    shader = mat != null && mat.shader != null ? mat.shader.name : "";
        bool      ok     = shader.IndexOf("Terrain", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (ok) return;

        Shader urp = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (urp == null)
        {
            Debug.LogWarning("[TerrainGenerator] Could not find 'Universal Render Pipeline/Terrain/Lit' shader. " +
                             "Assign a URP terrain material to the Terrain manually so colours render.");
            return;
        }

        terrain.materialTemplate = new Material(urp) { hideFlags = HideFlags.DontSave };
        Debug.Log($"[TerrainGenerator] Terrain material was '{(string.IsNullOrEmpty(shader) ? "<none>" : shader)}' — " +
                  "swapped to URP Terrain/Lit so splatmap colours render.");
    }

    private void EnsureColorLayers(TerrainData data, int layerCount)
    {
#if UNITY_EDITOR
        // in edit mode the memory-only DontSave layers don't render reliably :/
        //  write real texture/layer assets the editor can actually display
        if (!Application.isPlaying)
        {
            data.terrainLayers = BuildPersistentLayers(layerCount);
            return;
        }
#endif
        if (_runtimeLayers == null || _runtimeLayers.Length != layerCount)
        {
            _runtimeLayers = new TerrainLayer[layerCount];
            for (int i = 0; i < layerCount; i++)
            {
                _runtimeLayers[i] = new TerrainLayer
                {
                    hideFlags      = HideFlags.DontSave,
                    tileSize       = new Vector2(15f, 15f),
                    diffuseTexture = MakeSolidTexture(LayerColor(i)),
                };
            }
        }
        else
        {
            for (int i = 0; i < layerCount; i++)
                UpdateSolidTexture(_runtimeLayers[i].diffuseTexture, LayerColor(i));
        }

        data.terrainLayers = _runtimeLayers;
    }

#if UNITY_EDITOR
    private TerrainLayer[] BuildPersistentLayers(int layerCount)
    {
        const string root = "Assets/Generated";
        const string dir  = root + "/TerrainLayers";
        if (!UnityEditor.AssetDatabase.IsValidFolder(root))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Generated");
        if (!UnityEditor.AssetDatabase.IsValidFolder(dir))
            UnityEditor.AssetDatabase.CreateFolder(root, "TerrainLayers");

        var layers = new TerrainLayer[layerCount];
        for (int i = 0; i < layerCount; i++)
        {
            string name = i < colorBands.Length
                ? $"{i:00}_{SanitizeName(colorBands[i].name)}"
                : $"{i:00}_SlopeRock";
            Color c = LayerColor(i);

            string texPath = $"{dir}/{name}.png";
            var tmp = MakeSolidTexture(c);
            System.IO.File.WriteAllBytes(texPath, tmp.EncodeToPNG());
            DestroyImmediate(tmp);
            UnityEditor.AssetDatabase.ImportAsset(texPath);
            var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string layerPath = $"{dir}/{name}.terrainlayer";
            var layer = UnityEditor.AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                UnityEditor.AssetDatabase.CreateAsset(layer, layerPath);
            }
            layer.diffuseTexture = tex;
            layer.tileSize       = new Vector2(15f, 15f);
            UnityEditor.EditorUtility.SetDirty(layer);

            layers[i] = layer;
        }

        UnityEditor.AssetDatabase.SaveAssets();
        return layers;
    }

    private static string SanitizeName(string s)
    {
        if (string.IsNullOrEmpty(s)) return "Layer";
        foreach (char bad in System.IO.Path.GetInvalidFileNameChars())
            s = s.Replace(bad, '_');
        return s.Replace(' ', '_');
    }
#endif

    private Color LayerColor(int i) =>
        (i < colorBands.Length) ? colorBands[i].color : slopeRockColor;

    private static Texture2D MakeSolidTexture(Color c)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode  = TextureWrapMode.Repeat,
        };
        UpdateSolidTexture(tex, c);
        return tex;
    }

    private static void UpdateSolidTexture(Texture2D tex, Color c)
    {
        if (tex == null) return;
        var px = new Color[4] { c, c, c, c };
        tex.SetPixels(px);
        tex.Apply();
    }

    private static float Smooth(float a, float b, float t)
    {
        if (Mathf.Approximately(a, b)) return t >= b ? 1f : 0f;
        float u = Mathf.Clamp01((t - a) / (b - a));
        return u * u * (3f - 2f * u);
    }

    // priority-flood depression filling: process cells outward from the border, lowest first,
    // so every pit gets raised just enough to have a downhill path to the edge;
    //  rivers need this or flow accumulation dead-ends in local minima
    private static void FillDepressions(float[,] h, int res)
    {
        const float eps       = 1e-4f;
        int         total     = res * res;
        var         processed = new bool[total];
        var         heap      = new MinHeap(total);

        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            if (x == 0 || x == res - 1 || y == 0 || y == res - 1)
            {
                heap.Push(h[y, x], y * res + x);
                processed[y * res + x] = true;
            }
        }

        while (heap.Count > 0)
        {
            (float height, int idx) = heap.Pop();
            int cy = idx / res, cx = idx % res;

            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = cx + dx, ny = cy + dy;
                if (nx < 0 || nx >= res || ny < 0 || ny >= res) continue;
                int nidx = ny * res + nx;
                if (processed[nidx]) continue;

                processed[nidx] = true;
                h[ny, nx] = System.Math.Max(h[ny, nx], height + eps);
                heap.Push(h[ny, nx], nidx);
            }
        }
    }

    private struct HeapItem { public float Height; public int Index; }

    private sealed class MinHeap
    {
        private readonly HeapItem[] _data;
        public int Count { get; private set; }

        public MinHeap(int capacity) { _data = new HeapItem[capacity]; }

        public void Push(float height, int index)
        {
            _data[Count] = new HeapItem { Height = height, Index = index };
            SiftUp(Count++);
        }

        public (float, int) Pop()
        {
            var top = _data[0];
            _data[0] = _data[--Count];
            if (Count > 0) SiftDown(0);
            return (top.Height, top.Index);
        }

        private void SiftUp(int i)
        {
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (_data[p].Height <= _data[i].Height) break;
                (_data[i], _data[p]) = (_data[p], _data[i]);
                i = p;
            }
        }

        private void SiftDown(int i)
        {
            while (true)
            {
                int s = i, l = 2 * i + 1, r = 2 * i + 2;
                if (l < Count && _data[l].Height < _data[s].Height) s = l;
                if (r < Count && _data[r].Height < _data[s].Height) s = r;
                if (s == i) break;
                (_data[i], _data[s]) = (_data[s], _data[i]);
                i = s;
            }
        }
    }

    private void TraceAndCarveRivers(float[,] heights, int res)
    {
        int total = res * res;

        // work on a depression-free copy so every cell has somewhere downhill to send water
        var filled = (float[,])heights.Clone();
        FillDepressions(filled, res);

        // D8 flow: each cell points at its steepest lower neighbour
        var flowDX = new sbyte[total];
        var flowDY = new sbyte[total];

        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            float curH = filled[y, x];
            int bx = 0, by = 0; float bh = curH;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || nx >= res || ny < 0 || ny >= res) continue;
                if (filled[ny, nx] < bh) { bh = filled[ny, nx]; bx = dx; by = dy; }
            }
            int idx = y * res + x;
            flowDX[idx] = (sbyte)bx;
            flowDY[idx] = (sbyte)by;
        }

        // walk cells high to low and push each one's drainage count downstream.
        // the resulting accumulation tells how much land drains through this region
        var order = new int[total];
        for (int i = 0; i < total; i++) order[i] = i;
        System.Array.Sort(order, (a, b) =>
            filled[b / res, b % res].CompareTo(filled[a / res, a % res]));

        var accum = new int[total];
        for (int i = 0; i < total; i++) accum[i] = 1;

        foreach (int idx in order)
        {
            int dx = flowDX[idx], dy = flowDY[idx];
            if (dx == 0 && dy == 0) continue;
            int nx = (idx % res) + dx, ny = (idx / res) + dy;
            if (nx < 0 || nx >= res || ny < 0 || ny >= res) continue;
            accum[ny * res + nx] += accum[idx];
        }

        int maxAccum = 0;
        for (int i = 0; i < total; i++) if (accum[i] > maxAccum) maxAccum = accum[i];
        if (maxAccum == 0) return;

        int riverThresh = Mathf.Max(1, Mathf.RoundToInt(total * riverDensity));

        // only carve channels that actually reach the sea. walking low to high
        //  a cell inherits "reaches ocean" from its downstream neighbour - no inland canyons.
        var reachesOcean = new bool[total];
        for (int i = order.Length - 1; i >= 0; i--)
        {
            int idx = order[i];
            int y = idx / res, x = idx % res;

            if (heights[y, x] <= waterNormalizedLevel) { reachesOcean[idx] = true; continue; }

            int dxF = flowDX[idx], dyF = flowDY[idx];
            if (dxF == 0 && dyF == 0) continue;
            int nxF = x + dxF, nyF = y + dyF;
            if (nxF < 0 || nxF >= res || nyF < 0 || nyF >= res) continue;
            if (reachesOcean[nyF * res + nxF]) reachesOcean[idx] = true;
        }

        float pxPerUnit    = (res - 1) / Mathf.Min(terrainWidth, terrainLength);
        float metersPerPx  = terrainWidth / (res - 1);
        float bedTarget    = Mathf.Max(0f, waterNormalizedLevel - riverChannelDepth);
        float maxBrushPx   = riverMaxBankFraction * (res - 1);

        var target = new float[total];
        for (int i = 0; i < total; i++) target[i] = float.PositiveInfinity;

        int dbgRiverCells = 0, dbgSkippedNoOcean = 0;
        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            int idx = y * res + x;
            if (accum[idx] < riverThresh)              continue;
            if (heights[y, x] <= waterNormalizedLevel) continue;
            if (!reachesOcean[idx])                  { dbgSkippedNoOcean++; continue; }
            dbgRiverCells++;

            float t              = Mathf.Clamp01(Mathf.InverseLerp(riverThresh, maxAccum, accum[idx]));
            float channelHalfPx  = Mathf.Lerp(riverSourceWidth, riverMouthWidth, t) * pxPerUnit;

            float origH          = heights[y, x];
            float dropMeters     = Mathf.Max(0f, origH - bedTarget) * terrainHeight;
            float bankPxFromSlope = dropMeters * Mathf.Max(0.1f, riverBankSlope) / metersPerPx;
            float totalHalfPx    = Mathf.Min(channelHalfPx + bankPxFromSlope, maxBrushPx);
            totalHalfPx          = Mathf.Max(totalHalfPx, channelHalfPx);
            int   radius         = Mathf.CeilToInt(totalHalfPx);

            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || nx >= res || ny < 0 || ny >= res) continue;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float candidate;
                if (dist <= channelHalfPx)
                {
                    candidate = bedTarget;
                }
                else if (dist <= totalHalfPx)
                {
                    // smoothstep bank rising back to the local terrain height
                    // the edge of the brush meets the untouched ground with no vertical step
                    float u = (dist - channelHalfPx) / Mathf.Max(totalHalfPx - channelHalfPx, 0.001f);
                    u = u * u * (3f - 2f * u);
                    float localOrigH = Mathf.Max(heights[ny, nx], bedTarget);
                    candidate = Mathf.Lerp(bedTarget, localOrigH, u);
                }
                else continue;

                int nidx = ny * res + nx;
                if (candidate < target[nidx]) target[nidx] = candidate;
            }
        }

        Debug.Log($"[Rivers] maxAccum={maxAccum} threshold={riverThresh} riverCells={dbgRiverCells} skipped(no-ocean)={dbgSkippedNoOcean}");
        if (dbgRiverCells == 0)
        {
            Debug.LogWarning("[Rivers] No carvable river cells. Lower riverDensity, lower coastRadius, or check enableRivers.");
            return;
        }

        // rivers may only lower terrain, never raise it – otherwise a downstream cell's
        // original height would push the bed back up and you get a lumpy channel
        for (int i = 0; i < total; i++)
        {
            if (float.IsPositiveInfinity(target[i])) continue;
            int x = i % res, y = i / res;
            if (heights[y, x] <= waterNormalizedLevel) continue;
            if (target[i] < heights[y, x]) heights[y, x] = target[i];
        }
    }

    public void RandomizeSeed()
    {
        seed = Random.Range(0, 999999);
    }

#if UNITY_EDITOR
    private void EnsureTerrainData(Terrain terrain)
    {
        if (terrain.terrainData != null) return;

        TerrainData newData = new TerrainData();
        newData.heightmapResolution = NearestHeightmapResolution(heightmapResolution);
        newData.size = new Vector3(terrainWidth, terrainHeight, terrainLength);

        string path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/TerrainData.asset");
        UnityEditor.AssetDatabase.CreateAsset(newData, path);
        UnityEditor.AssetDatabase.SaveAssets();

        terrain.terrainData = newData;

        TerrainCollider col = GetComponent<TerrainCollider>();
        if (col != null) col.terrainData = newData;

        UnityEditor.EditorUtility.SetDirty(terrain);
        Debug.Log($"[TerrainGenerator] Created TerrainData at {path}");
    }
#endif

    private static int NearestHeightmapResolution(int requested)
    {
        int n = Mathf.ClosestPowerOfTwo(Mathf.Max(requested - 1, 1));
        n = Mathf.Clamp(n, 32, 4096);
        return n + 1;
    }
}
