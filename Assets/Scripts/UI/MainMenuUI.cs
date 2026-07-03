using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    [Tooltip("Exact name of your game/play scene as it appears in Build Settings.")]
    public string gameSceneName = "SampleScene";

    private GameObject _mainPanel;
    private GameObject _worldSelectPanel;
    private GameObject _newWorldPanel;

    private Transform              _worldListContent;
    private List<WorldInfo>        _worlds = new List<WorldInfo>();
    private TextMeshProUGUI        _wsFeedback;

    private TMP_InputField         _nameField;
    private TMP_InputField         _seedField;
    private Toggle                 _togTrees, _togAnimals, _togCaves, _togRivers;
    private Slider                 _sliderCalorie, _sliderHydration, _sliderStarvation;
    private TextMeshProUGUI        _lblCalorie, _lblHydration, _lblStarvation;
    private TextMeshProUGUI        _nwFeedback;

    private void Awake()
    {
        var rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        BuildBackground();
        BuildMainPanel();
        BuildWorldSelectPanel();
        BuildNewWorldPanel();

        ShowMain();
    }

    private void ShowMain()
    {
        _mainPanel.SetActive(true);
        _worldSelectPanel.SetActive(false);
        _newWorldPanel.SetActive(false);
    }

    private void ShowWorldSelect()
    {
        _mainPanel.SetActive(false);
        _worldSelectPanel.SetActive(true);
        _newWorldPanel.SetActive(false);
        RefreshWorldList();
    }

    private void ShowNewWorld()
    {
        _mainPanel.SetActive(false);
        _worldSelectPanel.SetActive(false);
        _newWorldPanel.SetActive(true);
        _nameField.text = "";
        _seedField.text = Random.Range(1, 99999).ToString();
        _togTrees.isOn   = true;
        _togAnimals.isOn = true;
        _togCaves.isOn   = false;
        _togRivers.isOn  = true;
        _sliderCalorie.value    = 1f; _lblCalorie.text    = "1.0x";
        _sliderHydration.value  = 1f; _lblHydration.text  = "1.0x";
        _sliderStarvation.value = 1f; _lblStarvation.text = "1.0x";
        SetFeedback(_nwFeedback, "", Color.white);
    }

    private void BuildBackground()
    {
        var bg = new GameObject("Background", typeof(RectTransform));
        bg.transform.SetParent(transform, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.10f, 1f);
    }

    private void BuildMainPanel()
    {
        _mainPanel = MakeCentredPanel(480f);
        var vlg = _mainPanel.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;

        MakeText(_mainPanel.transform, "SURVIVE", 52f, new Color(0.85f, 0.75f, 0.45f), 70f, bold: true);
        MakeSpacer(_mainPanel.transform, 20f);
        MakeButton(_mainPanel.transform, "Play",   new Color(0.18f, 0.38f, 0.18f), 56f, ShowWorldSelect);
        MakeButton(_mainPanel.transform, "Quit",   new Color(0.40f, 0.12f, 0.12f), 46f, QuitGame);
    }

    private void BuildWorldSelectPanel()
    {
        _worldSelectPanel = MakeCentredPanel(520f);

        MakeText(_worldSelectPanel.transform, "SELECT WORLD", 30f, Color.white, 46f, bold: true);
        MakeDivider(_worldSelectPanel.transform);
        MakeSpacer(_worldSelectPanel.transform, 4f);

        var scrollHost = new GameObject("ScrollHost", typeof(RectTransform));
        scrollHost.transform.SetParent(_worldSelectPanel.transform, false);
        var sle = scrollHost.AddComponent<LayoutElement>();
        sle.preferredHeight = 320f;
        sle.flexibleWidth   = 1f;

        var viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.transform.SetParent(scrollHost.transform, false);
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = vpRt.offsetMax = Vector2.zero;
        var vpImg = viewport.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.01f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        var cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot     = new Vector2(0.5f, 1f);
        cRt.offsetMin = cRt.offsetMax = Vector2.zero;
        var cVlg = content.AddComponent<VerticalLayoutGroup>();
        cVlg.spacing = 6f;
        cVlg.childControlWidth = cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _worldListContent = content.transform;

        var sr = scrollHost.AddComponent<ScrollRect>();
        sr.content    = cRt;
        sr.viewport   = vpRt;
        sr.horizontal = false;
        sr.vertical   = true;
        sr.scrollSensitivity = 30f;

        MakeSpacer(_worldSelectPanel.transform, 6f);
        MakeDivider(_worldSelectPanel.transform);
        MakeSpacer(_worldSelectPanel.transform, 6f);

        MakeButton(_worldSelectPanel.transform, "+ New World", new Color(0.18f, 0.28f, 0.50f), 50f, ShowNewWorld);
        MakeSpacer(_worldSelectPanel.transform, 4f);
        MakeButton(_worldSelectPanel.transform, "← Back",     new Color(0.25f, 0.25f, 0.25f), 42f, ShowMain);

        MakeSpacer(_worldSelectPanel.transform, 6f);
        _wsFeedback = MakeText(_worldSelectPanel.transform, "", 16f, new Color(1f, 0.5f, 0.3f), 22f);
    }

    private void RefreshWorldList()
    {
        foreach (Transform child in _worldListContent)
            Destroy(child.gameObject);

        _worlds = WorldManager.LoadAll();

        if (_worlds.Count == 0)
        {
            var empty = MakeText(_worldListContent, "No worlds yet — create one below.",
                                 16f, new Color(0.55f, 0.55f, 0.55f), 40f);
            empty.alignment = TextAlignmentOptions.Center;
            return;
        }

        foreach (var w in _worlds)
            BuildWorldRow(w);
    }

    private void BuildWorldRow(WorldInfo w)
    {
        var row = new GameObject($"World{w.index}", typeof(RectTransform));
        row.transform.SetParent(_worldListContent, false);
        row.AddComponent<Image>().color = new Color(0.15f, 0.16f, 0.18f, 1f);
        row.AddComponent<LayoutElement>().preferredHeight = 68f;

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(12, 8, 8, 8);
        hlg.spacing = 6f;
        hlg.childControlWidth = hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = true;
        hlg.childAlignment = TextAnchor.MiddleLeft;

        var info = new GameObject("Info", typeof(RectTransform));
        info.transform.SetParent(row.transform, false);
        info.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var ivlg = info.AddComponent<VerticalLayoutGroup>();
        ivlg.childControlWidth = ivlg.childControlHeight = true;
        ivlg.childForceExpandWidth = true; ivlg.childForceExpandHeight = false;
        ivlg.spacing = 2f; ivlg.childAlignment = TextAnchor.MiddleLeft;

        var nameLabel = MakeText(info.transform, w.name, 17f,
            new Color(0.90f, 0.88f, 0.82f), 22f, bold: true);
        nameLabel.alignment = TextAlignmentOptions.Left;

        string flags = string.Join(" · ", BuildFlagList(w));
        string sub   = string.IsNullOrEmpty(w.lastPlayedAt)
            ? $"Created {w.createdAt}  |  {flags}"
            : $"Played {w.lastPlayedAt}  |  {flags}";
        var subLabel = MakeText(info.transform, sub, 12f,
            new Color(0.55f, 0.55f, 0.55f), 16f);
        subLabel.alignment = TextAlignmentOptions.Left;

        var btns = new GameObject("Btns", typeof(RectTransform));
        btns.transform.SetParent(row.transform, false);
        var ble = btns.AddComponent<LayoutElement>();
        ble.preferredWidth = 128f; ble.flexibleWidth = 0f;
        var bhlg = btns.AddComponent<HorizontalLayoutGroup>();
        bhlg.spacing = 4f;
        bhlg.childControlWidth = bhlg.childControlHeight = true;
        bhlg.childForceExpandWidth = false; bhlg.childForceExpandHeight = true;
        bhlg.childAlignment = TextAnchor.MiddleRight;

        WorldInfo captured = w;
        MakeSmallBtn(btns.transform, "Play",  new Color(0.15f, 0.38f, 0.18f), 80f, () => EnterWorld(captured));
        MakeSmallBtn(btns.transform, "X",     new Color(0.48f, 0.13f, 0.13f), 40f, () => DeleteWorld(captured));
    }

    private static List<string> BuildFlagList(WorldInfo w)
    {
        var f = new List<string>();
        if (w.hasTrees)   f.Add("Trees");
        if (w.hasAnimals) f.Add("Animals");
        if (w.hasRivers)  f.Add("Rivers");
        if (w.hasCaves)   f.Add("Caves");
        return f;
    }

    private void EnterWorld(WorldInfo w)
    {
        WorldManager.SetActive(w, isNew: false);
        SceneManager.LoadScene(gameSceneName);
    }

    private void DeleteWorld(WorldInfo w)
    {
        WorldManager.Delete(w.index);
        SetFeedback(_wsFeedback, $"\"{w.name}\" deleted.", new Color(1f, 0.6f, 0.3f));
        RefreshWorldList();
    }

    private void BuildNewWorldPanel()
    {
        _newWorldPanel = MakeCentredPanel(480f);

        MakeText(_newWorldPanel.transform, "NEW WORLD", 28f, Color.white, 42f, bold: true);
        MakeDivider(_newWorldPanel.transform);
        MakeSpacer(_newWorldPanel.transform, 6f);

        MakeLabelRow(_newWorldPanel.transform, "World name");
        _nameField = MakeInputField(_newWorldPanel.transform, "My World", 42f);

        MakeSpacer(_newWorldPanel.transform, 4f);

        MakeLabelRow(_newWorldPanel.transform, "Seed  (integer)");
        _seedField = MakeInputField(_newWorldPanel.transform, "12345", 42f);
        _seedField.contentType = TMP_InputField.ContentType.IntegerNumber;

        MakeSpacer(_newWorldPanel.transform, 8f);
        MakeDivider(_newWorldPanel.transform);
        MakeSpacer(_newWorldPanel.transform, 6f);

        MakeLabelRow(_newWorldPanel.transform, "Features");
        _togTrees   = MakeToggleRow(_newWorldPanel.transform, "Trees",                    true);
        _togAnimals = MakeToggleRow(_newWorldPanel.transform, "Animals",                  true);
        _togRivers  = MakeToggleRow(_newWorldPanel.transform, "Rivers  (experimental)",   true);
        _togCaves   = MakeToggleRow(_newWorldPanel.transform, "Caves  (experimental)",    false);

        MakeSpacer(_newWorldPanel.transform, 10f);
        MakeDivider(_newWorldPanel.transform);
        MakeSpacer(_newWorldPanel.transform, 6f);

        MakeLabelRow(_newWorldPanel.transform, "Survival rates  (1.0x = default)");
        MakeSpacer(_newWorldPanel.transform, 2f);
        _sliderCalorie    = MakeSliderRow(_newWorldPanel.transform, "Hunger speed",       0.25f, 4f, 1f, out _lblCalorie);
        _sliderHydration  = MakeSliderRow(_newWorldPanel.transform, "Thirst speed",       0.25f, 4f, 1f, out _lblHydration);
        _sliderStarvation = MakeSliderRow(_newWorldPanel.transform, "Starvation damage",  0.25f, 4f, 1f, out _lblStarvation);

        MakeSpacer(_newWorldPanel.transform, 10f);
        MakeDivider(_newWorldPanel.transform);
        MakeSpacer(_newWorldPanel.transform, 6f);

        MakeButton(_newWorldPanel.transform, "Create World", new Color(0.18f, 0.38f, 0.18f), 52f, OnCreateWorld);
        MakeSpacer(_newWorldPanel.transform, 4f);
        MakeButton(_newWorldPanel.transform, "← Back",      new Color(0.25f, 0.25f, 0.25f), 42f, ShowWorldSelect);

        MakeSpacer(_newWorldPanel.transform, 6f);
        _nwFeedback = MakeText(_newWorldPanel.transform, "", 16f, new Color(1f, 0.4f, 0.4f), 22f);
    }

    private void OnCreateWorld()
    {
        string worldName = _nameField.text.Trim();
        if (string.IsNullOrEmpty(worldName)) worldName = "Unnamed World";

        if (!int.TryParse(_seedField.text, out int seed))
            seed = Random.Range(1, 99999);

        var info = WorldManager.Create(worldName, seed,
            _togTrees.isOn, _togAnimals.isOn, _togCaves.isOn, _togRivers.isOn,
            _sliderCalorie.value, _sliderHydration.value, _sliderStarvation.value);

        WorldManager.SetActive(info, isNew: true);
        SceneManager.LoadScene(gameSceneName);
    }

    private GameObject MakeCentredPanel(float width)
    {
        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(transform, false);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, 0f);
        rt.anchoredPosition = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.11f, 0.12f, 0.14f, 0.97f);
        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 8f;
        vlg.childControlWidth    = vlg.childControlHeight    = true;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return panel;
    }

    private static void MakeButton(Transform parent, string label, Color bg, float height,
                                   UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(action);
        var lbl = MakeTextOverlay(go.transform, label, 20f);
        lbl.fontStyle = FontStyles.Bold;
    }

    private static void MakeSmallBtn(Transform parent, string label, Color bg, float width,
                                     UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth  = width;
        le.flexibleWidth   = 0f;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(action);
        MakeTextOverlay(go.transform, label, 14f);
    }

    private static TextMeshProUGUI MakeTextOverlay(Transform parent, string text, float size)
    {
        var lbl = new GameObject("Lbl", typeof(RectTransform));
        lbl.transform.SetParent(parent, false);
        var rt = lbl.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var tmp = lbl.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return tmp;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string text, float size,
                                            Color color, float height, bool bold = false)
    {
        var go = new GameObject("Txt", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    private static void MakeLabelRow(Transform parent, string label)
    {
        var t = MakeText(parent, label, 13f, new Color(0.6f, 0.6f, 0.6f), 18f);
        t.alignment = TextAlignmentOptions.Left;
    }

    private static TMP_InputField MakeInputField(Transform parent, string placeholder, float height)
    {
        var go = new GameObject("Input", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = height;
        go.AddComponent<Image>().color = new Color(0.20f, 0.21f, 0.23f, 1f);

        var field = go.AddComponent<TMP_InputField>();

        var textArea = new GameObject("TextArea", typeof(RectTransform));
        textArea.transform.SetParent(go.transform, false);
        var taRt = textArea.GetComponent<RectTransform>();
        taRt.anchorMin = Vector2.zero; taRt.anchorMax = Vector2.one;
        taRt.offsetMin = new Vector2(8, 0); taRt.offsetMax = new Vector2(-8, 0);
        textArea.AddComponent<RectMask2D>();

        var ph = new GameObject("Placeholder", typeof(RectTransform));
        ph.transform.SetParent(textArea.transform, false);
        SetFullStretch(ph.GetComponent<RectTransform>());
        var phTmp = ph.AddComponent<TextMeshProUGUI>();
        phTmp.text = placeholder; phTmp.fontSize = 16f;
        phTmp.alignment = TextAlignmentOptions.MidlineLeft;
        phTmp.color = new Color(0.45f, 0.45f, 0.45f);
        phTmp.fontStyle = FontStyles.Italic;

        var txt = new GameObject("Text", typeof(RectTransform));
        txt.transform.SetParent(textArea.transform, false);
        SetFullStretch(txt.GetComponent<RectTransform>());
        var txtTmp = txt.AddComponent<TextMeshProUGUI>();
        txtTmp.text = ""; txtTmp.fontSize = 16f;
        txtTmp.alignment = TextAlignmentOptions.MidlineLeft;
        txtTmp.color = Color.white;

        field.textViewport  = taRt;
        field.textComponent = txtTmp;
        field.placeholder   = phTmp;

        return field;
    }

    private static Toggle MakeToggleRow(Transform parent, string label, bool defaultOn)
    {
        var row = new GameObject("TogRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        row.AddComponent<LayoutElement>().preferredHeight = 34f;
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childControlWidth = hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleLeft; hlg.spacing = 10f;

        var box = new GameObject("Box", typeof(RectTransform));
        box.transform.SetParent(row.transform, false);
        var ble = box.AddComponent<LayoutElement>();
        ble.preferredWidth = 24f; ble.flexibleWidth = 0f;
        ble.preferredHeight = 24f;
        box.AddComponent<Image>().color = new Color(0.28f, 0.28f, 0.30f);

        var check = new GameObject("Check", typeof(RectTransform));
        check.transform.SetParent(box.transform, false);
        SetFullStretch(check.GetComponent<RectTransform>());
        check.AddComponent<Image>().color = new Color(0.30f, 0.75f, 0.35f);

        var tog = row.AddComponent<Toggle>();
        tog.targetGraphic = box.GetComponent<Image>();
        tog.graphic       = check.GetComponent<Image>();
        tog.isOn          = defaultOn;

        var lbl = new GameObject("Lbl", typeof(RectTransform));
        lbl.transform.SetParent(row.transform, false);
        lbl.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var tmp = lbl.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 15f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(0.88f, 0.88f, 0.88f);

        return tog;
    }

    private static void MakeDivider(Transform parent)
    {
        var go = new GameObject("Div", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 2f;
        go.AddComponent<Image>().color = new Color(0.32f, 0.32f, 0.32f);
    }

    private static void MakeSpacer(Transform parent, float h)
    {
        var go = new GameObject("Sp", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = h;
    }

    private static void SetFullStretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static void SetFeedback(TextMeshProUGUI lbl, string msg, Color color)
    {
        if (lbl == null) return;
        lbl.text  = msg;
        lbl.color = color;
    }

    private static Slider MakeSliderRow(Transform parent, string label,
                                        float min, float max, float defaultVal,
                                        out TextMeshProUGUI valueLbl)
    {
        var row = new GameObject("SlRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        row.AddComponent<LayoutElement>().preferredHeight = 34f;
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childControlWidth = hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleLeft; hlg.spacing = 8f;

        var lblGO = new GameObject("Lbl", typeof(RectTransform));
        lblGO.transform.SetParent(row.transform, false);
        lblGO.AddComponent<LayoutElement>().preferredWidth = 145f;
        var lblTmp = lblGO.AddComponent<TextMeshProUGUI>();
        lblTmp.text = label; lblTmp.fontSize = 13f;
        lblTmp.alignment = TextAlignmentOptions.Left;
        lblTmp.color = new Color(0.80f, 0.80f, 0.80f);

        var slGO = new GameObject("Slider", typeof(RectTransform));
        slGO.transform.SetParent(row.transform, false);
        slGO.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var bg = new GameObject("Bg", typeof(RectTransform));
        bg.transform.SetParent(slGO.transform, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.3f); bgRt.anchorMax = new Vector2(1f, 0.7f);
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.22f, 0.22f, 0.24f);

        var fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(slGO.transform, false);
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.3f); faRt.anchorMax = new Vector2(1f, 0.7f);
        faRt.offsetMin = new Vector2(5f, 0f); faRt.offsetMax = new Vector2(-15f, 0f);

        var fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(fillArea.transform, false);
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        fill.AddComponent<Image>().color = new Color(0.28f, 0.55f, 0.82f);

        var handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(slGO.transform, false);
        var haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(10f, 0f); haRt.offsetMax = new Vector2(-10f, 0f);

        var handle = new GameObject("Handle", typeof(RectTransform));
        handle.transform.SetParent(handleArea.transform, false);
        var handleRt = handle.GetComponent<RectTransform>();
        handleRt.anchorMin = handleRt.anchorMax = new Vector2(0f, 0.5f);
        handleRt.sizeDelta = new Vector2(18f, 18f);
        var handleImg = handle.AddComponent<Image>();
        handleImg.color = Color.white;

        var slider = slGO.AddComponent<Slider>();
        slider.fillRect      = fillRt;
        slider.handleRect    = handleRt;
        slider.targetGraphic = handleImg;
        slider.direction     = Slider.Direction.LeftToRight;
        slider.minValue      = min;
        slider.maxValue      = max;
        slider.value         = defaultVal;

        var valGO = new GameObject("Val", typeof(RectTransform));
        valGO.transform.SetParent(row.transform, false);
        valGO.AddComponent<LayoutElement>().preferredWidth = 42f;
        valueLbl = valGO.AddComponent<TextMeshProUGUI>();
        valueLbl.text = $"{defaultVal:F1}x"; valueLbl.fontSize = 13f;
        valueLbl.alignment = TextAlignmentOptions.Right;
        valueLbl.color = new Color(0.65f, 0.88f, 0.65f);

        var capturedLbl = valueLbl;
        slider.onValueChanged.AddListener(v => capturedLbl.text = $"{v:F1}x");

        return slider;
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
