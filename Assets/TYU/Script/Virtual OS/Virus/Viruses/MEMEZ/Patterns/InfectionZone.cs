using System;
using System.Collections;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using PrimeTween;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    // 패턴 3 감염 영역: 원형 예고 → 활성(지속 피해, 이동은 막지 않음) → 서서히 사라짐
    public class InfectionZone : MonoBehaviour
    {
        [SerializeField] private RingPulse warningRing;
        [SerializeField] private float ringInterval = 0.35f;
        [SerializeField] private Image area; // 판정 범위 표시
        [SerializeField] private Color warnColor = new(0.8f, 0.3f, 1f, 0.12f);
        [SerializeField] private Color activeColor = new(0.6f, 0.1f, 0.9f, 0.3f);

        private MemezPatternRunner _runner;
        private EffectPlayer _fxPrefab;
        private EffectPlayer _fx;
        private Action<InfectionZone> _despawn;
        private Vector2 _center;
        private bool _alive;

        public void Begin(MemezPatternRunner runner, EffectPlayer fxPrefab, Vector2 center, Action<InfectionZone> despawn)
        {
            _runner = runner;
            _fxPrefab = fxPrefab;
            _center = center;
            _despawn = despawn;
            _alive = true;

            transform.position = new Vector3(center.x, center.y, transform.position.z);
            float radius = runner.Settings.ZoneRadius;
            if (area != null) AbstractWeapon.SetWorldSize(area.rectTransform, Vector2.one * (radius * 2f));
            StartCoroutine(Routine());
        }

        private IEnumerator Routine()
        {
            var settings = _runner.Settings;

            // 예고
            SetAreaColor(warnColor);
            for (float t = 0f; t < settings.ZoneWarnTime; t += ringInterval)
            {
                if (warningRing != null) warningRing.Play(settings.ZoneRadius);
                yield return new WaitForSeconds(Mathf.Min(ringInterval, settings.ZoneWarnTime - t));
            }

            // 활성
            SetAreaColor(activeColor);
            SoundManager.Play(SoundType.GlitchShort);
            _fx = UIEffectCamera.Play(_fxPrefab, _center, 0f, settings.ZoneFxScale, null, default, 0f, this);

            float activeStart = Time.time;
            float nextTick = Time.time;
            bool neglectAdded = false;
            while (Time.time < activeStart + settings.ZoneDuration)
            {
                if (Time.time >= nextTick)
                {
                    nextTick += settings.ZoneTickInterval;
                    TryDamage(settings);
                }

                if (!neglectAdded && Time.time >= activeStart + settings.ZoneNeglectTime)
                {
                    neglectAdded = true;
                    _runner.AddDanger(settings.ZoneNeglectDanger);
                }
                yield return null;
            }

            // 서서히 사라짐: 파티클 방출만 멈추면 EffectPlayer가 끝난 뒤 풀로 반환
            StopFxEmission();
            Color from = activeColor;
            for (float t = 0f; t < settings.ZoneFadeTime; t += Time.deltaTime)
            {
                Color c = from;
                c.a *= 1f - t / settings.ZoneFadeTime;
                SetAreaColor(c);
                yield return null;
            }

            End();
        }

        private void TryDamage(MemezPatternSettingsSO settings)
        {
            var player = _runner.Player;
            if (player == null || player.IsDead) return;
            float r = settings.ZoneRadius;
            if (((Vector2)player.transform.position - _center).sqrMagnitude > r * r) return;

            int damage = Mathf.Max(1, Mathf.RoundToInt(settings.ZoneDamage * _runner.DamageRate));
            player.TakeDamage(damage, _center);
        }

        private void StopFxEmission()
        {
            if (!FxTracker.IsOwnedBy(_fx, this)) return;
            foreach (var particle in _fx.GetComponentsInChildren<ParticleSystem>())
                particle.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            _fx = null;
        }

        private void SetAreaColor(Color c)
        {
            if (area != null) area.color = c;
        }

        // 즉시 제거
        public void End()
        {
            if (!_alive) return;
            _alive = false;
            StopAllCoroutines();
            if (warningRing != null)
            {
                Tween.StopAll(warningRing);
                warningRing.gameObject.SetActive(false);
            }
            FxTracker.Release(_fx, this);
            _fx = null;
            _despawn?.Invoke(this);
        }
    }
}
