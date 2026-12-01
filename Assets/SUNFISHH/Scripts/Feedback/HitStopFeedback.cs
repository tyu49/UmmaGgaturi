using System.Collections;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class HitStopFeedback : AbstractFeedback
    {
        [SerializeField] private float stopDuration = 0.07f;

        private WaitForSecondsRealtime _waitForSeconds;
        private Coroutine _stopCoroutine;

        private void Awake()
        {
            _waitForSeconds = new WaitForSecondsRealtime(stopDuration);
        }

        public override void CreateFeedback()
        {
            if (!isActiveAndEnabled || TimeController.IsPaused) return;
            FinishFeedback();
            _stopCoroutine = StartCoroutine(HitStopCoroutine());
        }

        private IEnumerator HitStopCoroutine()
        {
            TimeController.PushHitStop();
            yield return _waitForSeconds;
            TimeController.PopHitStop();
            _stopCoroutine = null;
        }

        public override void FinishFeedback()
        {
            if (_stopCoroutine == null) return;
            StopCoroutine(_stopCoroutine);
            _stopCoroutine = null;
            TimeController.PopHitStop();
        }
    }
}
