using PrimeTween;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Upgrade;
using TMPro;
using TYU.Script;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.UI
{
    public class UpgradeNotice : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subText;
        [SerializeField] private Image scanLine;

        [Header("Text")]
        [SerializeField] private string patchFormat = "패치 설치 완료: {0}";
        [SerializeField] private string valueFormat = "{0}(으)로 강화됨";
        [SerializeField] private string authFormat = "정의 v1.{0} 인증됨";
        [SerializeField] private Color levelColor = new(0f, 0.94f, 1f, 1f);
        [SerializeField] private Color signatureColor = new(1f, 0.85f, 0.2f, 1f);

        [Header("Time")]
        [SerializeField] private float noticeDuration = 3.5f;
        [SerializeField] private float fadeDuration = 0.25f;
        [SerializeField] private float scanDuration = 0.7f;
        [SerializeField] private float scanThickness = 6f;

        private PlayerAgent _player;
        private Tween _notice;
        private Tween _scan;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
            if (scanLine != null) scanLine.gameObject.SetActive(false);
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerAgent>();
            var manager = FindAnyObjectByType<UpgradeManager>();
            if (manager != null && manager.Settings != null) noticeDuration = manager.Settings.NoticeDuration;
        }

        private void OnEnable()
        {
            EventBus<UpgradeAppliedEvent>.Subscribe(HandleUpgrade);
            EventBus<SignatureAnalyzedEvent>.Subscribe(HandleSignature);
            EventBus<LevelUpEvent>.Subscribe(HandleLevelUp);
        }

        private void OnDisable()
        {
            EventBus<UpgradeAppliedEvent>.Unsubscribe(HandleUpgrade);
            EventBus<SignatureAnalyzedEvent>.Unsubscribe(HandleSignature);
            EventBus<LevelUpEvent>.Unsubscribe(HandleLevelUp);
            if (_notice.isAlive) _notice.Stop();
            if (_scan.isAlive) _scan.Stop();
        }

        private void HandleUpgrade(UpgradeAppliedEvent e) =>
            Show(string.Format(patchFormat, e.Data.DisplayName), string.Format(valueFormat, e.ValueText), e.Data.Color);

        private void HandleSignature(SignatureAnalyzedEvent e) => Show(e.Message, string.Empty, signatureColor);

        private void HandleLevelUp(LevelUpEvent e)
        {
            Show(string.Format(authFormat, e.Level), string.Empty, levelColor);
            PlayScan();
        }

        public void Show(string title, string sub, Color color)
        {
            if (group == null) return;
            if (_notice.isAlive) _notice.Stop();

            if (titleText != null)
            {
                titleText.SetText(title);
                titleText.color = color;
            }
            if (subText != null) subText.SetText(sub);

            float total = fadeDuration * 2f + noticeDuration;
            float fade = fadeDuration;
            _notice = Tween.Custom(group, 0f, total, total, (g, t) =>
            {
                g.alpha = fade <= 0f ? 1f : Mathf.Clamp01(Mathf.Min(t, total - t) / fade);
            }, Ease.Linear, useUnscaledTime: true);
        }
        
        public void SetSub(string sub)
        {
            if (subText != null) subText.SetText(sub);
        }

        private void PlayScan()
        {
            if (scanLine == null || _player == null || _player.CurRange == null) return;
            if (_scan.isAlive) _scan.Stop();

            Rect rect = AbstractAgent.GetWorldRect(_player.CurRange);
            var rt = scanLine.rectTransform;
            scanLine.gameObject.SetActive(true);
            rt.SetAsLastSibling();
            AbstractWeapon.SetWorldSize(rt, new Vector2(rect.width, scanThickness));

            _scan = Tween.Custom(rt, 0f, 1f, scanDuration, (r, v) =>
            {
                r.position = new Vector3(rect.center.x, Mathf.Lerp(rect.yMax, rect.yMin, v), r.position.z);
            }, Ease.InOutSine, useUnscaledTime: true).OnComplete(scanLine, s => s.gameObject.SetActive(false));
        }
    }
}
