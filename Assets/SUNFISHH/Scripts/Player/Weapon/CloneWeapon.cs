using System.Collections.Generic;
using SUNFISHH.Scripts.System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SUNFISHH.Scripts.Player.Weapon
{
    // 분신: 클릭 위치에 설치. 최대치면 가장 오래된 분신을 교체하고 HP 계승
    public class CloneWeapon : AbstractWeapon
    {
        [SerializeField] private CloneUnit _clonePrefab;
        [SerializeField] private Projectile _shotPrefab;
        [SerializeField] private int _maxCount = 3;
        [SerializeField] private float _cloneMaxHp = 5f;
        [SerializeField] private int _shotPrewarm = 6;

        private readonly List<CloneUnit> _clones = new();
        private PoolManager<CloneUnit> _clonePool;
        private PoolManager<Projectile> _shotPool;

        public override VaccineType Type => VaccineType.Clone;

        public override void TryAttack(int attackPower) { }

        public override void OnAttackPressed(int attackPower)
        {
            if (!TryGetRangeRect(out Rect rect) || !EnsurePool()) return;

            _clones.RemoveAll(c => c == null || !c.IsAlive);

            float hp = _cloneMaxHp;
            if (_clones.Count >= _maxCount)
            {
                var oldest = _clones[0];
                _clones.RemoveAt(0);
                hp = Mathf.Clamp(oldest.Hp, 1f, _cloneMaxHp);
                oldest.Despawn();
            }

            Transform range = _owner.CurRange.transform;
            Vector2 pos = _owner.ClampInRect(rect, Mouse.current.position.ReadValue());

            var clone = _clonePool.GetPoolItem();
            clone.transform.SetParent(range.parent != null ? range.parent : range, false);
            clone.transform.SetAsLastSibling();
            clone.transform.position = new Vector3(pos.x, pos.y, clone.transform.position.z);
            clone.SetDespawnHandler(_clonePool.Return);
            clone.Init(_owner.CurRange, _whatIsEnemy, attackPower * _bonusAttackPower, hp, _cloneMaxHp, _shotPool);
            _clones.Add(clone);
        }

        private bool EnsurePool()
        {
            if (_clonePool != null) return true;
            if (_clonePrefab == null || _shotPrefab == null)
            {
                Debug.LogWarning($"[{name}] CloneWeapon: 분신/총알 프리팹이 비어있음");
                return false;
            }

            _clonePool = new PoolManager<CloneUnit>(_clonePrefab, _maxCount, PoolContainer.Get(transform, "Clone"));
            _shotPool = new PoolManager<Projectile>(_shotPrefab, _shotPrewarm, PoolContainer.Get(transform, "CloneShot"));
            return true;
        }
    }
}
