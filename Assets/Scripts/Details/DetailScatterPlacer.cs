using System;
using System.Collections.Generic;
using UnityEngine;

public class DetailScatterPlacer : WorldDetailPlacer
{
    public enum DensityMode { Uniform, PerlinPatches }

    [Serializable]
    public class DetailType
    {
        public string     label  = "Detail";
        public GameObject  prefab;
        [Tooltip("Normalised terrain-height band this type occupies.")]
        [Range(0f, 1f)] public float minNormHeight = 0f;
        [Range(0f, 1f)] public float maxNormHeight = 1f;
        [Tooltip("Placement-weight band this type occupies (only meaningful in PerlinPatches mode).")]
        [Range(0f, 1f)] public float minWeight = 0f;
        [Range(0f, 1f)] public float maxWeight = 1f;
    }

    [Header("Detail Types")]
    [Tooltip("Each entry is a prefab plus the height/weight band it appears in. Eligible types are chosen at random per spot.")]
    public DetailType[] detailTypes;

    [Header("Density (independent of the terrain generator)")]
    public DensityMode densityMode = DensityMode.Uniform;
    [Tooltip("PerlinPatches: world-unit size of clusters. Larger = broader patches.")]
    public float patchScale = 250f;
    [Range(1, 6)]
    public int patchOctaves = 3;
    [Tooltip("PerlinPatches: weight below this = bare ground (no details).")]
    [Range(0f, 1f)] public float patchThreshold = 0.5f;

    protected override int VariantCount => detailTypes?.Length ?? 0;

    protected override GameObject GetPrefab(int variantIndex) =>
        (detailTypes != null && variantIndex >= 0 && variantIndex < detailTypes.Length)
            ? detailTypes[variantIndex].prefab
            : null;

    protected override float PlacementThreshold =>
        densityMode == DensityMode.PerlinPatches ? patchThreshold : 0f;

    protected override float GetPlacementWeight(float nx, float nz, float normHeight)
    {
        // uniform/perlin patches
        if (densityMode == DensityMode.Uniform) return 1f;

        TerrainData td = ResolveTerrain()?.terrainData;
        if (td == null) return 1f;

        float tw = td.size.x, tl = td.size.z;
        float value = 0f, amplitude = 1f, frequency = 1f, maxVal = 0f;
        int   dseed = seed + 913;
        for (int i = 0; i < patchOctaves; i++)
        {
            float px = nx * tw / patchScale * frequency + dseed * 0.137f;
            float pz = nz * tl / patchScale * frequency + dseed * 0.137f + 31.7f;
            value  += Mathf.PerlinNoise(px, pz) * amplitude;
            maxVal += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return maxVal > 0f ? value / maxVal : 1f;
    }

    protected override int SelectVariant(float normHeight, float weight, System.Random rng)
    {
        if (detailTypes == null || detailTypes.Length == 0) return -1;

        var eligible = new List<int>();
        for (int i = 0; i < detailTypes.Length; i++)
        {
            var d = detailTypes[i];
            if (d.prefab == null) continue;
            if (normHeight < d.minNormHeight || normHeight > d.maxNormHeight) continue;
            if (weight     < d.minWeight     || weight     > d.maxWeight)     continue;
            eligible.Add(i);
        }

        if (eligible.Count == 0) return -1;
        return eligible[rng.Next(eligible.Count)];
    }
}
