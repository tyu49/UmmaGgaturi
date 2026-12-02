using System.Collections.Generic;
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

        [Header("Critical")]
        [SerializeField] private string critPrefix = "치명타! ";
        [SerializeField] private Color critColor = new(0.98f, 0.8f, 0.08f, 1f);
        [SerializeField] private float critScale = 1.6f;

        // 같은 프리팹을 쓰는 개체끼리 풀 공유
        private static readonly Dictionary<TextMeshProUGUI, PoolManager<TextMeshProUGUI>> _pools = new();
        private static Canvas _poolCanvas;

        private PoolManager<TextMeshProUGUI> _pool;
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
            var pool = _pool;
            text.transform.SetAsLastSibling();
            text.transform.parent.parent.SetAsLastSibling(); // Poolobj를 창들 위로
            bool crit = _feedbackPlayer.IsCritical;
            string damage = _feedbackPlayer.LastDamage.ToString("0.#");
            text.text = crit ? critPrefix + damage : damage;
            text.color = crit ? critColor : _color;
            text.transform.localScale = Vector3.one * (crit ? critScale : 1f);

            Vector3 start = transform.position + new Vector3(Random.Range(-randomX, randomX), 0f, 0f);
            text.transform.position = start;

            Tween.Custom(text, 0f, 1f, duration, (t, v) =>
            {
                t.transform.position = start + Vector3.up * (rise * v);
                t.alpha = 1f - v * v;
            }, Ease.OutQuad, useUnscaledTime: true).OnComplete(() => pool.Return(text));
        }

        public override void FinishFeedback()
        {
        }

        private bool EnsurePool()
        {
            if (textPrefab == null)
            {
                Debug.LogWarning($"[{name}] DamageTextFeedback: textPrefab이 비어있음");
                return false;
            }

            // 씬이 바뀌어 캔버스가 사라지면 풀 초기화
            if (_poolCanvas == null)
            {
                _pools.Clear();
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return false;
                _poolCanvas = canvas.rootCanvas;
            }

            if (_pool != null && _pools.ContainsValue(_pool)) return true;

            if (!_pools.TryGetValue(textPrefab, out _pool))
            {
                _pool = new PoolManager<TextMeshProUGUI>();
                _pool.SetPool(textPrefab, 2, PoolContainer.Get(_poolCanvas.transform, "DamageText"));
                _pools.Add(textPrefab, _pool);
            }

            _color = textPrefab.color;
            _color.a = 1f;
            return true;
        }
    }
}
