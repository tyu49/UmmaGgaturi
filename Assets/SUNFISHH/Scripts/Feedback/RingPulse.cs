using PrimeTween;
using SUNFISHH.Scripts.Player.Weapon;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class RingPulse : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private float duration = 0.4f;

        private Tween _tween;
        private float _baseAlpha = -1f;

        public void Play(float worldRadius)
        {
            if (image == null) image = GetComponent<Image>();
            if (image == null) return;
            if (_baseAlpha < 0f) _baseAlpha = image.color.a;

            if (_tween.isAlive) _tween.Stop();
            gameObject.SetActive(true);
            AbstractWeapon.SetWorldSize((RectTransform)transform, Vector2.one * (worldRadius * 2f));

            _tween = Tween.Custom(this, 0f, 1f, duration, (r, v) =>
            {
                r.transform.localScale = Vector3.one * v;
                Color c = r.image.color;
                c.a = r._baseAlpha * (1f - v);
                r.image.color = c;
            }, Ease.OutQuad).OnComplete(this, r => r.gameObject.SetActive(false));
        }
    }
}
