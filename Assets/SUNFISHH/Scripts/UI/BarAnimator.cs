using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.UI
{
    public class BarAnimator : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image trail;
        [SerializeField] private Color trailColor = new(1f, 1f, 1f, 0.85f);
        [SerializeField] private float fillSpeed = 4f;
        [SerializeField] private float trailDelay = 0.35f;
        [SerializeField] private float trailSpeed = 1.2f;

        private float _target = 1f;
        private float _shown = 1f;
        private float _trail = 1f;
        private float _trailStartTime;
        private bool _inited;

        public float Shown => _shown;

        private void Awake() => Init();

        private void Init()
        {
            if (_inited) return;
            _inited = true;

            if (fill == null && slider != null) fill = slider.fillRect;
            if (trail == null && fill != null) trail = CreateTrail();
        }

        public void SetValue(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (Mathf.Approximately(ratio, _target)) return;

            if (ratio < _target) _trailStartTime = Time.unscaledTime + trailDelay;
            _target = ratio;
        }

        public void Snap(float ratio)
        {
            Init();
            _target = _shown = _trail = Mathf.Clamp01(ratio);
            Apply();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _shown = Mathf.MoveTowards(_shown, _target, fillSpeed * dt);

            if (_target > _trail) _trail = _target;
            else if (Time.unscaledTime >= _trailStartTime) _trail = Mathf.MoveTowards(_trail, _shown, trailSpeed * dt);

            Apply();
        }

        private void Apply()
        {
            if (slider != null) slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue, slider.maxValue, _shown));
            else if (fill != null) SetRatio(fill, _shown);

            if (trail != null) SetRatio(trail.rectTransform, _trail);
        }

        private static void SetRatio(RectTransform rt, float ratio)
        {
            if (rt.TryGetComponent(out Image image) && image.type == Image.Type.Filled)
            {
                image.fillAmount = ratio;
                return;
            }
            rt.anchorMax = new Vector2(ratio, rt.anchorMax.y);
        }
        
        private Image CreateTrail()
        {
            var obj = new GameObject("Trail", typeof(RectTransform), typeof(Image));
            obj.layer = fill.gameObject.layer;

            var rt = (RectTransform)obj.transform;
            rt.SetParent(fill.parent, false);
            rt.SetSiblingIndex(fill.GetSiblingIndex());
            rt.anchorMin = new Vector2(fill.anchorMin.x, 0f);
            rt.anchorMax = new Vector2(fill.anchorMax.x, 1f);
            rt.pivot = fill.pivot;
            rt.sizeDelta = fill.sizeDelta;
            rt.anchoredPosition = fill.anchoredPosition;

            var image = obj.GetComponent<Image>();
            image.color = trailColor;
            image.raycastTarget = false;
            if (fill.TryGetComponent(out Image source))
            {
                image.sprite = source.sprite;
                image.type = source.type;
                image.fillMethod = source.fillMethod;
                image.fillOrigin = source.fillOrigin;
            }
            return image;
        }
    }
}
