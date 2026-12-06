using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    [RequireComponent(typeof(PlayerAgent))]
    public class DashAfterImageFx : MonoBehaviour
    {
        [SerializeField] private Image source;
        [SerializeField] private float interval = 0.03f;
        [SerializeField] private float lifetime = 0.2f;
        [SerializeField] private Color color = new(0.4f, 1f, 0.7f, 1f);
        [SerializeField, Range(0f, 1f)] private float alpha = 0.5f;

        private PlayerAgent _player;
        private SpriteRenderer _proxy;
        private bool _on;

        private void Awake()
        {
            _player = GetComponent<PlayerAgent>();
            if (source == null) source = GetComponentInChildren<Image>(true);
        }

        private void LateUpdate()
        {
            bool dashing = _player.IsDashing;
            if (dashing) SyncProxy();
            if (dashing == _on) return;

            var effects = EffectManager.instance;
            if (effects == null || _proxy == null) return;

            _on = dashing;
            if (_on) effects.StartAfterImage(_proxy, interval, lifetime, color, alpha);
            else effects.StopAfterImage(_proxy);
        }

        private void SyncProxy()
        {
            if (source == null || source.sprite == null || !UIEffectCamera.CanPlay) return;
            if (_proxy == null)
            {
                _proxy = new GameObject("PlayerAfterImageProxy").AddComponent<SpriteRenderer>();
                _proxy.transform.SetParent(UIEffectCamera.Instance.StageRoot, false);
                _proxy.color = Color.clear;
            }

            var rt = source.rectTransform;
            Rect r = rt.rect;
            Vector3 lossy = rt.lossyScale;
            Vector2 sizePx = new(r.width * Mathf.Abs(lossy.x), r.height * Mathf.Abs(lossy.y));
            Vector2 spriteSize = source.sprite.bounds.size;

            _proxy.sprite = source.sprite;
            _proxy.flipX = lossy.x < 0f;
            _proxy.transform.SetPositionAndRotation(UIEffectCamera.ToFx(rt.TransformPoint(r.center)), rt.rotation);
            if (spriteSize.x > 0f && spriteSize.y > 0f)
                _proxy.transform.localScale = new Vector3(sizePx.x / spriteSize.x, sizePx.y / spriteSize.y, 1f) / UIEffectCamera.PixelsPerUnit;
        }

        private void OnDisable()
        {
            if (_on && EffectManager.instance != null) EffectManager.instance.StopAfterImage(_proxy);
            _on = false;
        }

        private void OnDestroy()
        {
            if (_proxy != null) Destroy(_proxy.gameObject);
        }
    }
}
