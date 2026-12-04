using System.Collections;
using SUNFISHH.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class BlinkFeedback : AbstractFeedback
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private Material blinkMaterial;
        [SerializeField] private float blinkDuration = 0.08f;
        [SerializeField, Range(0f, 1f)] private float blinkValue = 1f;
        [SerializeField] private float colorBlinkDuration = 0.3f;

        private readonly int BLINK_HASH = Shader.PropertyToID("_BlinkValue");
        private readonly int COLOR_HASH = Shader.PropertyToID("_BlinkColor");
        private Color _hitColor;
        private Material _material;
        private WaitForSecondsRealtime _waitForSeconds;
        private Coroutine _blinkCoroutine;

        private void Awake()
        {
            if (targetImage == null) targetImage = FindAgentImage(transform);
            _waitForSeconds = new WaitForSecondsRealtime(blinkDuration);

            if (targetImage == null || blinkMaterial == null)
            {
                Debug.LogWarning($"[{name}] BlinkFeedback: Image 또는 Blink Material이 비어있음");
                return;
            }
            
            _material = new Material(blinkMaterial);
            _hitColor = _material.GetColor(COLOR_HASH);
            targetImage.material = _material;
            SetBlink(0f);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        public override void CreateFeedback()
        {
            if (_material == null || !isActiveAndEnabled) return;
            FinishFeedback();
            _blinkCoroutine = StartCoroutine(BlinkCoroutine());
        }

        public void Blink(Color color)
        {
            if (_material == null || !isActiveAndEnabled) return;
            FinishFeedback();
            _material.SetColor(COLOR_HASH, color);
            _blinkCoroutine = StartCoroutine(ColorBlinkCoroutine());
        }

        private IEnumerator ColorBlinkCoroutine()
        {
            for (float t = 0f; t < colorBlinkDuration; t += Time.unscaledDeltaTime)
            {
                SetBlink(blinkValue * (1f - t / colorBlinkDuration));
                yield return null;
            }
            FinishFeedback();
        }

        private IEnumerator BlinkCoroutine()
        {
            SetBlink(blinkValue);
            yield return _waitForSeconds;
            SetBlink(0f);
            _blinkCoroutine = null;
        }

        public override void FinishFeedback()
        {
            if (_blinkCoroutine != null)
            {
                StopCoroutine(_blinkCoroutine);
                _blinkCoroutine = null;
            }
            if (_material != null) _material.SetColor(COLOR_HASH, _hitColor);
            SetBlink(0f);
        }

        private void SetBlink(float value)
        {
            if (_material == null) return;
            _material.SetFloat(BLINK_HASH, value);
            targetImage.SetMaterialDirty();
        }

        public static Image FindAgentImage(Transform from)
        {
            var agent = from.GetComponentInParent<AbstractAgent>();
            var agentRenderer = agent != null ? agent.GetComponentInChildren<AgentRenderer>() : null;
            return agentRenderer != null ? agentRenderer.GetComponent<Image>() : null;
        }
    }
}
