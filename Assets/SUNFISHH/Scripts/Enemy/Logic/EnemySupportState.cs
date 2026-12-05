using System.Collections.Generic;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 플레이어 대신 아군 근처에 머물며 주기적으로 지원 (PerformAttack = 지원 행동)
    public class EnemySupportState : EnemyState
    {
        private readonly float _searchRadius;
        private readonly float _followDistance;
        private readonly List<AbstractEnemy> _allies = new();

        private Vector2 _wanderDest;
        private bool _hasWanderDest;
        private float _waitUntil;

        public EnemySupportState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName,
            float searchRadius, float followDistance)
            : base(enemy, stateMachine, animBoolName)
        {
            _searchRadius = searchRadius;
            _followDistance = followDistance;
        }

        public override void Enter()
        {
            base.Enter();
            _hasWanderDest = false;
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (_enemy.CanAttack)
            {
                _enemy.LastAttackTime = Time.time;
                _enemy.PerformAttack();
            }

            AbstractEnemy ally = FindNearestAlly();
            if (ally != null)
            {
                _hasWanderDest = false;
                if (Vector2.Distance(_enemy.transform.position, ally.transform.position) > _followDistance)
                    _enemy.MoveToward(ally.transform.position);
                return;
            }

            Wander();
        }

        private AbstractEnemy FindNearestAlly()
        {
            _enemy.FindAllies(_searchRadius, _allies);

            AbstractEnemy best = null;
            float bestSqr = float.MaxValue;
            foreach (var ally in _allies)
            {
                float sqr = (ally.transform.position - _enemy.transform.position).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = ally;
            }
            return best;
        }

        private void Wander()
        {
            if (!_hasWanderDest)
            {
                if (Time.time < _waitUntil) return;
                _wanderDest = _enemy.RandomPointInRange();
                _hasWanderDest = true;
            }

            if (!_enemy.MoveToward(_wanderDest)) return;
            _hasWanderDest = false;
            _waitUntil = Time.time + Random.Range(_enemy.Data.WanderWaitMin, _enemy.Data.WanderWaitMax);
        }
    }
}
