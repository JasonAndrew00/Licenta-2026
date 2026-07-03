using UnityEngine;

public class BuildingPiece : MonoBehaviour
{
    public BuildingPieceData data;

    public SnapSocket[] Sockets    { get; private set; }
    public float        Health     { get; private set; }
    public float        MaxHealth{get { return data != null ? data.maxHealth : 100f; }}

    private void Awake()
    {
        Sockets = GetComponentsInChildren<SnapSocket>();
        Health  = MaxHealth;
    }

    public void TakeDamage(float baseDamage, ToolType tool)
    {
        float multiplier = GetMultiplier(tool);
        Health -= baseDamage * multiplier;
        if (Health <= 0f)
        {
            BuildingGraph.Instance?.OnPieceDestroyed();
            DropMaterials();
            Destroy(gameObject);
        }
    }

    public void CollapseDestroy()
    {
        DropMaterials();
        Destroy(gameObject);
    }

    public void SetHealth(float h)
    {
        Health = Mathf.Clamp(h, 0f, MaxHealth);
    }

    private float GetMultiplier(ToolType tool)
    {
        if (data?.toolMultipliers == null) return 1f;
        foreach (var entry in data.toolMultipliers)
            if (entry.tool == tool) return entry.multiplier;
        return 1f;
    }

    private void DropMaterials()
    {
        if (data?.costs == null) return;
        foreach (var cost in data.costs)
        {
            if (cost.item?.worldPrefab == null) continue;
            Vector3 pos = transform.position + Vector3.up;
            var go = Instantiate(cost.item.worldPrefab, pos, Quaternion.identity);
            var wi = go.GetComponent<WorldItem>();
            if (wi != null) { wi.itemData = cost.item; wi.quantity = cost.amount; wi.EnableFallPhysics(); }
        }
    }
}
