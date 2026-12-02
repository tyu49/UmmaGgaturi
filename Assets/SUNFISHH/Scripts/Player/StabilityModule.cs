using System;
using UnityEngine;

namespace SUNFISHH.Scripts.Player
{
    // 플레이어 안정성(HP)
    public class StabilityModule : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _maxStability = 10;
        [SerializeField] private float _invincibleTime = 1f;

        public int MaxStability => _maxStability;
        public int CurStability { get; private set; }
        public float InvincibleTime => _invincibleTime;
        public bool IsDead => CurStability <= 0;
        public bool IsInvincible => Time.time < _invincibleUntil;

        public event Action<int, int> OnStabilityChanged;
        public event Action OnDead;

        private float _invincibleUntil;

        private void Awake()
        {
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
