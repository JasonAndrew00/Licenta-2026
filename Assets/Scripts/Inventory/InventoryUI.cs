using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private SlotUI[] _slots;
    private int      _selectedSlot = -1;

    private const float SlotSize = 120f;
    private const float SlotGap  = 10f;
    private const float Padding  = 24f;
    private const int   Columns  = 9;

    private void Start()
    {
        DragManager.CreateOnCanvas(GetComponentInParent<Canvas>());
        BuildGrid();
        Inventory.Instance.OnInventoryChanged += OnInventoryChanged;
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Inventory.Instance != null)
            Inventory.Instance.OnInventoryChanged -= OnInventoryChanged;
    }

    private void Update()
    {
        if (Keyboard.current.xKey.wasPressedThisFrame)
            DropSelected();
    }

    private void OnSlotDoubleClicked(int index)
    {
        var slot = Inventory.Instance.Slots[index];
        if (slot.IsEmpty || slot.item.itemType != ItemType.Consumable) return;

        PlayerStats.Instance?.Consume(slot.item.caloriesRestored, slot.item.hydrationRestored, slot.item.healthRestored);
        Inventory.Instance.RemoveAt(index, 1);
        if (Inventory.Instance.Slots[index].IsEmpty)
            Deselect();
    }

    private void BuildGrid()
    {
        int total  = Inventory.Instance.Slots.Count;
        int rows   = Mathf.CeilToInt((float)total / Columns);
        float panelW = Columns * SlotSize + (Columns - 1) * SlotGap + Padding * 2f;
        float panelH = rows    * SlotSize + (rows    - 1) * SlotGap + Padding * 2f;

        RectTransform rt = GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(panelW, panelH);
        rt.anchoredPosition = Vector2.zero;

        Image bg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        bg.color = new Color(0.4f, 0.4f, 0.4f, 0.95f);

        GameObject container = new GameObject("Slots", typeof(RectTransform));
        container.transform.SetParent(transform, false);
        RectTransform crt = container.GetComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(Padding, Padding);
        crt.offsetMax = new Vector2(-Padding, -Padding);

        GridLayoutGroup grid  = container.AddComponent<GridLayoutGroup>();
        grid.cellSize         = new Vector2(SlotSize, SlotSize);
        grid.spacing          = new Vector2(SlotGap, SlotGap);
        grid.constraint       = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount  = Columns;
        grid.startCorner      = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis        = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment   = TextAnchor.UpperLeft;

        _slots = new SlotUI[total];
        for (int i = 0; i < total; i++)
        {
            _slots[i] = CreateSlot(container.transform, i);
            _slots[i].OnLeftClick   += OnSlotClicked;
            _slots[i].OnDoubleClick += OnSlotDoubleClicked;
        }
    }

    private SlotUI CreateSlot(Transform parent, int index)
    {
        GameObject go = new GameObject("Slot_" + index, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        Image bg = go.AddComponent<Image>();

        Image icon = CreateChildImage(go.transform, "Icon",
            new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
        icon.preserveAspect = true;

        TextMeshProUGUI qty = CreateChildText(go.transform, "Quantity",
            new Vector2(0f, 0f), new Vector2(1f, 0.45f),
            20, TextAlignmentOptions.BottomRight, Color.white);

        SlotUI slotUI = go.AddComponent<SlotUI>();
        slotUI.Setup(bg, icon, qty, index);
        return slotUI;
    }

    private void OnSlotClicked(int index)
    {
        if (Inventory.Instance.Slots[index].IsEmpty)
        {
            Deselect();
            return;
        }

        if (_selectedSlot == index)
        {
            Deselect();
            return;
        }

        if (_selectedSlot >= 0)
            _slots[_selectedSlot].SetInventorySelected(false);

        _selectedSlot = index;
        _slots[_selectedSlot].SetInventorySelected(true);
    }

    private void DropSelected()
    {
        if (_selectedSlot < 0) return;

        var slot = Inventory.Instance.Slots[_selectedSlot];
        if (slot.IsEmpty) { Deselect(); return; }

        PlayerInteraction.Instance?.SpawnDroppedItem(slot.item, slot.quantity);
        Inventory.Instance.RemoveAt(_selectedSlot, slot.quantity);
        Deselect();
    }

    private void Deselect()
    {
        if (_selectedSlot >= 0)
            _slots[_selectedSlot].SetInventorySelected(false);
        _selectedSlot = -1;
    }

    public void Toggle()
    {
        IsOpen = !gameObject.activeSelf;

        if (!IsOpen) Deselect();

        gameObject.SetActive(IsOpen);
        Cursor.lockState = (IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen) ? CursorLockMode.None : CursorLockMode.Locked;
        if (IsOpen) Refresh();
    }

    private void OnInventoryChanged()
    {
        if (gameObject.activeSelf) Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _slots.Length; i++)
            _slots[i].Refresh(Inventory.Instance.Slots[i]);
    }

    private static Image CreateChildImage(Transform parent, string objName, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go.AddComponent<Image>();
    }

    private static TextMeshProUGUI CreateChildText(Transform parent, string objName,
        Vector2 anchorMin, Vector2 anchorMax,
        float fontSize, TextAlignmentOptions alignment, Color color)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = new Vector2(2f, 2f);
        rt.offsetMax = new Vector2(-2f, -2f);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize  = fontSize;
        tmp.alignment = alignment;
        tmp.color     = color;
        return tmp;
    }
}
