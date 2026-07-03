using UnityEngine;

public enum ItemType { Consumable, Weapon, Armor, Material, Tool }

public enum ToolType { None, Axe, Pickaxe }

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite icon;
    [TextArea] public string description;
    public ItemType itemType;
    [Min(1)] public int maxStackSize = 64;

    [Header("Tool")]
    [Tooltip("Only used when itemType is Tool. Determines which Harvestable objects this item can interact with.")]
    public ToolType toolType = ToolType.None;
    [Tooltip("Damage dealt to creatures per hit. 0 = cannot attack.")]
    [Min(0)] public float damage = 0f;

    [Header("Consumable")]
    [Tooltip("Only used when itemType is Consumable.")]
    [Min(0)] public float caloriesRestored  = 0f;
    [Min(0)] public float hydrationRestored = 0f;
    [Min(0)] public float healthRestored    = 0f;

    [Header("Fuel")]
    [Tooltip("Can this item be burned as fuel in a campfire/furnace?")]
    public bool isFuel = false;
    [Tooltip("Seconds one unit of this item burns for. Only used when isFuel is true.")]
    [Min(0)] public float burnSeconds = 0f;

    [Header("World")]
    [Tooltip("Prefab spawned in the world when this item is dropped. Needs a WorldItem component.")]
    public GameObject worldPrefab;
}
