using PrimeTween;
using SUNFISHH.Scripts.System;
using TMPro;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class DamageTextFeedback : AbstractFeedback
    {
        [SerializeField] private TextMeshProUGUI textPrefab;
        [SerializeField] private float rise = 60f;
        [SerializeField] private float duration = 0.6f;
        [SerializeField] private float randomX = 20f;

        private PoolManager<TextMeshProUGUI> _pool;
        private Canvas _poolCanvas;
        private Color _color;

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
            text.color = _color;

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

            if (textPrefab == null)
            {
                Debug.LogWarning($"[{name}] DamageTextFeedback: textPrefab이 비어있음");
                return false;
            }

            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            _poolCanvas = canvas.rootCanvas;

            _color = textPrefab.color;
            _color.a = 1f;

            _pool = new PoolManager<TextMeshProUGUI>();
            _pool.SetPool(textPrefab, 2, _poolCanvas.transform);
            return true;
        }
    }
}
