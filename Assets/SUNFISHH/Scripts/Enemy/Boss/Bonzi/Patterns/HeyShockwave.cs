using System;
using System.Collections;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    // 패턴 3 말풍선: 보스 위치에서 커짐(착지 지점 예고) → 앞으로 날아감 → 원형 충격파
    public class HeyShockwave : MonoBehaviour
    {
        [SerializeField] private RectTransform bubble;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RingPulse warningRing;
        [SerializeField] private Image warnArea;
        [SerializeField] private Image wave;
        [SerializeField] private float ringInterval = 0.3f;

        private BonziPatternRunner _runner;
        private Action<HeyShockwave> _despawn;
        private Vector2 _from;
        private Vector2 _target;
        private float _waveAlpha = -1f;
        private bool _alive;

        public void Begin(BonziPatternRunner runner, Vector2 from, Vector2 target, Action<HeyShockwave> despawn)
        {
            _runner = runner;
            _from = from;
            _target = target;
            _despawn = despawn;
            _alive = true;

            var settings = runner.Settings;
            transform.SetAsLastSibling();
            transform.position = new Vector3(target.x, target.y, transform.position.z);

            Vector2 size = Vector2.one * (settings.HeyRadius * 2f);
            if (warnArea != null) AbstractWeapon.SetWorldSize(warnArea.rectTransform, size);
            if (wave != null)
            {
                if (_waveAlpha < 0f) _waveAlpha = wave.color.a;
                AbstractWeapon.SetWorldSize(wave.rectTransform, size);
            }
            if (label != null) label.text = settings.HeyText;

            StartCoroutine(Routine());
        }

        private IEnumerator Routine()
        {
            var settings = _runner.Settings;

            // 커짐 + 예고
            SetActive(warnArea, true);
            SetActive(wave, false);
            bubble.gameObject.SetActive(true);
            SetBubble(_from);
            float nextRing = 0f;
            for (float t = 0f; t < settings.HeyWarnTime; t += Time.deltaTime)
            {
                float g = settings.HeyGrowTime <= 0f ? 1f : Mathf.Clamp01(t / settings.HeyGrowTime);
                bubble.localScale = Vector3.one * (settings.HeyGrowScale * EaseOutBack(g));
                if (t >= nextRing && warningRing != null)
                {
                    warningRing.Play(settings.HeyRadius);
                    nextRing += ringInterval;
                }
                yield return null;
            }

            // 날아감
            for (float t = 0f; t < settings.HeyFlyTime; t += Time.deltaTime)
            {
                float k = t / settings.HeyFlyTime;
                SetBubble(Vector2.Lerp(_from, _target, k * k));
                bubble.localScale = Vector3.one * Mathf.Lerp(settings.HeyGrowScale, 1f, k);
                yield return null;
            }
            SetBubble(_target);
            SetActive(warnArea, false);

            // 충격파 (퍼지는 원에 닿으면 1회 피해)
            int damage = Mathf.Max(1, Mathf.RoundToInt(settings.HeyDamage * _runner.DamageRate));
            bool hit = false;
            SetActive(wave, true);
            for (float t = 0f; t < settings.HeyWaveTime; t += Time.deltaTime)
            {
                float k = t / settings.HeyWaveTime;
                wave.rectTransform.localScale = Vector3.one * k;
                SetAlpha(wave, _waveAlpha * (1f - k));
                bubble.localScale = Vector3.one * (1f - k);
                if (!hit) hit = TryHit(settings.HeyRadius * k, damage);
                yield return null;
            }
            if (!hit) TryHit(settings.HeyRadius, damage);

            End();
        }

        private bool TryHit(float radius, int damage)
        {
            var player = _runner.Player;
            if (player == null || player.IsDead) return false;
            if (((Vector2)player.transform.position - _target).sqrMagnitude > radius * radius) return false;

            player.TakeDamage(damage, _target);
            return true;
        }

        // 즉시 제거
        public void End()
        {
            if (!_alive) return;
            _alive = false;
            StopAllCoroutines();
            SetActive(warnArea, false);
            SetActive(wave, false);
            if (warningRing != null) warningRing.gameObject.SetActive(false);
            _despawn?.Invoke(this);
        }

        private void SetBubble(Vector2 pos)
        {
            bubble.position = new Vector3(pos.x, pos.y, transform.position.z);
        }

        private static void SetActive(Graphic graphic, bool value)
        {
            if (graphic != null) graphic.gameObject.SetActive(value);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color c = graphic.color;
            c.a = alpha;
            graphic.color = c;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
