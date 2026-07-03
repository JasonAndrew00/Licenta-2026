using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DeathScreenUI : MonoBehaviour
{
    public static DeathScreenUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    private GameObject _overlay;

    private void Awake()
    {
        Instance = this;

        var rt = GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = GetComponent<Image>();
        if (img != null) img.raycastTarget = false;

        BuildOverlay();
    }

    public void Open()
    {
        if (BuildingSystem.Instance != null)
            BuildingSystem.Instance.ForceCloseMenu();

        IsOpen = true;
        _overlay.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    public void Close()
    {
        IsOpen = false;
        _overlay.SetActive(false);

        bool anyUI = InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen || SaveMenuUI.IsOpen;
        if (!anyUI) Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnRespawn() => PlayerStats.Instance?.Respawn();

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildOverlay()
    {
        _overlay = new GameObject("DeathOverlay", typeof(RectTransform));
        _overlay.transform.SetParent(transform, false);
        var oRt = _overlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero; oRt.anchorMax = Vector2.one;
        oRt.offsetMin = oRt.offsetMax = Vector2.zero;
        _overlay.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
        _overlay.SetActive(false);

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(_overlay.transform, false);
        var pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.pivot     = new Vector2(0.5f, 0.5f);
        pRt.sizeDelta = new Vector2(520f, 0f);
        pRt.anchoredPosition = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.10f, 0.05f, 0.05f, 0.97f);

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.spacing                = 14f;
        vlg.padding                = new RectOffset(30, 30, 36, 36);
        vlg.childControlWidth      = true;
        vlg.childControlHeight     = true;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        MakeText(panel.transform, "YOU DIED", 56f, new Color(0.85f, 0.15f, 0.15f), 80f, bold: true);
        MakeText(panel.transform,
            "Your belongings dropped where you fell.\nReturn there to recover them.",
            18f, new Color(0.82f, 0.82f, 0.82f), 56f);

        MakeSpacer(panel.transform, 8f);
        MakeDivider(panel.transform);
        MakeSpacer(panel.transform, 8f);

        MakeButton(panel.transform, "Respawn", new Color(0.20f, 0.42f, 0.20f, 1f), OnRespawn);
        MakeSpacer(panel.transform, 4f);
        MakeButton(panel.transform, "Quit",    new Color(0.48f, 0.14f, 0.14f, 1f), OnQuit);
    }

    private static Button MakeButton(Transform parent, string label, Color bg,
                                     UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 56f;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(action);

        var lbl = new GameObject("Lbl", typeof(RectTransform));
        lbl.transform.SetParent(go.transform, false);
        var lRt = lbl.GetComponent<RectTransform>();
        lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
        lRt.offsetMin = lRt.offsetMax = Vector2.zero;
        var tmp = lbl.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 24f;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;

        return btn;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string text, float fontSize,
                                            Color color, float height, bool bold = false)
    {
        var go = new GameObject("Txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = color;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    private static void MakeDivider(Transform parent)
    {
        var go = new GameObject("Divider", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 2f;
        go.AddComponent<Image>().color = new Color(0.38f, 0.20f, 0.20f, 1f);
    }

    private static void MakeSpacer(Transform parent, float height)
    {
        var go = new GameObject("Spacer", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
    }
}
