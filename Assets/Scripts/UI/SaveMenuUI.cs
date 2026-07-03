using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SaveMenuUI : MonoBehaviour
{
    public static SaveMenuUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Tooltip("Exact name of the main menu scene as it appears in Build Settings.")]
    public string mainMenuSceneName = "MainMenu";

    private GameObject      _overlay;
    private TextMeshProUGUI _feedbackText;
    private Coroutine       _feedbackRoutine;

    private struct SlotRow
    {
        public TextMeshProUGUI infoLabel;
        public Button          loadBtn;
        public Button          deleteBtn;
    }
    private SlotRow[] _slotRows;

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

    private void Update()
    {
        if (Keyboard.current == null) return;
        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (IsOpen) Close(); else Open();
    }

    public void Open()
    {
        if (BuildingSystem.Instance != null)
            BuildingSystem.Instance.ForceCloseMenu();

        IsOpen = true;
        _overlay.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale   = 0f;

        RefreshSlots();
    }

    public void Close()
    {
        IsOpen = false;
        _overlay.SetActive(false);
        Time.timeScale = 1f;

        bool anyUI = InventoryUI.IsOpen || CraftingUI.IsOpen || BuildMenuUI.IsOpen;
        if (!anyUI) Cursor.lockState = CursorLockMode.Locked;
    }

    private void RefreshSlots()
    {
        if (_slotRows == null) return;
        for (int i = 0; i < _slotRows.Length; i++)
        {
            bool exists = SaveIO.Exists(i);
            _slotRows[i].infoLabel.text         = exists ? SaveIO.GetTimestamp(i) : "— empty —";
            _slotRows[i].infoLabel.color        = exists
                ? new Color(0.80f, 0.90f, 0.80f, 1f)
                : new Color(0.50f, 0.50f, 0.50f, 1f);
            _slotRows[i].loadBtn.interactable   = exists;
            _slotRows[i].deleteBtn.interactable = exists;
        }
    }

    private void OnSave(int slot)
    {
        if (GameSaveManager.Instance == null)
        {
            ShowFeedback("GameSaveManager missing from scene!", Color.red);
            return;
        }
        GameSaveManager.Instance.SaveGame(slot);
        ShowFeedback($"Slot {slot + 1} saved.", new Color(0.55f, 1f, 0.55f));
        RefreshSlots();
    }

    private void OnLoad(int slot)
    {
        if (GameSaveManager.Instance == null)
        {
            ShowFeedback("GameSaveManager missing from scene!", Color.red);
            return;
        }
        GameSaveManager.Instance.LoadGame(slot);
    }

    private void OnDelete(int slot)
    {
        SaveIO.Delete(slot);
        ShowFeedback($"Slot {slot + 1} deleted.", new Color(1f, 0.75f, 0.30f));
        RefreshSlots();
    }

    private void OnReturnToMainMenu()
    {
        //reset cursor from game session
        IsOpen = false;
        Time.timeScale   = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        //reset the game manager when returning to main menu otherwise worlds get mismatched
        if (GameSaveManager.Instance != null)
            Destroy(GameSaveManager.Instance.gameObject);

        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowFeedback(string msg, Color color)
    {
        if (_feedbackText == null) return;
        _feedbackText.text  = msg;
        _feedbackText.color = color;
        if (_feedbackRoutine != null) StopCoroutine(_feedbackRoutine);
        _feedbackRoutine = StartCoroutine(ClearFeedback());
    }

    private IEnumerator ClearFeedback()
    {
        yield return new WaitForSecondsRealtime(3f);
        if (_feedbackText != null) _feedbackText.text = "";
    }

    private void BuildOverlay()
    {
        _overlay = new GameObject("Overlay", typeof(RectTransform));
        _overlay.transform.SetParent(transform, false);
        var oRt = _overlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero; oRt.anchorMax = Vector2.one;
        oRt.offsetMin = oRt.offsetMax = Vector2.zero;
        _overlay.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
        _overlay.SetActive(false);

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(_overlay.transform, false);
        var pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.pivot     = new Vector2(0.5f, 0.5f);
        pRt.sizeDelta = new Vector2(460f, 0f);
        pRt.anchoredPosition = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.12f, 0.97f);

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.spacing              = 8f;
        vlg.padding              = new RectOffset(24, 24, 28, 28);
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = true;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        MakeText(panel.transform, "PAUSED", 34f, Color.white, 52f, bold: true);
        MakeDivider(panel.transform);
        MakeSpacer(panel.transform, 4f);

        _slotRows = new SlotRow[SaveIO.SlotCount];
        for (int i = 0; i < SaveIO.SlotCount; i++)
            _slotRows[i] = BuildSlotRow(panel.transform, i);

        MakeSpacer(panel.transform, 6f);
        MakeDivider(panel.transform);
        MakeSpacer(panel.transform, 6f);

        MakeButton(panel.transform, "Resume", new Color(0.20f, 0.42f, 0.20f, 1f), () => Close());
        MakeSpacer(panel.transform, 4f);
        MakeButton(panel.transform, "Return to Main Menu", new Color(0.22f, 0.30f, 0.50f, 1f), OnReturnToMainMenu);
        MakeSpacer(panel.transform, 4f);
        MakeButton(panel.transform, "Quit",   new Color(0.48f, 0.14f, 0.14f, 1f), OnQuit);

        MakeSpacer(panel.transform, 8f);
        _feedbackText = MakeText(panel.transform, "", 18f, new Color(0.55f, 1f, 0.55f), 26f);
    }

    private SlotRow BuildSlotRow(Transform parent, int slot)
    {
        var row = new GameObject($"Slot{slot + 1}Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        row.AddComponent<Image>().color = new Color(0.18f, 0.18f, 0.18f, 1f);
        row.AddComponent<LayoutElement>().preferredHeight = 62f;

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = 0f;
        hlg.padding              = new RectOffset(12, 8, 10, 10);
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = true;
        hlg.childAlignment       = TextAnchor.MiddleLeft;

        var info = new GameObject("Info", typeof(RectTransform));
        info.transform.SetParent(row.transform, false);
        var infoLe = info.AddComponent<LayoutElement>();
        infoLe.flexibleWidth = 1f;

        var infoVlg = info.AddComponent<VerticalLayoutGroup>();
        infoVlg.spacing              = 2f;
        infoVlg.childControlWidth    = true;
        infoVlg.childControlHeight   = true;
        infoVlg.childForceExpandWidth  = true;
        infoVlg.childForceExpandHeight = false;
        infoVlg.childAlignment       = TextAnchor.MiddleLeft;

        var slotTitle = MakeText(info.transform, $"Slot {slot + 1}", 17f,
            new Color(0.88f, 0.88f, 0.88f, 1f), 22f, bold: true);
        slotTitle.alignment = TextAlignmentOptions.Left;

        var infoLbl = MakeText(info.transform, "— empty —", 13f,
            new Color(0.50f, 0.50f, 0.50f, 1f), 17f);
        infoLbl.alignment = TextAlignmentOptions.Left;

        var btns = new GameObject("Buttons", typeof(RectTransform));
        btns.transform.SetParent(row.transform, false);
        var btnsLe = btns.AddComponent<LayoutElement>();
        btnsLe.preferredWidth = 178f;
        btnsLe.flexibleWidth  = 0f;

        var btnsHlg = btns.AddComponent<HorizontalLayoutGroup>();
        btnsHlg.spacing              = 4f;
        btnsHlg.childControlWidth    = true;
        btnsHlg.childControlHeight   = true;
        btnsHlg.childForceExpandWidth  = false;
        btnsHlg.childForceExpandHeight = true;
        btnsHlg.childAlignment       = TextAnchor.MiddleRight;

        int s = slot;
        var saveBtn   = MakeSmallBtn(btns.transform, "Save", new Color(0.18f, 0.28f, 0.55f, 1f), 64f, () => OnSave(s));
        var loadBtn   = MakeSmallBtn(btns.transform, "Load", new Color(0.15f, 0.42f, 0.22f, 1f), 64f, () => OnLoad(s));
        var deleteBtn = MakeSmallBtn(btns.transform, "✕",    new Color(0.50f, 0.14f, 0.14f, 1f), 42f, () => OnDelete(s));

        return new SlotRow { infoLabel = infoLbl, loadBtn = loadBtn, deleteBtn = deleteBtn };
    }

    private static Button MakeSmallBtn(Transform parent, string label, Color bg, float width,
                                       UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.flexibleWidth  = 0f;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(action);

        var lbl = new GameObject("Lbl", typeof(RectTransform));
        lbl.transform.SetParent(go.transform, false);
        var lRt = lbl.GetComponent<RectTransform>();
        lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
        lRt.offsetMin = lRt.offsetMax = Vector2.zero;
        var tmp = lbl.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 15f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;

        return btn;
    }

    private static Button MakeButton(Transform parent, string label, Color bg,
                                     UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 52f;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(action);

        var lbl = new GameObject("Lbl", typeof(RectTransform));
        lbl.transform.SetParent(go.transform, false);
        var lRt = lbl.GetComponent<RectTransform>();
        lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
        lRt.offsetMin = lRt.offsetMax = Vector2.zero;
        var tmp = lbl.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 22f;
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
        go.AddComponent<Image>().color = new Color(0.38f, 0.38f, 0.38f, 1f);
    }

    private static void MakeSpacer(Transform parent, float height)
    {
        var go = new GameObject("Spacer", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
    }
}
