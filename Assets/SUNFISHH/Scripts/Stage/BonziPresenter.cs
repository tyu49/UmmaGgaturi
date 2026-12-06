using PrimeTween;
using TYU.Script.Virtual_OS.Virus.BonjiBuddy;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    public sealed class BonziPresenter : MonoBehaviour
    {
        private const float SIZE_RATE = 1.5f;
        private const float HIDE_TIME = 0.45f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private GameObject _root;
        private bool _enlarged;

        public static BonziPresenter Attach()
        {
            var buddy = FindAnyObjectByType<BonziBuddy>(FindObjectsInactive.Include);
            if (buddy == null) return null;
            if (!buddy.TryGetComponent(out BonziPresenter presenter)) presenter = buddy.gameObject.AddComponent<BonziPresenter>();
            presenter.Enlarge();
            return presenter;
        }

        private void Enlarge()
        {
            if (_enlarged) return;
            _enlarged = true;

            _rect = (RectTransform)transform;
            var sequence = FindAnyObjectByType<BonziBuddySequence>(FindObjectsInactive.Include);
            _root = sequence != null && sequence.transform.parent != null ? sequence.transform.parent.gameObject : null;

            float rise = _rect.sizeDelta.y * (SIZE_RATE - 1f);
            _rect.sizeDelta *= SIZE_RATE;
            foreach (RectTransform child in _rect)
                child.anchoredPosition += new Vector2(0f, rise);
        }

        public void Hide()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_group == null && !TryGetComponent(out _group)) _group = gameObject.AddComponent<CanvasGroup>();

            Tween.StopAll(_rect);
            Tween.Alpha(_group, 0f, HIDE_TIME, Ease.InQuad, useUnscaledTime: true);
            Tween.Scale(_rect, 0f, HIDE_TIME, Ease.InBack, useUnscaledTime: true).OnComplete(Restore);
        }

        private void Restore()
        {
            (_root != null ? _root : gameObject).SetActive(false);
            _rect.localScale = Vector3.one;
            _group.alpha = 1f;
        }
    }
}
