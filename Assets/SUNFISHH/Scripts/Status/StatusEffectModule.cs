using System;
using System.Collections.Generic;
using UnityEngine;

namespace SUNFISHH.Scripts.Status
{
    // 기절, 화상, 이동 저하, 보호막 공통 처리
    public class StatusEffectModule : MonoBehaviour
    {
        private class StatusData
        {
            public float EndTime;
            public float Value;
            public float NextTickTime;
        }

        [SerializeField] private float _burnTickInterval = 0.5f;

        private readonly Dictionary<StatusType, StatusData> _statuses = new();
        private readonly List<StatusType> _expired = new();

        public event Action<StatusType> OnApplied;
        public event Action<StatusType> OnRemoved;
        public event Action<float> OnBurnTick;

        public bool IsStunned => Has(StatusType.Stun);
        public float ShieldAmount => Has(StatusType.Shield) ? _statuses[StatusType.Shield].Value : 0f;

        // 이동 저하 value = 감소 비율 (0.5 = 50% 감속)
        public float SpeedMultiplier => Has(StatusType.Slow) ? 1f - Mathf.Clamp01(_statuses[StatusType.Slow].Value) : 1f;

        public bool Has(StatusType type) => _statuses.ContainsKey(type);

        // Burn: 틱당 데미지, Slow: 감소 비율, Shield: 흡수량, Stun: 미사용
        public void Apply(StatusType type, float duration, float value = 0f)
        {
            if (duration <= 0f) return;
            float endTime = Time.time + duration;

            if (_statuses.TryGetValue(type, out var data))
            {
                data.EndTime = Mathf.Max(data.EndTime, endTime);
                data.Value = type == StatusType.Shield ? data.Value + value : Mathf.Max(data.Value, value);
            }
            else
            {
                _statuses[type] = new StatusData
                {
                    EndTime = endTime,
                    Value = value,
                    NextTickTime = Time.time + _burnTickInterval
                };
            }

            OnApplied?.Invoke(type);
        }

        public void Remove(StatusType type)
        {
            if (_statuses.Remove(type)) OnRemoved?.Invoke(type);
        }

        public void Clear()
        {
            _expired.Clear();
            _expired.AddRange(_statuses.Keys);
            foreach (var type in _expired) Remove(type);
        }

        // 보호막이 먼저 데미지를 흡수하고 남은 데미지 반환
        public float AbsorbDamage(float damage)
        {
            if (damage <= 0f || !_statuses.TryGetValue(StatusType.Shield, out var shield)) return damage;

            float absorbed = Mathf.Min(shield.Value, damage);
            shield.Value -= absorbed;
            if (shield.Value <= 0f) Remove(StatusType.Shield);
            return damage - absorbed;
        }

        private void Update()
        {
            if (_statuses.Count == 0) return;

            float burnDamage = 0f;
            _expired.Clear();
            foreach (var pair in _statuses)
            {
                var data = pair.Value;
                if (pair.Key == StatusType.Burn && Time.time >= data.NextTickTime)
                {
                    data.NextTickTime += _burnTickInterval;
                    burnDamage = data.Value;
                }

                if (Time.time >= data.EndTime) _expired.Add(pair.Key);
            }

            foreach (var type in _expired) Remove(type);
            if (burnDamage > 0f) OnBurnTick?.Invoke(burnDamage);
        }
    }
}
