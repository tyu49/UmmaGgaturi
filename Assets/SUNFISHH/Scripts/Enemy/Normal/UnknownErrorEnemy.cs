using System.Collections.Generic;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 미확인 오류: 거리 유지 후 투사체
    public class UnknownErrorEnemy : AbstractEnemy
    {
        [Header("Keep Distance")]
        [SerializeField] private float keepDistance = 250f;
        [SerializeField] private float distanceMargin = 30f;

        [Header("Projectile")]
        [SerializeField] private Projectile shotPrefab;
        [SerializeField] private float shotSpeed = 400f;
        [SerializeField] private float shotLife = 2f;
        [SerializeField] private float shotRadius = 8f;
        [SerializeField] private LayerMask whatIsPlayer = 1 << 5;

        private static readonly Dictionary<Projectile, PoolManager<Projectile>> _pools = new();
        private static Transform _container;

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Chase, new EnemyKeepDistanceState(this, machine, "Chase", keepDistance, distanceMargin));
        }

        public override bool PerformAttack()
        {
            if (TargetTrm == null || !IsInMyWindow(TargetTrm.position)) return false;

            var pool = GetPool();
            if (pool == null) return false;

            Vector2 pos = transform.position;
            Vector2 to = (Vector2)TargetTrm.position - pos;
            Vector2 dir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.right;

            var shot = pool.GetPoolItem();
            shot.transform.SetParent(transform.parent, false);
            shot.transform.SetAsLastSibling();
            shot.transform.position = pos + dir * shotRadius;
            shot.SetDespawnHandler(pool.Return);
            shot.Fire(dir * shotSpeed, shotLife, AttackDamage, shotRadius, whatIsPlayer, VaccineType.None, GetWorldRect(Range), true);
            return true;
        }

        private PoolManager<Projectile> GetPool()
        {
            if (shotPrefab == null)
            {
                Debug.LogWarning($"[{name}] shotPrefab이 비어있음");
                return null;
            }

            // 씬이 바뀌어 컨테이너가 사라졌으면 풀을 새로 만듦
            if (_container == null)
            {
                _pools.Clear();
                _container = PoolContainer.Get(transform, "EnemyShot");
            }

            if (!_pools.TryGetValue(shotPrefab, out var pool))
            {
                pool = new PoolManager<Projectile>(shotPrefab, 4, _container);
                _pools.Add(shotPrefab, pool);
            }
            return pool;
        }
    }
}
