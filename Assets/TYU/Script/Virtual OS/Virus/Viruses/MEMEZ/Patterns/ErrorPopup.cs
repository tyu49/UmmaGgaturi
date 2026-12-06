using System;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    // 패턴 1 오류창: 고정, 피해 없음, X로 제거, 방치 시 위험도 증가 (창마다 따로)
    public class ErrorPopup : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;

        [Header("Shake")]
        [SerializeField] private float shakeTime = 0.25f;
        [SerializeField] private Vector2 shakeStrength = new(6f, 6f);
        [SerializeField] private float shakeFrequency = 30f;
        [SerializeField] private float shakeRotation = 2f;

        private MemezPatternRunner _runner;
        private Action<ErrorPopup> _despawn;
        private float _shownTime;
        private int _dangerCount;
        private bool _shown;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (confirmButton != null) confirmButton.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (confirmButton != null) confirmButton.onClick.RemoveListener(Close);
        }

        public void Show(MemezPatternRunner runner, Vector2 pos, Action<ErrorPopup> despawn)
        {
            _runner = runner;
            _despawn = despawn;
            _shownTime = Time.time;
            _dangerCount = 0;
            _shown = true;

            var settings = runner.Settings;
            if (titleText != null) titleText.text = settings.ErrorTitle;
            if (messageText != null) messageText.text = settings.ErrorMessage;

            transform.SetAsLastSibling();
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            KeepOnScreen();

            if (EffectManager.instance != null)
                EffectManager.instance.PlayUIShake((RectTransform)transform, shakeTime, shakeStrength, shakeFrequency, shakeRotation, false);
            SoundManager.Play(SoundType.Error);
        }

        private void Update()
        {
            if (!_shown || _runner == null) return;

            var settings = _runner.Settings;
            if (_dangerCount >= settings.ErrorDangerMaxTimes) return;
            if (Time.time < _shownTime + settings.ErrorDangerInterval * (_dangerCount + 1)) return;

            _dangerCount++;
            _runner.AddDanger(settings.ErrorDangerAmount);
        }

        public void Close()
        {
            if (!_shown) return;
            _shown = false;
            if (EffectManager.instance != null) EffectManager.instance.StopUIShake((RectTransform)transform);
            _despawn?.Invoke(this);
        }

        private void KeepOnScreen()
        {
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            Vector2 shift = Vector2.zero;
            if (corners[0].x < 0f) shift.x = -corners[0].x;
            else if (corners[2].x > Screen.width) shift.x = Screen.width - corners[2].x;
            if (corners[0].y < 0f) shift.y = -corners[0].y;
            else if (corners[2].y > Screen.height) shift.y = Screen.height - corners[2].y;
            transform.position += (Vector3)shift;
        }
    }
}
