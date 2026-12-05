using System;
using UnityEngine;

namespace SUNFISHH.Scripts.Player
{
    public class StabilityModule : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _maxStability = 100;
        [SerializeField] private float _invincibleTime = 1f;

        public int MaxStability => _maxStability;
        public int BaseMaxStability { get; private set; }
        public int CurStability { get; private set; }
        public float InvincibleTime => _invincibleTime;
        public bool IsDead => CurStability <= 0;
        public bool IsInvincible => Time.time < _invincibleUntil;

        public event Action<int, int> OnStabilityChanged;
        public event Action OnDead;
        public event Action<int> OnHealed;

        private float _invincibleUntil;

        private void Awake()
        {
            BaseMaxStability = _maxStability;
            ResetStability();
        }

        public void ResetStability()
        {
            CurStability = _maxStability;
            _invincibleUntil = 0f;
            OnStabilityChanged?.Invoke(CurStability, _maxStability);
        }

        public void SetInvincible(float duration)
        {
            _invincibleUntil = Mathf.Max(_invincibleUntil, Time.time + duration);
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0 || CurStability >= _maxStability) return;

            int before = CurStability;
            CurStability = Mathf.Min(_maxStability, CurStability + amount);
            OnStabilityChanged?.Invoke(CurStability, _maxStability);
            OnHealed?.Invoke(CurStability - before);
        }

        public void SetMaxStability(int max, bool keepRatio = false)
        {
            max = Mathf.Max(1, max);
            float ratio = (float)CurStability / _maxStability;
            _maxStability = max;
            CurStability = keepRatio ? Mathf.Clamp(Mathf.RoundToInt(ratio * max), 0, max) : Mathf.Min(CurStability, max);
            OnStabilityChanged?.Invoke(CurStability, _maxStability);
        }

        public bool TakeDamage(int damage)
        {
            if (IsDead || IsInvincible || damage <= 0) return false;

            CurStability = Mathf.Max(0, CurStability - damage);
            _invincibleUntil = Time.time + _invincibleTime;
            OnStabilityChanged?.Invoke(CurStability, _maxStability);

            if (IsDead) OnDead?.Invoke();
            return true;
        }
    }
}
