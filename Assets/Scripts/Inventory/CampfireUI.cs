using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public class CampfireUI : MonoBehaviour
{
    public static CampfireUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    private Campfire _current;

    private Image           _fuelIcon,  _cookIcon,  _outputIcon;
    private TextMeshProUGUI _fuelQty,   _cookQty,   _outputQty;
    private RectTransform   _progressFillRect;
    private TextMeshProUGUI _statusText;

    private void Awake()
    {
        Instance = this;
        BuildUI();
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            Close();
            return;
        }


        Refresh();
    }

    public void Open(Campfire campfire)
    {
        if (campfire == null) return;

        if (_current != null) _current.Changed -= Refresh;
        _current = campfire;
        _current.Changed += Refresh;

        IsOpen = true;
        gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
        Refresh();
    }

    public void Close()
    {
        if (_current != null) _current.Changed -= Refresh;
        _current = null;

        IsOpen = false;
        gameObject.SetActive(false);

        bool anyUI = InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen || SaveMenuUI.IsOpen || DeathScreenUI.IsOpen;
        if (!anyUI) Cursor.lockState = CursorLockMode.Locked;
    }

    private void DepositFuel()
    {
        if (_current == null || Inventory.Instance == null) return;
        int idx  = Inventory.Instance.SelectedHotbarIndex;
        var slot = Inventory.Instance.Slots[idx];
        if (slot.IsEmpty) return;

        int accepted = _current.AddFuel(slot.item, slot.quantity);
        if (accepted > 0) Inventory.Instance.RemoveAt(idx, accepted);
    }

    private void DepositCookable()
    {
        if (_current == null || Inventory.Instance == null) return;
        int idx  = Inventory.Instance.SelectedHotbarIndex;
        var slot = Inventory.Instance.Slots[idx];
        if (slot.IsEmpty) return;

        int accepted = _current.AddCookable(slot.item, slot.quantity);
        if (accepted > 0) Inventory.Instance.RemoveAt(idx, accepted);
    }

    private void Refresh()
    {
        if (_current == null) return;

        SetSlot(_fuelIcon,   _fuelQty,   _current.FuelItem,   _current.FuelCount);
        SetSlot(_cookIcon,   _cookQty,   _current.CookItem,   _current.CookCount);
        SetSlot(_outputIcon, _outputQty, _current.OutputItem, _current.OutputCount);

        if (_progressFillRect != null)
            _progressFillRect.anchorMax = new Vector2(Mathf.Clamp01(_current.CookFraction), 1f);

        if (_statusText != null)
        {
            if (_current.CookItem == null)
                _statusText.text = "Idle — add a cookable item";
            else if (_current.FuelItem == null && !_current.IsBurning)
                _statusText.text = "Out of fuel";
            else
                _statusText.text = $"Cooking… {Mathf.RoundToInt(_current.CookFraction * 100f)}%";
        }
    }

    private static void SetSlot(Image icon, TextMeshProUGUI qty, ItemData item, int count)
    {
        bool has = item != null && count > 0;
        if (icon != null)
        {
            icon.enabled = has && item.icon != null;
            if (has && item.icon != null) icon.sprite = item.icon;
        }
        if (qty != null) qty.text = has && count > 1 ? count.ToString() : "";
    }

    private void BuildUI()
    {
        RectTransform rt = GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(560f, 360f);
        rt.anchoredPosition = Vector2.zero;

        Image bg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.16f, 0.18f, 0.97f);

        MakeLabel(transform, "Campfire", 34f, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, 70f), Vector2.zero, TextAlignmentOptions.Center, Color.white);

        _fuelIcon   = MakeSlot(new Vector2(0.5f, 0.62f), -170f, "Fuel",   out _fuelQty,
            () => DepositFuel(),     () => _current?.WithdrawFuel());
        _cookIcon   = MakeSlot(new Vector2(0.5f, 0.62f),    0f, "Cook",   out _cookQty,
            () => DepositCookable(), () => _current?.WithdrawCookable());
        _outputIcon = MakeSlot(new Vector2(0.5f, 0.62f),  170f, "Output", out _outputQty,
            () => _current?.CollectOutput(), () => _current?.CollectOutput());

        BuildProgressBar();

        _statusText = MakeLabel(transform, "", 20f, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(0f, 74f),
            TextAlignmentOptions.Center, new Color(0.85f, 0.85f, 0.7f));

        MakeLabel(transform, "Left-click: add selected hotbar item   •   Right-click: take back   •   [E] close",
            15f, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(0f, 44f), TextAlignmentOptions.Center,
            new Color(0.6f, 0.6f, 0.6f));
    }

    private Image MakeSlot(Vector2 anchor, float xOffset, string caption,
                           out TextMeshProUGUI qtyLabel,
                           System.Action onLeft, System.Action onRight)
    {
        var slotGO = new GameObject($"Slot_{caption}", typeof(RectTransform));
        slotGO.transform.SetParent(transform, false);
        var srt = slotGO.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = anchor;
        srt.pivot     = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(96f, 96f);
        srt.anchoredPosition = new Vector2(xOffset, 0f);
        slotGO.AddComponent<Image>().color = new Color(0.25f, 0.25f, 0.28f, 1f);

        var click = slotGO.AddComponent<CampfireSlotClick>();
        click.onLeft  = onLeft;
        click.onRight = onRight;

        var iconGO = new GameObject("Icon", typeof(RectTransform));
        iconGO.transform.SetParent(slotGO.transform, false);
        var irt = iconGO.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.12f, 0.12f);
        irt.anchorMax = new Vector2(0.88f, 0.88f);
        irt.offsetMin = irt.offsetMax = Vector2.zero;
        var icon = iconGO.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget  = false;
        icon.enabled        = false;

        qtyLabel = MakeLabel(slotGO.transform, "", 20f, Vector2.zero, new Vector2(1f, 0.5f),
            new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, TextAlignmentOptions.BottomRight, Color.white);
        qtyLabel.raycastTarget = false;

        MakeLabel(slotGO.transform, caption, 16f, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 1f), new Vector2(0f, 24f), new Vector2(0f, -4f),
            TextAlignmentOptions.Center, new Color(0.75f, 0.75f, 0.75f)).raycastTarget = false;

        return icon;
    }

    private void BuildProgressBar()
    {
        var barGO = new GameObject("ProgressBar", typeof(RectTransform));
        barGO.transform.SetParent(transform, false);
        var brt = barGO.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot     = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = new Vector2(420f, 22f);
        brt.anchoredPosition = new Vector2(0f, -70f);
        barGO.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 1f);

        var fillGO = new GameObject("Fill", typeof(RectTransform));
        fillGO.transform.SetParent(barGO.transform, false);
        _progressFillRect = fillGO.GetComponent<RectTransform>();
        _progressFillRect.anchorMin = new Vector2(0f, 0f);
        _progressFillRect.anchorMax = new Vector2(0f, 1f); 
        _progressFillRect.offsetMin = _progressFillRect.offsetMax = Vector2.zero;
        var fillImg = fillGO.AddComponent<Image>();
        fillImg.color = new Color(0.95f, 0.55f, 0.15f, 1f);
    }

    private static TextMeshProUGUI MakeLabel(Transform parent, string text, float size,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta, Vector2 anchoredPos,
        TextAlignmentOptions align, Color color)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var lrt = go.GetComponent<RectTransform>();
        lrt.anchorMin        = anchorMin;
        lrt.anchorMax        = anchorMax;
        lrt.pivot            = pivot;
        lrt.sizeDelta        = sizeDelta;
        lrt.anchoredPosition = anchoredPos;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = size;
        tmp.alignment = align;
        tmp.color     = color;
        return tmp;
    }
}

public class CampfireSlotClick : MonoBehaviour, IPointerClickHandler
{
    public System.Action onLeft;
    public System.Action onRight;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left)  onLeft?.Invoke();
        else if (e.button == PointerEventData.InputButton.Right) onRight?.Invoke();
    }
}
