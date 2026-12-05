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

        private float _shown;

        protected abstract float Ratio { get; }

        protected virtual void Start() => Snap();

        protected virtual void Update()
        {
            _shown = Mathf.MoveTowards(_shown, Ratio, fillSpeed * Time.unscaledDeltaTime);
            Refresh();
        }

        protected void Snap()
        {
            _shown = Ratio;
            Refresh();
        }

        private void Refresh()
        {
            if (bar != null) bar.value = _shown;
            if (fillImage != null && fillColor != null) fillImage.color = fillColor.Evaluate(_shown);
            if (percentText != null) percentText.SetText("{0}%", Mathf.RoundToInt(_shown * 100f));
        }
    }
}
