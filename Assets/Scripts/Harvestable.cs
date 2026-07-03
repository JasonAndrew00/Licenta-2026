using System;
using UnityEngine;

[Serializable]
public struct ItemDrop
{
    public ItemData item;
    [Min(0)] public int minAmount;
    [Min(1)] public int maxAmount;
}

public class Harvestable : MonoBehaviour
{
    public ToolType  requiredTool  = ToolType.Axe;
    [Min(1)]
    public int       hitsToHarvest = 3;
    public ItemDrop[] drops;

    [Header("Calorie Cost")]
    [Tooltip("Calories drained from the player on each successful hit.")]
    [Min(0)] public float caloriesPerHit = 1.5f;

    public int HitsRemaining { get; private set; }

    private bool _depleted;

    private void Awake() => HitsRemaining = hitsToHarvest;

    public bool TryHit(ToolType toolUsed)
    {
        if (_depleted)              return false;
        if (toolUsed != requiredTool) return false;

        HitsRemaining--;
        PlayerStats.Instance?.DrainAction(caloriesPerHit);
        if (HitsRemaining <= 0)
            Deplete();

        return true;
    }

    private void Deplete()
    {
        _depleted = true;

        foreach (var drop in drops)
        {
            if (drop.item == null) continue;
            int qty = UnityEngine.Random.Range(drop.minAmount, drop.maxAmount + 1);
            if (qty > 0)
                PlayerInteraction.Instance?.SpawnDroppedItem(drop.item, qty);
        }

        // parsed to regrowth
        var tree = GetComponent<WorldTree>();
        if (tree != null)
            tree.Chop();
        else
            Destroy(gameObject);
    }
}
