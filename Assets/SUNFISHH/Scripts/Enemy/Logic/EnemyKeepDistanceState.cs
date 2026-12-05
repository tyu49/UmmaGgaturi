using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 플레이어와 일정 거리를 유지하며 공격 (가까우면 물러남)
    public class EnemyKeepDistanceState : EnemyState
    {
        private readonly float _keepDistance;
        private readonly float _margin;

        public EnemyKeepDistanceState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName,
            float keepDistance, float margin)
            : base(enemy, stateMachine, animBoolName)
        {
            _keepDistance = keepDistance;
            _margin = margin;
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (_enemy.ShouldLoseTarget())
            {
                _stateMachine.ChangeState(EnemyStateType.Idle);
                return;
            }

            Vector2 pos = _enemy.transform.position;
            Vector2 target = _enemy.TargetTrm.position;
            float dist = _enemy.DistanceToTarget();

            if (dist < _keepDistance - _margin)
            {
                Vector2 away = dist > 0.01f ? (pos - target) / dist : Random.insideUnitCircle.normalized;
                _enemy.MoveToward(pos + away * _margin);
            }
            else if (dist > _keepDistance + _margin)
            {
                _enemy.MoveToward(target);
            }

            _enemy.FaceTo(target);

            if (dist <= _enemy.Data.AttackRange && _enemy.CanAttack)
                _stateMachine.ChangeState(EnemyStateType.Attack);
        }
    }
}
