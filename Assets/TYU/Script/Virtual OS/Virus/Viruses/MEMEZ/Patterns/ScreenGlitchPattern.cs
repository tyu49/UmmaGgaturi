using System.Collections;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Sound;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    // 패턴 4 화면 오류: 색반전 → 복구 반복. 피해 없음, 조작·판정 그대로
    public class ScreenGlitchPattern : AbstractMemezPattern
    {
        [SerializeField] private RectTransform shakeTarget; // 비어있으면 전투 창들의 부모
        [SerializeField] private float shakeFrequency = 25f;
        [SerializeField] private float shakeRotation = 1f;
        [SerializeField] private bool once = true; // 전투당 한 번만

        private bool _busy;
        private bool _used;

        public override float Cooldown => Settings.GlitchCooldown;

        public override void Init(MemezPatternRunner runner)
        {
            base.Init(runner);
            _used = false;
            if (shakeTarget == null && runner.Ranges.Count > 0)
            {
                var window = runner.Ranges[0].transform.parent;
                if (window != null && window.parent is RectTransform parent) shakeTarget = parent;
            }
        }

        public override bool CanUse() => base.CanUse() && !_busy && !(once && _used) && EffectManager.instance != null;

        protected override void Execute()
        {
            _used = true;
            StartCoroutine(GlitchRoutine());
        }

        private IEnumerator GlitchRoutine()
        {
            _busy = true;
            var fx = EffectManager.instance;
            float time = Settings.GlitchInvertTime;
            Vector2 strength = Vector2.one * Settings.GlitchShakeStrength;

            for (int i = 0; i < Settings.GlitchCount; ++i)
            {
                fx.PlayScreenInvert(0f, time, 0f, 1f, false);
                SoundManager.Play(SoundType.MemezGlitch);
                if (shakeTarget != null) fx.PlayUIShake(shakeTarget, time, strength, shakeFrequency, shakeRotation, false);
                yield return new WaitForSeconds(time * 2f); // 반전 + 복구
            }
            _busy = false;
        }

        public override void Stop()
        {
            base.Stop();
            _busy = false;
            if (EffectManager.instance == null) return;
            EffectManager.instance.ResetScreenInvert();
            if (shakeTarget != null) EffectManager.instance.StopUIShake(shakeTarget);
        }
    }
}
