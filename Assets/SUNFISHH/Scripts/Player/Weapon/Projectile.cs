using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using UnityEngine;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> Actives = new();

        private Vector2 _velocity;
        private float _endTime;
        private float _damage;
        private LayerMask _whatIsTarget;
        private VaccineType _type;
        private EnemyDataSO _source;
        private Rect _bounds;
        private bool _isDead;
        private Action<Projectile> _despawnHandler;

        public bool FromEnemy { get; private set; }
        public float Radius { get; private set; }

        private void OnEnable() => Actives.Add(this);
        private void OnDisable() => Actives.Remove(this);

        public void SetDespawnHandler(Action<Projectile> handler) => _despawnHandler = handler;

        public void Fire(Vector2 velocity, float life, float damage, float radius, LayerMask whatIsTarget,
            VaccineType type, Rect bounds, bool fromEnemy = false, EnemyDataSO source = null)
        {
            _velocity = velocity;
            _endTime = Time.time + life;
            _damage = damage;
            Radius = radius;
            _whatIsTarget = whatIsTarget;
            _type = type;
            _bounds = bounds;
            FromEnemy = fromEnemy;
            _source = source;
            _isDead = false;
        }

        private void Update()
        {
            if (_isDead) return;

            Vector2 pos = (Vector2)transform.position + _velocity * Time.deltaTime;
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);

            if (Time.time >= _endTime || !_bounds.Contains(pos))
            {
                Despawn();
                return;
            }

            var col = Physics2D.OverlapCircle(pos, Radius, _whatIsTarget);
            if (col != null && TryHit(col, pos)) Despawn();
        }

        private bool TryHit(Collider2D col, Vector2 pos)
        {
            Vector2 hitFrom = pos - _velocity.normalized;

            if (FromEnemy)
            {
                if (!col.TryGetComponent(out PlayerAgent player)) return false;
                player.TakeDamage(Mathf.CeilToInt(_damage), hitFrom, _source);
                return true;
            }

            if (!col.TryGetComponent(out AbstractEnemy enemy) || enemy.IsDead) return false;
            AbstractWeapon.DealDamage(enemy, _damage, hitFrom, _type);
            return true;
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
