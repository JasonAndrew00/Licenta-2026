using UnityEngine;
using UnityEngine.UI;

public class StatsHUD : MonoBehaviour
{
    private RectTransform _healthFillRT;
    private RectTransform _calorieFillRT;
    private RectTransform _hydrationFillRT;

    private static readonly Color ColHealth    = new Color(0.85f, 0.18f, 0.18f, 1f);
    private static readonly Color ColCalories  = new Color(0.95f, 0.65f, 0.10f, 1f);
    private static readonly Color ColHydration = new Color(0.18f, 0.52f, 0.95f, 1f);
    private static readonly Color ColBG        = new Color(0.08f, 0.08f, 0.08f, 0.80f);

    private const float BarWidth   = 260f;
    private const float BarHeight  = 32f;
    private const float BarSpacing = 12f;

    private void Start() => BuildHUD();

    private void Update()
    {
        if (_healthFillRT == null || PlayerStats.Instance == null) return;
        SetFill(_healthFillRT,    PlayerStats.Instance.HealthFraction);
        SetFill(_calorieFillRT,   PlayerStats.Instance.CalorieFraction);
        SetFill(_hydrationFillRT, PlayerStats.Instance.HydrationFraction);
    }

    private void SetFill(RectTransform rt, float fraction)
    {
        rt.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(fraction), BarHeight);
    }

    private void BuildHUD()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        var panel = new GameObject("StatsPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        var panelRT = panel.GetComponent<RectTransform>();
        panelRT.anchorMin        = Vector2.zero;
        panelRT.anchorMax        = Vector2.zero;
        panelRT.pivot            = Vector2.zero;
        panelRT.sizeDelta        = new Vector2(BarWidth, 3f * BarHeight + 2f * BarSpacing);
        panelRT.anchoredPosition = new Vector2(16f, 16f);

        _hydrationFillRT = MakeBar(panel.transform, 0, ColHydration);
        _calorieFillRT   = MakeBar(panel.transform, 1, ColCalories);
        _healthFillRT    = MakeBar(panel.transform, 2, ColHealth);
    }

    private RectTransform MakeBar(Transform parent, int index, Color color)
    {
        float y = index * (BarHeight + BarSpacing);

        var bgGO = new GameObject("Bar" + index + "BG", typeof(RectTransform));
        bgGO.transform.SetParent(parent, false);
        var bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin        = Vector2.zero;
        bgRT.anchorMax        = Vector2.zero;
        bgRT.pivot            = Vector2.zero;
        bgRT.anchoredPosition = new Vector2(0f, y);
        bgRT.sizeDelta        = new Vector2(BarWidth, BarHeight);
        bgGO.AddComponent<Image>().color = ColBG;

        var fillGO = new GameObject("Bar" + index + "Fill", typeof(RectTransform));
        fillGO.transform.SetParent(bgGO.transform, false);
        var fillRT = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin        = Vector2.zero;
        fillRT.anchorMax        = Vector2.zero;
        fillRT.pivot            = Vector2.zero;
        fillRT.anchoredPosition = Vector2.zero;
        fillRT.sizeDelta        = new Vector2(BarWidth, BarHeight);
        fillGO.AddComponent<Image>().color = color;

        return fillRT;
    }
}
