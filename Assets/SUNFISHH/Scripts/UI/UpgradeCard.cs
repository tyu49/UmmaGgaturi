using System;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.Upgrade;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.UI
{
    public class UpgradeCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image border;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI keyText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private TextMeshProUGUI valueText;
        [SerializeField] private Image dotTemplate;
        [SerializeField] private Color emptyDotColor = new(1f, 1f, 1f, 0.2f);
        [SerializeField] private float popDuration = 0.25f;

        private readonly List<Image> _dots = new();
        private Action<int> _onClick;
        private int _index;
        private Tween _tween;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (group == null) group = GetComponent<CanvasGroup>();
            if (button != null) button.onClick.AddListener(() => _onClick?.Invoke(_index));
            if (dotTemplate != null) dotTemplate.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (_tween.isAlive) _tween.Stop();
        }

        public void Bind(UpgradeDataSO data, int index, int rank, string cur, string next, Action<int> onClick)
        {
            _index = index;
            _onClick = onClick;

            if (border != null) border.color = data.Color;
            if (icon != null)
            {
                icon.sprite = data.Icon;
                icon.enabled = data.Icon != null;
            }
            if (keyText != null) keyText.SetText((index + 1).ToString());
            if (titleText != null)
            {
                titleText.SetText(data.DisplayName);
                titleText.color = data.Color;
            }
            if (descText != null) descText.SetText(data.Description);
            if (valueText != null) valueText.SetText($"{cur} → {next}");
            SetDots(data.IsUnlimited ? 0 : data.MaxRank, rank, data.Color);
        }

        private void SetDots(int count, int filled, Color color)
        {
            if (dotTemplate == null) return;

            while (_dots.Count < count)
                _dots.Add(Instantiate(dotTemplate, dotTemplate.transform.parent));

            for (int i = 0; i < _dots.Count; i++)
            {
                _dots[i].gameObject.SetActive(i < count);
                _dots[i].color = i < filled ? color : emptyDotColor;
            }
        }

        public void PlayIn(float delay)
        {
            if (_tween.isAlive) _tween.Stop();
            transform.localScale = Vector3.one * 0.85f;
            if (group != null) group.alpha = 0f;

            _tween = Tween.Custom(this, 0f, 1f, popDuration, (c, v) =>
            {
                c.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, v);
                if (c.group != null) c.group.alpha = Mathf.Clamp01(v);
            }, Ease.OutBack, startDelay: delay, useUnscaledTime: true);
        }
    }
}
