using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.UI;
using UnityEngine;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class CloneUnit : MonoBehaviour
    {
        public static readonly List<CloneUnit> Actives = new();

        [Header("Attack")]
        [SerializeField] private float _attackRange = 400f;
        [SerializeField] private float _attackCool = 0.55f;
        [SerializeField] private float _shotSpeed = 380f;
        [SerializeField] private float _shotLife = 0.9f;
        [SerializeField] private float _shotRadius = 5f;

        [Header("UI")]
        [SerializeField] private RectTransform _hpFill;
        [SerializeField] private BarAnimator _hpBar;

        private BoxCollider2D _range;
        private LayerMask _whatIsEnemy;
        private float _damage;
        private float _nextShotTime;
        private PoolManager<Projectile> _shotPool;
        private Action<CloneUnit> _despawnHandler;

        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public bool IsAlive => Hp > 0f;

        private void OnEnable() => Actives.Add(this);
        private void OnDisable() => Actives.Remove(this);

        public void SetDespawnHandler(Action<CloneUnit> handler) => _despawnHandler = handler;

        public void Init(BoxCollider2D range, LayerMask whatIsEnemy, float damage, float hp, float maxHp, PoolManager<Projectile> shotPool)
        {
            _range = range;
            _whatIsEnemy = whatIsEnemy;
            _damage = damage;
            _shotPool = shotPool;
            MaxHp = maxHp;
            Hp = hp;
            _nextShotTime = Time.time + 0.25f;
            if (_hpBar != null) _hpBar.Snap(Hp / MaxHp);
            else RefreshHpBar();
        }

        private void Update()
        {
            if (!IsAlive) return;
            if (_range == null || !_range.gameObject.activeInHierarchy)
            {
                Despawn();
                return;
            }

            if (Time.time < _nextShotTime) return;

            Rect rect = AbstractAgent.GetWorldRect(_range);
            var target = FindNearest(rect);
            if (target == null) return;

            _nextShotTime = Time.time + _attackCool;
            Shoot(target, rect);
        }

        private AbstractEnemy FindNearest(Rect rect)
        {
            AbstractEnemy nearest = null;
            float bestSqr = float.MaxValue;

            foreach (var col in Physics2D.OverlapCircleAll(transform.position, _attackRange, _whatIsEnemy))
            {
                if (!col.TryGetComponent(out AbstractEnemy enemy) || enemy.IsDead || !enemy.CanBeDamagedBy(VaccineType.Clone)) continue;
                if (!rect.Contains(enemy.transform.position)) continue;

                float sqr = (enemy.transform.position - transform.position).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }

        private void Shoot(AbstractEnemy target, Rect rect)
        {
            if (_shotPool == null) return;

            Vector2 pos = transform.position;
            Vector2 dir = ((Vector2)target.transform.position - pos).normalized;

            var shot = _shotPool.GetPoolItem();
            shot.transform.SetParent(transform.parent, false);
            shot.transform.SetAsLastSibling();
            shot.transform.position = pos + dir * _shotRadius;
            shot.SetDespawnHandler(_shotPool.Return);
            shot.Fire(dir * _shotSpeed, _shotLife, _damage, _shotRadius, _whatIsEnemy, VaccineType.Clone, rect);
            SoundManager.Play(SoundType.WeaponCloneShot);
        }

        public void TakeDamage(float damage)
        {
            if (!IsAlive || damage <= 0f) return;

            Hp = Mathf.Max(0f, Hp - damage);
            RefreshHpBar();
            if (!IsAlive) Despawn();
        }

        private void RefreshHpBar()
        {
            if (_hpBar != null)
            {
                _hpBar.SetValue(MaxHp > 0f ? Hp / MaxHp : 0f);
                return;
            }
            if (_hpFill == null) return;
            _hpFill.anchorMax = new Vector2(MaxHp > 0f ? Hp / MaxHp : 0f, _hpFill.anchorMax.y);
        }

        public void Despawn()
        {
            Hp = 0f;
            if (_despawnHandler != null) _despawnHandler.Invoke(this);
            else Destroy(gameObject);
        }
    }
}
