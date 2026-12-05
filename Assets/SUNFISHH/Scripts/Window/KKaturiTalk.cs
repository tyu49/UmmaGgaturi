using UnityEngine;

namespace SUNFISHH.Scripts
{
    public class KKaturiTalk : AbstractWindow
    {
        [SerializeField] private RectTransform content;

        protected override void Awake()
        {
            base.Awake();
            FitContent();
        }

        private void OnRectTransformDimensionsChange() => FitContent();
        
        private void FitContent()
        {
            if (content == null || !(content.parent is RectTransform area))
                return;

            Vector2 size = content.sizeDelta;
            if (size.x <= 0f || size.y <= 0f)
                return;

            float scale = Mathf.Min(area.rect.width / size.x, area.rect.height / size.y);
            content.localScale = Vector3.one * Mathf.Max(scale, 0f);
        }
    }
}
