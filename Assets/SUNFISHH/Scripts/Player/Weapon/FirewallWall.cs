using System;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Status;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class FirewallWall : MonoBehaviour
    {
        [SerializeField] private float _tickInterval = 0.5f;
        [SerializeField] private float _burnDuration = 2f;
        [SerializeField] private float _fadeTime = 1f;

        [Header("UI")]
        [SerializeField] private Image _image;
        [SerializeField] private TextMeshProUGUI _timeText;
        [SerializeField] private float _textOffset = 18f;

        private Vector2 _a;
        private Vector2 _b;
        private float _thickness;
        private float _endTime;
        private float _nextTickTime;
        private float _tickDamage;
        private float _burnDamage;
        private LayerMask _whatIsEnemy;
        private Color _baseColor;
        private bool _isDead;
        private Action<FirewallWall> _despawnHandler;

        public bool IsAlive => !_isDead && Time.time < _endTime;

        private void Awake()
        {
            if (_image == null) _image = GetComponent<Image>();
            if (_image != null) _baseColor = _image.color;
        }

        public void SetDespawnHandler(Action<FirewallWall> handler) => _despawnHandler = handler;

        public void Init(Vector2 a, Vector2 b, float thickness, float duration, float tickDamage, float burnDamage, LayerMask whatIsEnemy)
        {
            _a = a;
            _b = b;
            _thickness = thickness;
            _endTime = Time.time + duration;
            _nextTickTime = Time.time;
            _tickDamage = tickDamage;
            _burnDamage = burnDamage;
            _whatIsEnemy = whatIsEnemy;
            _isDead = false;

            AbstractWeapon.SetLine((RectTransform)transform, a, b, thickness);
            UpdateVisual();
        }
        
        private void LateUpdate()
        {
            if (_isDead) return;
            if (!IsAlive)
            {
                Despawn();
                return;
            }

            bool isTick = Time.time >= _nextTickTime;
            if (isTick) _nextTickTime = Time.time + _tickInterval;

            BlockEnemies(isTick);
            BlockProjectiles();
            UpdateVisual();
        }

        private void BlockEnemies(bool isTick)
        {
            Vector2 diff = _b - _a;
            Vector2 center = (_a + _b) * 0.5f;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            var size = new Vector2(diff.magnitude + _thickness * 4f, _thickness * 4f);

            foreach (var col in Physics2D.OverlapBoxAll(center, size, angle, _whatIsEnemy))
            {
                if (!col.TryGetComponent(out AbstractEnemy enemy) || enemy.IsDead) continue;

                Vector2 pos = enemy.transform.position;
                Vector2 closest = ClosestPoint(pos);
                Vector2 away = pos - closest;
                float blockDist = _thickness * 0.5f + col.bounds.extents.x;
                float dist = away.magnitude;
                if (dist >= blockDist) continue;

                Vector2 normal = dist > 0.001f ? away / dist : new Vector2(-diff.y, diff.x).normalized;
                enemy.SetPosition(enemy.ClampInRange(closest + normal * blockDist));

                if (!isTick) continue;
                AbstractWeapon.DealDamage(enemy, _tickDamage, closest, VaccineType.Firewall, false);
                if (!enemy.IsDead) enemy.Status.Apply(StatusType.Burn, _burnDuration, _burnDamage);
            }
        }

        private void BlockProjectiles()
        {
            for (int i = Projectile.Actives.Count - 1; i >= 0; --i)
            {
                var p = Projectile.Actives[i];
                if (!p.FromEnemy) continue;

                Vector2 pos = p.transform.position;
                if ((pos - ClosestPoint(pos)).sqrMagnitude <= Mathf.Pow(_thickness * 0.5f + p.Radius, 2f))
                {
                    p.Despawn();
                    SoundManager.Play(SoundType.WeaponFirewallBlock);
                }
            }
        }
        
        private void UpdateVisual()
        {
            float remain = Mathf.Max(0f, _endTime - Time.time);

            if (_image != null)
            {
                Color c = _baseColor;
                c.a *= Mathf.Clamp01(remain / _fadeTime);
                _image.color = c;
            }

            if (_timeText != null)
            {
                _timeText.text = remain.ToString("0.0");
                _timeText.transform.SetPositionAndRotation((_a + _b) * 0.5f + Vector2.up * _textOffset, Quaternion.identity);
            }
        }

        private Vector2 ClosestPoint(Vector2 p)
        {
            Vector2 ab = _b - _a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - _a, ab) / ab.sqrMagnitude) : 0f;
            return _a + ab * t;
        }

        public void Despawn()
        {
            if (_isDead) return;
            _isDead = true;

            if (_despawnHandler != null) _despawnHandler.Invoke(this);
            else Destroy(gameObject);
        }
    }
}
