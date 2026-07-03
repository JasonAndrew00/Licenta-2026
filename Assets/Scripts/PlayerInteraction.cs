using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    public static PlayerInteraction Instance { get; private set; }

    [SerializeField] private float pickupRadius  = 2.5f;
    [SerializeField] private float interactRange = 4f;

    private WorldItem       _nearest;
    private Backpack        _nearestBackpack;
    private Harvestable     _targetHarvestable;
    private CreatureAI      _targetCreature;
    private BuildingPiece   _targetBuilding;
    private IInteractable   _targetInteractable;
    private TextMeshProUGUI _promptText;
    private Image           _crosshair;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        BuildPromptUI();
        BuildCrosshair();
    }

    public void SpawnDroppedItem(ItemData data, int quantity)
    {
        if (data == null || data.worldPrefab == null) return;

        Vector3 dropPos = transform.position + transform.forward * 1.5f + Vector3.up * 0.5f;
        GameObject spawned = Instantiate(data.worldPrefab, dropPos, Quaternion.identity);

        var worldItem = spawned.GetComponent<WorldItem>();
        if (worldItem != null)
        {
            worldItem.itemData = data;
            worldItem.quantity = quantity;
            worldItem.EnableFallPhysics();
        }
    }

    private void Update()
    {
        ScanForNearestItem();
        ScanForHarvestable();
        UpdatePrompt();

        bool uiOpen = InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen || SaveMenuUI.IsOpen || DeathScreenUI.IsOpen || CampfireUI.IsOpen
                      || (BuildingSystem.Instance != null && BuildingSystem.Instance.IsPlacing);
        if (_crosshair != null) _crosshair.enabled = !uiOpen;

        if (!uiOpen && Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (_targetInteractable != null) _targetInteractable.Interact();
            else if (_nearestBackpack != null)   _nearestBackpack.Loot();
            else if (_nearest != null)           _nearest.Pickup();
        }

        if (!uiOpen && Cursor.lockState == CursorLockMode.Locked
            && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (_targetHarvestable != null)
                _targetHarvestable.TryHit(GetHeldToolType());
            else if (_targetCreature != null)
                TryHitCreature();
            else if (_targetBuilding != null)
                TryHitBuilding();
        }

        if (!uiOpen && Cursor.lockState == CursorLockMode.Locked
            && Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryConsumeHeldItem();
        }
    }

    private void ScanForHarvestable()
    {
        _targetHarvestable  = null;
        _targetCreature     = null;
        _targetInteractable = null;
        _targetBuilding     = null;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange)) return;

        _targetHarvestable = hit.collider.GetComponentInParent<Harvestable>();
        if (_targetHarvestable != null) return;

        _targetCreature = hit.collider.GetComponentInParent<CreatureAI>();
        if (_targetCreature != null) return;

        // check interactables before the building itself so aiming at a door opens it
        _targetInteractable = hit.collider.GetComponentInParent<IInteractable>();
        if (_targetInteractable != null) return;

        _targetBuilding = hit.collider.GetComponentInParent<BuildingPiece>();
    }

    private void TryHitCreature()
    {
        var slot = Inventory.Instance?.Slots[Inventory.Instance.SelectedHotbarIndex];
        float dmg = (slot != null && !slot.IsEmpty) ? slot.item.damage : 1f;
        if (dmg <= 0f) dmg = 1f;
        _targetCreature.TakeDamage(dmg);
        PlayerStats.Instance?.DrainAction(1f);
    }

    private void TryHitBuilding()
    {
        var slot = Inventory.Instance?.Slots[Inventory.Instance.SelectedHotbarIndex];
        float dmg = (slot != null && !slot.IsEmpty) ? slot.item.damage : 1f;
        if (dmg <= 0f) dmg = 1f;
        _targetBuilding.TakeDamage(dmg, GetHeldToolType());
        PlayerStats.Instance?.DrainAction(1f);
    }

    private ToolType GetHeldToolType()
    {
        var slot = Inventory.Instance?.Slots[Inventory.Instance.SelectedHotbarIndex];
        return (slot != null && !slot.IsEmpty) ? slot.item.toolType : ToolType.None;
    }

    private void ScanForNearestItem()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRadius);

        WorldItem nearest        = null;
        Backpack  nearestPack    = null;
        float     nearestSqr     = float.MaxValue;
        float     nearestPackSqr = float.MaxValue;

        foreach (var hit in hits)
        {
            var pack = hit.GetComponentInParent<Backpack>();
            if (pack != null)
            {
                float sqr = (transform.position - pack.transform.position).sqrMagnitude;
                if (sqr < nearestPackSqr) { nearestPack = pack; nearestPackSqr = sqr; }
                continue;
            }

            var item = hit.GetComponentInParent<WorldItem>();
            if (item == null) continue;

            float isqr = (transform.position - item.transform.position).sqrMagnitude;
            if (isqr < nearestSqr) { nearest = item; nearestSqr = isqr; }
        }

        _nearest         = nearest;
        _nearestBackpack = nearestPack;
    }

    private void TryConsumeHeldItem()
    {
        if (Inventory.Instance == null) return;
        int idx  = Inventory.Instance.SelectedHotbarIndex;
        var slot = Inventory.Instance.Slots[idx];
        if (slot == null || slot.IsEmpty || slot.item.itemType != ItemType.Consumable) return;

        PlayerStats.Instance?.Consume(slot.item.caloriesRestored, slot.item.hydrationRestored, slot.item.healthRestored);
        Inventory.Instance.RemoveAt(idx, 1);
    }

    private void UpdatePrompt()
    {
        if (_promptText == null) return;

        bool uiOpen = InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen || SaveMenuUI.IsOpen || DeathScreenUI.IsOpen || CampfireUI.IsOpen
                      || (BuildingSystem.Instance != null && BuildingSystem.Instance.IsPlacing);

        if (!uiOpen && _targetHarvestable != null)
        {
            bool correctTool = GetHeldToolType() == _targetHarvestable.requiredTool;
            _promptText.text = correctTool
                ? $"[LMB] Chop  ({_targetHarvestable.HitsRemaining} hits remaining)"
                : $"Requires {_targetHarvestable.requiredTool}";
            return;
        }

        if (!uiOpen && _targetCreature != null && !_targetCreature.IsDead)
        {
            _promptText.text = $"[LMB] Attack  ({_targetCreature.Health:F0} / {_targetCreature.maxHealth:F0} HP)";
            return;
        }

        if (!uiOpen && _targetInteractable != null)
        {
            _promptText.text = _targetInteractable.GetPromptText();
            return;
        }

        if (!uiOpen && _targetBuilding != null)
        {
            string pieceName = _targetBuilding.data != null ? _targetBuilding.data.pieceName : "Structure";
            _promptText.text = $"[LMB] Break  {pieceName}  ({_targetBuilding.Health:F0} / {_targetBuilding.MaxHealth:F0} HP)";
            return;
        }

        if (!uiOpen)
        {
            int idx  = Inventory.Instance?.SelectedHotbarIndex ?? -1;
            var slot = idx >= 0 ? Inventory.Instance.Slots[idx] : null;
            if (slot != null && !slot.IsEmpty && slot.item.itemType == ItemType.Consumable)
            {
                _promptText.text = $"[RMB]  Consume  {slot.item.itemName}";
                return;
            }
        }

        if (!uiOpen && _nearestBackpack != null)
        {
            _promptText.text = "[F]  Loot  Backpack";
            return;
        }

        bool showPickup = !uiOpen && _nearest != null && _nearest.itemData != null;
        _promptText.text = showPickup ? $"[F]  Pick up  {_nearest.itemData.itemName}" : "";
    }

    private void BuildPromptUI()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("PickupPrompt", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt    = go.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.25f);
        rt.anchorMax        = new Vector2(0.5f, 0.25f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(500f, 60f);
        rt.anchoredPosition = Vector2.zero;

        _promptText           = go.AddComponent<TextMeshProUGUI>();
        _promptText.fontSize  = 24f;
        _promptText.alignment = TextAlignmentOptions.Center;
        _promptText.color     = Color.white;
        _promptText.text      = "";
    }

    private void BuildCrosshair()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("Crosshair", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(8f, 8f);
        rt.anchoredPosition = Vector2.zero;

        _crosshair       = go.AddComponent<Image>();
        _crosshair.color = Color.white;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pickupRadius);
    }
}
