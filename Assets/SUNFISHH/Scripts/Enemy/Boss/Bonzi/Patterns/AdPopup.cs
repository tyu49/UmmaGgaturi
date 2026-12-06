using System;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class AdPopup : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;

        private BonziPatternRunner _runner;
        private Action<AdPopup> _despawn;
        private float _shownTime;
        private int _dangerCount;
        private bool _shown;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        }

        public void Show(BonziPatternRunner runner, Vector2 pos, Action<AdPopup> despawn)
        {
            _runner = runner;
            _despawn = despawn;
            _shownTime = Time.time;
            _dangerCount = 0;
            _shown = true;

            var settings = runner.Settings;
            if (titleText != null) titleText.text = settings.AdTitle;
            if (messageText != null) messageText.text = settings.AdMessage;

            transform.SetAsLastSibling();
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            KeepOnScreen();
            SoundManager.Play(SoundType.Error);
        }

        private void Update()
        {
            if (!_shown || _runner == null) return;

            var settings = _runner.Settings;
            if (settings.AdDangerMaxTimes > 0 && _dangerCount >= settings.AdDangerMaxTimes) return;
            if (Time.time < _shownTime + settings.AdDangerInterval * (_dangerCount + 1)) return;

            _dangerCount++;
            _runner.AddDanger(settings.AdDangerAmount);
        }

        public void Close()
        {
            if (!_shown) return;
            _shown = false;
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
