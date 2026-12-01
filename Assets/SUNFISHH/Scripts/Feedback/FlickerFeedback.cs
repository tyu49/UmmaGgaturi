using System.Collections;
using SUNFISHH.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class FlickerFeedback : AbstractFeedback
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private float flickerDuration = 1f;
        [SerializeField] private float flickerInterval = 0.08f;
        [SerializeField, Range(0f, 1f)] private float flickerAlpha = 0.3f;

        private StabilityModule _stability;
        private WaitForSeconds _waitForSeconds;
        private Coroutine _flickerCoroutine;
        private float _baseAlpha = 1f;

        private void Awake()
        {
            if (targetImage == null) targetImage = BlinkFeedback.FindAgentImage(transform);
            if (targetImage != null) _baseAlpha = targetImage.color.a;

            _stability = GetComponentInParent<StabilityModule>();
            _waitForSeconds = new WaitForSeconds(flickerInterval);
        }

        public override void CreateFeedback()
        {
            if (targetImage == null || !isActiveAndEnabled) return;
            FinishFeedback();
            _flickerCoroutine = StartCoroutine(FlickerCoroutine());
        }

        private IEnumerator FlickerCoroutine()
        {
            float duration = _stability != null ? _stability.InvincibleTime : flickerDuration;
            float end = Time.time + duration;
            bool dim = false;

            while (Time.time < end)
            {
                dim = !dim;
                SetAlpha(dim ? _baseAlpha * flickerAlpha : _baseAlpha);
                yield return _waitForSeconds;
            }

            SetAlpha(_baseAlpha);
            _flickerCoroutine = null;
        }

        public override void FinishFeedback()
        {
            if (_flickerCoroutine != null)
            {
                StopCoroutine(_flickerCoroutine);
                _flickerCoroutine = null;
            }
            if (targetImage != null) SetAlpha(_baseAlpha);
        }

        private void SetAlpha(float a)
        {
            Color c = targetImage.color;
            c.a = a;
            targetImage.color = c;
        }
    }
}
