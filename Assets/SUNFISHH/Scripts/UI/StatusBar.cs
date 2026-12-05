using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.UI
{
    public abstract class StatusBar : MonoBehaviour
    {
        [SerializeField] private Slider bar;
        [SerializeField] private Image fillImage;
        [SerializeField] private TextMeshProUGUI percentText;
        [SerializeField] private Gradient fillColor;
        [SerializeField] private float fillSpeed = 2f;
        [SerializeField] private BarAnimator barAnimator;

        private float _shown;

        protected abstract float Ratio { get; }

        protected virtual void Start()
        {
            if (barAnimator == null) TryGetComponent(out barAnimator);
            Snap();
        }

        protected virtual void Update()
        {
            if (barAnimator != null)
            {
                barAnimator.SetValue(Ratio);
                _shown = barAnimator.Shown;
            }
            else _shown = Mathf.MoveTowards(_shown, Ratio, fillSpeed * Time.unscaledDeltaTime);
            Refresh();
        }

        protected void Snap()
        {
            _shown = Ratio;
            if (barAnimator != null) barAnimator.Snap(_shown);
            Refresh();
        }

        private void Refresh()
        {
            if (bar != null && barAnimator == null) bar.value = _shown;
            if (fillImage != null && fillColor != null) fillImage.color = fillColor.Evaluate(_shown);
            if (percentText != null) percentText.SetText("{0}%", Mathf.RoundToInt(_shown * 100f));
        }
    }
}
