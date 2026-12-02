using PrimeTween;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class ShakeFeedback : AbstractFeedback
    {
        [SerializeField] private Transform shakeTarget;
        [SerializeField] private float strength = 12f;
        [SerializeField] private float duration = 0.2f;

        private Tween _shakeTween;

        private void Awake()
        {
            if (shakeTarget != null) return;
            var window = GetComponentInParent<AbstractWindow>();
            if (window != null) shakeTarget = window.transform;
        }

        public override void CreateFeedback()
        {
            if (shakeTarget == null) return;
            FinishFeedback();
            _shakeTween = Tween.ShakeLocalPosition(shakeTarget,
                new ShakeSettings(new Vector3(strength, strength, 0f), duration, useUnscaledTime: true));
        }

        public override void FinishFeedback()
        {
            if (_shakeTween.isAlive) _shakeTween.Complete();
        }
    }
}
