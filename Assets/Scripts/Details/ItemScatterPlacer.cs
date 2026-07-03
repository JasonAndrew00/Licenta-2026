using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemScatterPlacer : WorldDetailPlacer
{
    [Serializable]
    public class ItemEntry
    {
        public ItemData item;
        [Min(1)] public int minQuantity = 1;
        [Min(1)] public int maxQuantity = 1;
        [Tooltip("Normalised terrain-height band this item may appear in.")]
        [Range(0f, 1f)] public float minNormHeight = 0f;
        [Range(0f, 1f)] public float maxNormHeight = 1f;
    }

    [Header("Items")]
    [Tooltip("Each entry scatters an item's worldPrefab with a random quantity in its range.")]
    public ItemEntry[] items;

    protected override int VariantCount => items?.Length ?? 0;

    protected override GameObject GetPrefab(int variantIndex) =>
        (items != null && variantIndex >= 0 && variantIndex < items.Length)
            ? items[variantIndex].item?.worldPrefab
            : null;

    protected override int SelectVariant(float normHeight, float weight, System.Random rng)
    {
        if (items == null || items.Length == 0) return -1;

        var eligible = new List<int>();
        for (int i = 0; i < items.Length; i++)
        {
            var e = items[i];
            if (e.item == null || e.item.worldPrefab == null) continue;
            if (normHeight < e.minNormHeight || normHeight > e.maxNormHeight) continue;
            eligible.Add(i);
        }

        if (eligible.Count == 0) return -1;
        return eligible[rng.Next(eligible.Count)];
    }

    protected override void OnSpawned(GameObject instance, int spotIndex, int variantIndex)
    {
        if (items == null || variantIndex < 0 || variantIndex >= items.Length) return;

        var wi = instance.GetComponent<WorldItem>();
        if (wi == null)
        {
            Debug.LogWarning($"[ItemScatterPlacer] '{instance.name}' has no WorldItem component — it won't be pickable.");
            return;
        }

        ItemEntry entry = items[variantIndex];
        // seed off the spot index for same seed
        int max = Mathf.Max(entry.minQuantity, entry.maxQuantity);
        var rng = new System.Random(seed ^ (spotIndex * 397));

        wi.itemData = entry.item;
        wi.quantity = rng.Next(entry.minQuantity, max + 1);
    }
}
