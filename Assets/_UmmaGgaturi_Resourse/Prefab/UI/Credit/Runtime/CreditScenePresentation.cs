using UnityEngine;
using UnityEngine.UI;

public sealed class CreditScenePresentation : MonoBehaviour
{
    public Canvas fadeCanvas;
    public CanvasGroup fadeGroup;
    public Image blackOverlay;
    public RectTransform theEnd;
    [Min(0)] public float fadeSeconds = 2f;
    public Vector2 floatAmplitude = new Vector2(2f, 6f);
    [Min(.1f)] public float floatPeriod = 4.8f;
    public bool useUnscaledTime = true;
    Vector2 originalPosition;
    float elapsed;
    bool captured;

    void OnEnable()
    {
        if (theEnd) { originalPosition = theEnd.anchoredPosition; captured = true; }
        elapsed = 0;
        CoverScreen();
        if (fadeCanvas) fadeCanvas.enabled = fadeSeconds > 0;
        if (fadeGroup) { fadeGroup.alpha = fadeSeconds > 0 ? 1 : 0; fadeGroup.interactable = false; fadeGroup.blocksRaycasts = false; }
        if (blackOverlay) blackOverlay.raycastTarget = false;
    }
    void Update()
    {
        elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        if (fadeCanvas && fadeCanvas.enabled)
        {
            CoverScreen();
            float progress = fadeSeconds <= 0 ? 1 : Mathf.Clamp01(elapsed / fadeSeconds);
            if (fadeGroup) fadeGroup.alpha = 1 - Mathf.SmoothStep(0, 1, progress);
            if (progress >= 1) fadeCanvas.enabled = false;
        }
        if (theEnd && captured)
        {
            float phase = elapsed * Mathf.PI * 2 / Mathf.Max(.1f, floatPeriod);
            theEnd.anchoredPosition = originalPosition + new Vector2(Mathf.Sin(phase * .7f) * floatAmplitude.x, Mathf.Sin(phase) * floatAmplitude.y);
        }
    }
    void CoverScreen()
    {
        if (!blackOverlay || !fadeCanvas) return;
        var size = ((RectTransform)fadeCanvas.transform).rect.size;
        blackOverlay.rectTransform.sizeDelta = size + Vector2.one * 2;
    }
    void OnDisable()
    {
        if (theEnd && captured) theEnd.anchoredPosition = originalPosition;
        if (fadeGroup) fadeGroup.alpha = 0;
        if (fadeCanvas) fadeCanvas.enabled = false;
        captured = false;
    }
}
