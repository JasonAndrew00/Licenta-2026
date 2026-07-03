using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CraftingUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private CraftingRecipe[] recipes;

    private Button[] _craftButtons;

    private void Start()
    {
        BuildUI();
        Inventory.Instance.OnInventoryChanged += RefreshButtons;
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Inventory.Instance != null)
            Inventory.Instance.OnInventoryChanged -= RefreshButtons;
    }

    public void Toggle()
    {
        IsOpen = !gameObject.activeSelf;
        gameObject.SetActive(IsOpen);
        Cursor.lockState = (IsOpen || InventoryUI.IsOpen || BuildMenuUI.IsOpen) ? CursorLockMode.None : CursorLockMode.Locked;
        if (IsOpen) RefreshButtons();
    }

    private void BuildUI()
    {
        RectTransform rt = GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(870f, 780f);
        rt.anchoredPosition = Vector2.zero;

        Image bg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        bg.color = new Color(0.4f, 0.4f, 0.4f, 0.95f);

        GameObject titleGO = new GameObject("Title", typeof(RectTransform));
        titleGO.transform.SetParent(transform, false);
        RectTransform titleRt = titleGO.GetComponent<RectTransform>();
        titleRt.anchorMin        = new Vector2(0f, 1f);
        titleRt.anchorMax        = new Vector2(1f, 1f);
        titleRt.pivot            = new Vector2(0.5f, 1f);
        titleRt.sizeDelta        = new Vector2(0f, 78f);
        titleRt.anchoredPosition = Vector2.zero;
        TextMeshProUGUI titleTmp = titleGO.AddComponent<TextMeshProUGUI>();
        titleTmp.text      = "Crafting";
        titleTmp.fontSize  = 42f;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color     = Color.white;

        GameObject scrollGO = new GameObject("ScrollView", typeof(RectTransform));
        scrollGO.transform.SetParent(transform, false);
        RectTransform scrollRt = scrollGO.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0f, 0f);
        scrollRt.anchorMax = new Vector2(1f, 1f);
        scrollRt.offsetMin = new Vector2(24f, 24f);
        scrollRt.offsetMax = new Vector2(-24f, -84f);

        ScrollRect scrollRect = scrollGO.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;

        GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
        viewportGO.transform.SetParent(scrollGO.transform, false);
        RectTransform viewportRt = viewportGO.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = Vector2.zero;
        viewportRt.offsetMax = new Vector2(-20f, 0f);
        viewportGO.AddComponent<RectMask2D>();

        GameObject contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(viewportGO.transform, false);
        RectTransform contentRt = contentGO.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot     = new Vector2(0.5f, 1f);
        contentRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing              = 12f;
        vlg.padding              = new RectOffset(12, 12, 12, 12);
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = true;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = contentGO.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject sbGO = new GameObject("Scrollbar", typeof(RectTransform));
        sbGO.transform.SetParent(scrollGO.transform, false);
        RectTransform sbRt = sbGO.GetComponent<RectTransform>();
        sbRt.anchorMin        = new Vector2(1f, 0f);
        sbRt.anchorMax        = new Vector2(1f, 1f);
        sbRt.pivot            = new Vector2(1f, 0.5f);
        sbRt.sizeDelta        = new Vector2(18f, 0f);
        sbRt.anchoredPosition = Vector2.zero;
        sbGO.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);
        Scrollbar sb = sbGO.AddComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop;

        GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
        handleGO.transform.SetParent(sbGO.transform, false);
        RectTransform handleRt = handleGO.GetComponent<RectTransform>();
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = Vector2.one;
        handleRt.sizeDelta = Vector2.zero;
        Image handleImg = handleGO.AddComponent<Image>();
        handleImg.color = new Color(0.55f, 0.55f, 0.55f, 1f);
        sb.handleRect    = handleRt;
        sb.targetGraphic = handleImg;

        scrollRect.viewport              = viewportRt;
        scrollRect.content               = contentRt;
        scrollRect.verticalScrollbar     = sb;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        if (recipes == null || recipes.Length == 0) return;
        _craftButtons = new Button[recipes.Length];
        for (int i = 0; i < recipes.Length; i++)
        {
            if (recipes[i] == null || recipes[i].result == null)
            {
                Debug.LogWarning($"[CraftingUI] recipe slot {i} is missing a Result item — skipping.");
                continue;
            }
            _craftButtons[i] = CreateRecipeRow(contentGO.transform, recipes[i]);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
    }

    private Button CreateRecipeRow(Transform parent, CraftingRecipe recipe)
    {
        GameObject rowGO = new GameObject("Recipe_" + recipe.result.itemName, typeof(RectTransform));
        rowGO.transform.SetParent(parent, false);

        LayoutElement rowLE = rowGO.AddComponent<LayoutElement>();
        rowLE.preferredHeight = 120f;
        rowLE.minHeight       = 120f;

        rowGO.AddComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f, 1f);

        HorizontalLayoutGroup hlg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = 15f;
        hlg.padding              = new RectOffset(18, 18, 12, 12);
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = true;

        GameObject infoGO = new GameObject("Info", typeof(RectTransform));
        infoGO.transform.SetParent(rowGO.transform, false);
        infoGO.AddComponent<LayoutElement>().flexibleWidth = 1f;

        VerticalLayoutGroup infoVLG = infoGO.AddComponent<VerticalLayoutGroup>();
        infoVLG.spacing              = 6f;
        infoVLG.childControlWidth    = true;
        infoVLG.childControlHeight   = false;
        infoVLG.childForceExpandWidth  = true;
        infoVLG.childForceExpandHeight = false;

        GameObject nameGO = new GameObject("Name", typeof(RectTransform));
        nameGO.transform.SetParent(infoGO.transform, false);
        nameGO.AddComponent<LayoutElement>().preferredHeight = 48f;
        TextMeshProUGUI nameText = nameGO.AddComponent<TextMeshProUGUI>();
        nameText.text      = recipe.resultQuantity > 1 ? $"{recipe.result.itemName}  x{recipe.resultQuantity}" : recipe.result.itemName;
        nameText.fontSize  = 30f;
        nameText.color     = Color.white;
        nameText.alignment = TextAlignmentOptions.Left;

        GameObject ingGO = new GameObject("Ingredients", typeof(RectTransform));
        ingGO.transform.SetParent(infoGO.transform, false);
        ingGO.AddComponent<LayoutElement>().preferredHeight = 36f;
        TextMeshProUGUI ingText = ingGO.AddComponent<TextMeshProUGUI>();
        var parts = new List<string>();
        foreach (var ing in recipe.ingredients)
            if (ing.item != null) parts.Add($"{ing.quantity}x {ing.item.itemName}");
        ingText.text      = string.Join("   |   ", parts);
        ingText.fontSize  = 22f;
        ingText.color     = new Color(0.75f, 0.75f, 0.75f, 1f);
        ingText.alignment = TextAlignmentOptions.Left;

        GameObject btnGO = new GameObject("CraftBtn", typeof(RectTransform));
        btnGO.transform.SetParent(rowGO.transform, false);
        LayoutElement btnLE = btnGO.AddComponent<LayoutElement>();
        btnLE.preferredWidth = 165f;
        btnLE.minWidth       = 165f;

        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 0.2f, 1f);

        Button btn = btnGO.AddComponent<Button>();
        CraftingRecipe captured = recipe;
        btn.onClick.AddListener(() => Craft(captured));

        GameObject labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(btnGO.transform, false);
        RectTransform labelRt = labelGO.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        TextMeshProUGUI btnText = labelGO.AddComponent<TextMeshProUGUI>();
        btnText.text      = "Craft";
        btnText.fontSize  = 27f;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color     = Color.white;

        return btn;
    }

    private void Craft(CraftingRecipe recipe)
    {
        if (!recipe.CanCraft()) return;
        foreach (var ing in recipe.ingredients)
            Inventory.Instance.RemoveItem(ing.item, ing.quantity);
        Inventory.Instance.AddItem(recipe.result, recipe.resultQuantity);
    }

    private void RefreshButtons()
    {
        if (_craftButtons == null || recipes == null) return;
        for (int i = 0; i < _craftButtons.Length; i++)
        {
            if (_craftButtons[i] == null || recipes[i] == null) continue;
            bool can = recipes[i].CanCraft();
            _craftButtons[i].interactable = can;
            Image img = _craftButtons[i].GetComponent<Image>();
            if (img != null)
                img.color = can ? new Color(0.2f, 0.6f, 0.2f, 1f) : new Color(0.35f, 0.35f, 0.35f, 1f);
        }
    }
}
