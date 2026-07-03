using UnityEngine;
using UnityEngine.InputSystem;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Time")]
    [Tooltip("How many real seconds one full game day lasts. 1440 = 24 real minutes per day.")]
    public float dayDuration = 1440f;
    [Range(0f, 24f)]
    public float startHour = 8f;

    [Header("Sun")]
    public Light sun;
    [Tooltip("Y-axis rotation of the sun (compass direction of noon sun).")]
    public float sunYRotation = -30f;

    [Header("Sun Colors")]
    public Color nightSunColor   = new Color(0.08f, 0.08f, 0.18f);
    public Color sunriseSunColor = new Color(1.00f, 0.65f, 0.35f);
    public Color daySunColor     = new Color(1.00f, 0.95f, 0.88f);
    public Color sunsetSunColor  = new Color(1.00f, 0.50f, 0.20f);

    [Header("Ambient Colors")]
    public Color nightAmbient = new Color(0.02f, 0.02f, 0.07f);
    public Color dayAmbient   = new Color(0.22f, 0.22f, 0.28f);

    [Header("Sun Intensity")]
    public AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f,    0.04f),
        new Keyframe(0.22f, 0.00f),
        new Keyframe(0.28f, 0.80f),
        new Keyframe(0.50f, 1.00f),
        new Keyframe(0.72f, 0.80f),
        new Keyframe(0.78f, 0.00f),
        new Keyframe(1f,    0.04f)
    );

    public float CurrentHour { get; private set; }
    public float TimeScale   { get; private set; } = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        CurrentHour = startHour;
    }

    private void Update()
    {
        HandleInput();
        AdvanceTime();
        UpdateSun();
    }

    private void HandleInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.rightBracketKey.wasPressedThisFrame)
            TimeScale = Mathf.Min(TimeScale * 2f, 64f);

        if (kb.leftBracketKey.wasPressedThisFrame)
            TimeScale = Mathf.Max(TimeScale * 0.5f, 0f);
    }

    private void AdvanceTime()
    {
        float hoursPerSecond = 24f / dayDuration;
        CurrentHour = (CurrentHour + hoursPerSecond * TimeScale * Time.deltaTime) % 24f;
        if (CurrentHour < 0f) CurrentHour += 24f;
    }

    private void UpdateSun()
    {
        if (sun == null) return;

        float t = CurrentHour / 24f;

        // -90 - midnight; 0 - 6am; 90 - noon – rotate the sun a full circle 
        float angle = t * 360f - 90f;
        sun.transform.rotation = Quaternion.Euler(angle, sunYRotation, 0f);

        sun.color     = SunColor(CurrentHour);
        sun.intensity = sunIntensity.Evaluate(t);

        float dayBlend = Mathf.Clamp01(sunIntensity.Evaluate(t) / 0.8f);
        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, dayBlend);
    }

    private Color SunColor(float hour)
    {
        if (hour < 6f)   return Color.Lerp(nightSunColor,   sunriseSunColor, hour / 6f);
        if (hour < 12f)  return Color.Lerp(sunriseSunColor, daySunColor,     (hour - 6f)  / 6f);
        if (hour < 18f)  return Color.Lerp(daySunColor,     sunsetSunColor,  (hour - 12f) / 6f);
        return                  Color.Lerp(sunsetSunColor,  nightSunColor,   (hour - 18f) / 6f);
    }

    public void LoadHour(float hour) { CurrentHour = Mathf.Repeat(hour, 24f); }

    public string GetFormattedTime()
    {
        int h = (int)CurrentHour;
        int m = (int)((CurrentHour - h) * 60f);
        return $"{h:D2}:{m:D2}";
    }
}
