using UnityEngine;
using UnityEngine.UI;
using TMPro;

//Start() - toggles a child panel, not itself
public class BuildMenuUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private BuildingSystem    _system;
    private GameObject        _panel;
    private Image[]           _buttonBgs;
    private TextMeshProUGUI[] _costTexts;

    private static readonly Color AffordableColor   = new Color(0.22f, 0.22f, 0.22f, 1f);
    private static readonly Color UnaffordableColor = new Color(0.14f, 0.14f, 0.14f, 1f);

    private void Start()
    {
        _system = BuildingSystem.Instance;
        if (_system == null)
        {
            Debug.LogError("[BuildMenuUI] BuildingSystem not found — add BuildingSystem to your Player.");
            return;
        }

        BuildPanel();
        _panel.SetActive(false);

        _system.OnMenuToggled += SetVisible;
        Inventory.Instance.OnInventoryChanged += RefreshAffordability;

        Debug.Log($"[BuildMenuUI] Ready — {_system.pieces.Length} piece(s).");
    }

    private void OnDestroy()
    {
        if (_system != null)  _system.OnMenuToggled -= SetVisible;
        if (Inventory.Instance != null) Inventory.Instance.OnInventoryChanged -= RefreshAffordability;
    }

    private void SetVisible(bool visible)
    {
        if (_panel == null) return;
        IsOpen = visible;
        _panel.SetActive(visible);

        if (visible)
        {
            Cursor.lockState = CursorLockMode.None;
            RefreshAffordability();
        }
        else if (!InventoryUI.IsOpen && !CraftingUI.IsOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void BuildPanel()
    {
        // fill canvas:(0, 0.5) -anchor lands at screen-left-centre
        RectTransform rootRt = GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var rootImg = GetComponent<Image>();
        if (rootImg != null) rootImg.raycastTarget = false;

        const float PanelW   = 310f;
        const float RowH     = 76f;
        const float RowGap   = 6f;
        const float Pad      = 10f;
        const float IconSize = 58f;

        var pieces = _system.pieces;
        _buttonBgs = new Image[pieces.Length];
        _costTexts = new TextMeshProUGUI[pieces.Length];

        _panel = new GameObject("BuildPanel", typeof(RectTransform));
        _panel.transform.SetParent(transform, false);

        RectTransform rt = _panel.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0f, 0.5f);
        rt.anchorMax        = new Vector2(0f, 0.5f);
        rt.pivot            = new Vector2(0f, 0.5f);
        rt.sizeDelta        = new Vector2(PanelW, pieces.Length * (RowH + RowGap) - RowGap + Pad * 2f);
        rt.anchoredPosition = new Vector2(12f, 0f);

        _panel.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.12f, 0.96f);

        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] == null) continue;

            float yOffset = -(Pad + i * (RowH + RowGap));

            GameObject rowGO = new GameObject("Row_" + i, typeof(RectTransform));
            rowGO.transform.SetParent(_panel.transform, false);

            RectTransform rowRt = rowGO.GetComponent<RectTransform>();
            rowRt.anchorMin        = new Vector2(0f, 1f);
            rowRt.anchorMax        = new Vector2(1f, 1f);
            rowRt.pivot            = new Vector2(0.5f, 1f);
            rowRt.sizeDelta        = new Vector2(-Pad * 2f, RowH);
            rowRt.anchoredPosition = new Vector2(0f, yOffset);

            _buttonBgs[i] = rowGO.AddComponent<Image>();
            _buttonBgs[i].color = AffordableColor;

            Button btn = rowGO.AddComponent<Button>();
            int captured = i;
            btn.onClick.AddListener(() =>
            {
                Debug.Log($"[BuildMenuUI] Clicked: {_system.pieces[captured]?.pieceName}");
                _system.SelectPiece(_system.pieces[captured]);
            });

            GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
            iconGO.transform.SetParent(rowGO.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin        = new Vector2(0f, 0.5f);
            iconRt.anchorMax        = new Vector2(0f, 0.5f);
            iconRt.pivot            = new Vector2(0f, 0.5f);
            iconRt.sizeDelta        = new Vector2(IconSize, IconSize);
            iconRt.anchoredPosition = new Vector2(8f, 0f);
            Image iconImg = iconGO.AddComponent<Image>();
            iconImg.preserveAspect = true;
            if (pieces[i].icon != null) iconImg.sprite = pieces[i].icon;
            else iconImg.color = new Color(0.5f, 0.5f, 0.5f, 1f);

            GameObject nameGO = new GameObject("Name", typeof(RectTransform));
            nameGO.transform.SetParent(rowGO.transform, false);
            RectTransform nameRt = nameGO.GetComponent<RectTransform>();
            nameRt.anchorMin        = new Vector2(0f, 1f);
            nameRt.anchorMax        = new Vector2(1f, 1f);
            nameRt.pivot            = new Vector2(0f, 1f);
            nameRt.sizeDelta        = new Vector2(-(IconSize + 20f), 34f);
            nameRt.anchoredPosition = new Vector2(IconSize + 14f, -8f);
            TextMeshProUGUI nameTmp = nameGO.AddComponent<TextMeshProUGUI>();
            nameTmp.text      = pieces[i].pieceName;
            nameTmp.fontSize  = 22f;
            nameTmp.color     = Color.white;
            nameTmp.alignment = TextAlignmentOptions.Left;

            GameObject costGO = new GameObject("Cost", typeof(RectTransform));
            costGO.transform.SetParent(rowGO.transform, false);
            RectTransform costRt = costGO.GetComponent<RectTransform>();
            costRt.anchorMin        = new Vector2(0f, 0f);
            costRt.anchorMax        = new Vector2(1f, 0f);
            costRt.pivot            = new Vector2(0f, 0f);
            costRt.sizeDelta        = new Vector2(-(IconSize + 20f), 28f);
            costRt.anchoredPosition = new Vector2(IconSize + 14f, 8f);
            _costTexts[i] = costGO.AddComponent<TextMeshProUGUI>();
            _costTexts[i].fontSize  = 17f;
            _costTexts[i].color     = new Color(0.75f, 0.75f, 0.75f, 1f);
            _costTexts[i].alignment = TextAlignmentOptions.Left;
        }
    }

    private void RefreshAffordability()
    {
        if (_buttonBgs == null) return;
        var pieces = _system.pieces;

        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] == null || _buttonBgs[i] == null) continue;

            bool can = CanAfford(pieces[i]);
            _buttonBgs[i].color = can ? AffordableColor : UnaffordableColor;

            if (_costTexts[i] != null)
            {
                _costTexts[i].text  = BuildCostString(pieces[i]);
                _costTexts[i].color = can ? new Color(0.6f, 1f, 0.6f, 1f) : new Color(1f, 0.45f, 0.45f, 1f);
            }
        }
    }

    private static bool CanAfford(BuildingPieceData piece)
    {
        if (Inventory.Instance == null || piece.costs == null) return true;
        foreach (var cost in piece.costs)
            if (cost.item != null && Inventory.Instance.CountItem(cost.item) < cost.amount) return false;
        return true;
    }

    private static string BuildCostString(BuildingPieceData piece)
    {
        if (piece.costs == null || piece.costs.Length == 0) return "Free";
        var parts = new System.Collections.Generic.List<string>();
        foreach (var cost in piece.costs)
            if (cost.item != null) parts.Add($"{cost.amount}x {cost.item.itemName}");
        return string.Join("  |  ", parts);
    }
}
