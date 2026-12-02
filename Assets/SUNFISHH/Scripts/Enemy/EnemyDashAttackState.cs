using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    public class EnemyDashAttackState : EnemyState
    {
        private readonly float _windup;
        private readonly float _dashSpeed;
        private readonly float _dashTime;

        private Vector2 _dashDir;
        private bool _dashStarted;
        private bool _attacked;

        public EnemyDashAttackState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName,
            float windup, float dashSpeed, float dashTime)
            : base(enemy, stateMachine, animBoolName)
        {
            _windup = windup;
            _dashSpeed = dashSpeed;
            _dashTime = dashTime;
        }

        public override void Enter()
        {
            base.Enter();
            _dashStarted = false;
            _attacked = false;
            _enemy.LastAttackTime = Time.time;
            if (_enemy.TargetTrm != null) _enemy.FaceTo(_enemy.TargetTrm.position);
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (ElapsedTime < _windup) return;

            if (!_dashStarted)
            {
                _dashStarted = true;
                Vector2 to = _enemy.TargetTrm != null ? (Vector2)_enemy.TargetTrm.position - (Vector2)_enemy.transform.position : Vector2.zero;
                _dashDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.zero;
            }

            Vector2 next = (Vector2)_enemy.transform.position + _dashDir * (_dashSpeed * _enemy.Status.SpeedMultiplier * Time.deltaTime);
            _enemy.SetPosition(_enemy.ClampInRange(next));

            if (!_attacked && _enemy.PerformAttack()) _attacked = true;

            if (ElapsedTime >= _windup + _dashTime)
                _stateMachine.ChangeState(EnemyStateType.Chase);
        }
    }
}
