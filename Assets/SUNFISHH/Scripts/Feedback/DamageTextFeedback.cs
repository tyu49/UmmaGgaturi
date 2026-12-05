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
        [SerializeField] private string prefix; // 회복 텍스트면 "+"

        [Header("Critical")]
        [SerializeField] private string critPrefix = "치명타! !";
        [SerializeField] private Color critColor = new(0.98f, 0.8f, 0.08f, 1f);
        [SerializeField] private float critScale = 1.6f;
        
        private static readonly Dictionary<TextMeshProUGUI, PoolManager<TextMeshProUGUI>> _pools = new();
        private static Transform _container;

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
            bool crit = _feedbackPlayer.IsCritical;
            string damage = prefix + _feedbackPlayer.LastDamage.ToString("0.#");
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
            
            if (_container == null)
            {
                _pools.Clear();
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return false;
                _container = PoolContainer.Get(canvas.transform, "DamageText");
                if (!_container.TryGetComponent(out Canvas sorting)) sorting = _container.gameObject.AddComponent<Canvas>();
                sorting.overrideSorting = true;
                sorting.sortingOrder = 100;
            }

            if (_pool != null && _pools.ContainsValue(_pool)) return true;

            if (!_pools.TryGetValue(textPrefab, out _pool))
            {
                _pool = new PoolManager<TextMeshProUGUI>();
                _pool.SetPool(textPrefab, 2, _container);
                _pools.Add(textPrefab, _pool);
            }

            _color = textPrefab.color;
            _color.a = 1f;
            return true;
        }
    }
}
