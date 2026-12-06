using UnityEngine;
using UnityEngine.UI;

public sealed class FixedAnchorVolumeSlider : Slider
{
    public Vector2 handleSize = new Vector2(18, 24);
    protected override void Set(float input, bool sendCallback = true) { base.Set(input, sendCallback); FixHandle(); }
    protected override void OnEnable() { base.OnEnable(); FixHandle(); }
    protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); FixHandle(); }
    protected override void OnDidApplyAnimationProperties() { base.OnDidApplyAnimationProperties(); FixHandle(); }
    public override void Rebuild(CanvasUpdate update) { base.Rebuild(update); FixHandle(); }
    void FixHandle()
    {
        if (!handleRect || !(handleRect.parent is RectTransform parent)) return;
        handleRect.anchorMin = handleRect.anchorMax = Vector2.one * .5f;
        handleRect.sizeDelta = handleSize;
        handleRect.anchoredPosition = new Vector2(Mathf.Lerp(-parent.rect.width * .5f, parent.rect.width * .5f, normalizedValue), 0);
    }
}
