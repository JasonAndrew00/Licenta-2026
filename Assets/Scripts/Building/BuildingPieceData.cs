using System;
using UnityEngine;

[Serializable]
public class MaterialCost
{
    public ItemData item;
    [Min(1)] public int amount = 1;
}

[Serializable]
public class ToolDamageMultiplier
{
    public ToolType tool;
    [Tooltip("Damage multiplier for this tool. >1 = more effective, <1 = less effective.")]
    [Min(0)] public float multiplier = 1f;
}

[CreateAssetMenu(fileName = "NewBuildingPiece", menuName = "Building/Piece")]
public class BuildingPieceData : ScriptableObject
{
    public string        pieceName = "Piece";
    public Sprite        icon;
    public GameObject    prefab;
    public MaterialCost[] costs;

    [Header("Placement")]
    [Tooltip("Snap grid size for free (terrain) placement. 0 = no grid. Use ~0.5 for furniture, 0 for structural pieces.")]
    [Min(0)] public float snapGridSize = 0f;

    [Header("Furniture (surface snap)")]
    [Tooltip("If true, this piece ignores sockets and terrain and snaps to the top face of whatever BuildingPiece is under the crosshair, using the host's local grid.")]
    public bool isFurniture;

    [Tooltip("Grid cell size in the host's local space (metres). 0 = free placement, no quantisation.")]
    [Min(0)] public float furnitureCellSize = 0.25f;

    [Header("Durability")]
    [Min(1)] public float maxHealth = 100f;
    [Tooltip("Per-tool damage multipliers. Tools not listed use a multiplier of 1.")]
    public ToolDamageMultiplier[] toolMultipliers;
}
