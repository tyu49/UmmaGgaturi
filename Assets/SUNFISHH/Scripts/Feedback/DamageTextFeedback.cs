using PrimeTween;
using SUNFISHH.Scripts.System;
using TMPro;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class DamageTextFeedback : AbstractFeedback
    {
        [SerializeField] private TextMeshProUGUI textPrefab;
        [SerializeField] private Color textColor = Color.white;
        [SerializeField] private float fontSize = 36f;
        [SerializeField] private float rise = 60f;
        [SerializeField] private float duration = 0.6f;
        [SerializeField] private float randomX = 20f;

        private static PoolManager<TextMeshProUGUI> _pool;
        private static Canvas _poolCanvas;

        private FeedbackPlayer _feedbackPlayer;

        private void Awake()
        {
            _feedbackPlayer = GetComponent<FeedbackPlayer>();
        }

        public override void CreateFeedback()
        {
            if (_feedbackPlayer == null || !EnsurePool()) return;

            var text = _pool.GetPoolItem();
            text.transform.SetParent(_poolCanvas.transform, false);
            text.transform.SetAsLastSibling();
            text.text = _feedbackPlayer.LastDamage.ToString("0.#");
            text.color = textColor;
            text.alpha = 1f;

            Vector3 start = transform.position + new Vector3(Random.Range(-randomX, randomX), 0f, 0f);
            text.transform.position = start;

            Tween.Custom(text, 0f, 1f, duration, (t, v) =>
            {
                t.transform.position = start + Vector3.up * (rise * v);
                t.alpha = 1f - v * v;
            }, Ease.OutQuad, useUnscaledTime: true).OnComplete(() => _pool.Return(text));
        }

        public override void FinishFeedback()
        {
        }

        private bool EnsurePool()
        {
            if (_pool != null && _poolCanvas != null) return true;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            _poolCanvas = canvas.rootCanvas;

            _pool = new PoolManager<TextMeshProUGUI>();
            _pool.SetPool(textPrefab != null ? textPrefab : CreateTemplate(), 5, _poolCanvas.transform);
            return true;
        }

        private TextMeshProUGUI CreateTemplate()
        {
            var go = new GameObject("DamageText", typeof(RectTransform));
            go.SetActive(false);
            go.transform.SetParent(_poolCanvas.transform, false);

            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(200f, 60f);
            return text;
        }
    }
}
