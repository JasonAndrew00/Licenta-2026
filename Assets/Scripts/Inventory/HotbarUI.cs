using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class HotbarUI : MonoBehaviour
{
    [SerializeField] private InventoryUI  inventoryUI;
    [SerializeField] private CraftingUI  craftingUI;

    private SlotUI[] _slots;

    private const float SlotSize = 120f;
    private const float SlotGap  = 10f;
    private const float Padding  = 16f;

    private static readonly Key[] DigitKeys =
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    private void Start()
    {
        BuildHotbar();

        Inventory.Instance.OnInventoryChanged      += Refresh;
        Inventory.Instance.OnHotbarSelectionChanged += OnSelectionChanged;

        Refresh();
        OnSelectionChanged(0);
    }

    private void OnDestroy()
    {
        if (Inventory.Instance == null) return;
        Inventory.Instance.OnInventoryChanged      -= Refresh;
        Inventory.Instance.OnHotbarSelectionChanged -= OnSelectionChanged;
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;


        if (CampfireUI.IsOpen) return;

        if (kb.eKey.wasPressedThisFrame)
            inventoryUI.Toggle();

        if (kb.cKey.wasPressedThisFrame)
            craftingUI.Toggle();

        if (InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen) return;

        for (int i = 0; i < DigitKeys.Length; i++)
        {
            if (kb[DigitKeys[i]].wasPressedThisFrame)
                Inventory.Instance.SelectHotbarSlot(i);
        }

        float scroll = Mouse.current?.scroll.ReadValue().y ?? 0f;
        if (scroll > 0f)
            Inventory.Instance.SelectHotbarSlot((Inventory.Instance.SelectedHotbarIndex - 1 + Inventory.HotbarSize) % Inventory.HotbarSize);
        else if (scroll < 0f)
            Inventory.Instance.SelectHotbarSlot((Inventory.Instance.SelectedHotbarIndex + 1) % Inventory.HotbarSize);
    }

    private void BuildHotbar()
    {
        int n = Inventory.HotbarSize;

        RectTransform rt = GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0f);
        rt.anchorMax        = new Vector2(0.5f, 0f);
        rt.pivot            = new Vector2(0.5f, 0f);
        rt.sizeDelta        = new Vector2(n * SlotSize + (n - 1) * SlotGap + Padding * 2f, SlotSize + Padding * 2f);
        rt.anchoredPosition = new Vector2(0f, 10f);

        Image bg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        bg.color = new Color(0.4f, 0.4f, 0.4f, 0.9f);

        GameObject container = new GameObject("Slots", typeof(RectTransform));
        container.transform.SetParent(transform, false);
        RectTransform crt = container.GetComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(Padding, Padding);
        crt.offsetMax = new Vector2(-Padding, -Padding);

        HorizontalLayoutGroup hlg = container.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = SlotGap;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment       = TextAnchor.MiddleCenter;

        _slots = new SlotUI[n];
        for (int i = 0; i < n; i++)
            _slots[i] = CreateSlot(container.transform, i + 1, i);
    }

    private SlotUI CreateSlot(Transform parent, int number, int inventoryIndex)
    {
        GameObject go = new GameObject("Slot_" + number, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        LayoutElement le   = go.AddComponent<LayoutElement>();
        le.preferredWidth  = SlotSize;
        le.preferredHeight = SlotSize;

        Image bg = go.AddComponent<Image>();

        Image icon = CreateChildImage(go.transform, "Icon",
            new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
        icon.preserveAspect = true;

        TextMeshProUGUI qty = CreateChildText(go.transform, "Quantity",
            new Vector2(0f, 0f), new Vector2(1f, 0.45f),
            20, TextAlignmentOptions.BottomRight, Color.white);

        TextMeshProUGUI num = CreateChildText(go.transform, "Number",
            new Vector2(0f, 0.6f), new Vector2(0.5f, 1f),
            18, TextAlignmentOptions.TopLeft, new Color(1f, 1f, 1f, 0.55f));
        num.text = number.ToString();

        SlotUI slotUI = go.AddComponent<SlotUI>();
        slotUI.Setup(bg, icon, qty, inventoryIndex);
        return slotUI;
    }

    private void Refresh()
    {
        for (int i = 0; i < _slots.Length; i++)
            _slots[i].Refresh(Inventory.Instance.Slots[i]);
    }

    private void OnSelectionChanged(int index)
    {
        for (int i = 0; i < _slots.Length; i++)
            _slots[i].SetSelected(i == index);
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
