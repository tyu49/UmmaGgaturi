using SUNFISHH.Scripts.Player.Weapon;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    public class EnemyDashAttackState : EnemyState
    {
        private readonly float _windup;
        private readonly float _dashSpeed;
        private readonly float _dashTime;
        private readonly RectTransform _indicator; // 준비 중 돌진 방향 표시 (없어도 됨)
        private readonly float _indicatorWidth;

        private Vector2 _dashDir;
        private bool _dashStarted;
        private bool _attacked;

        public EnemyDashAttackState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName,
            float windup, float dashSpeed, float dashTime, RectTransform indicator = null, float indicatorWidth = 6f)
            : base(enemy, stateMachine, animBoolName)
        {
            _windup = windup;
            _dashSpeed = dashSpeed;
            _dashTime = dashTime;
            _indicator = indicator;
            _indicatorWidth = indicatorWidth;
            SetIndicator(false);
        }

        public override void Enter()
        {
            base.Enter();
            _dashStarted = false;
            _attacked = false;
            _enemy.LastAttackTime = Time.time;
            if (_enemy.TargetTrm != null) _enemy.FaceTo(_enemy.TargetTrm.position);
        }

        public override void Exit()
        {
            base.Exit();
            SetIndicator(false);
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (ElapsedTime < _windup)
            {
                UpdateIndicator();
                return;
            }

            if (!_dashStarted)
            {
                _dashStarted = true;
                SetIndicator(false);
                Vector2 to = _enemy.TargetTrm != null ? (Vector2)_enemy.TargetTrm.position - (Vector2)_enemy.transform.position : Vector2.zero;
                _dashDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.zero;
            }

            Vector2 next = (Vector2)_enemy.transform.position + _dashDir * (_dashSpeed * _enemy.Status.SpeedMultiplier * Time.deltaTime);
            _enemy.SetPosition(_enemy.ClampInRange(next));

            if (!_attacked && _enemy.PerformAttack()) _attacked = true;

            if (ElapsedTime >= _windup + _dashTime)
                _stateMachine.ChangeState(EnemyStateType.Chase);
        }

        private void UpdateIndicator()
        {
            if (_indicator == null || _enemy.TargetTrm == null) return;

            Vector2 from = _enemy.transform.position;
            Vector2 to = (Vector2)_enemy.TargetTrm.position - from;
            if (to.sqrMagnitude < 0.0001f) return;

            _enemy.FaceTo(_enemy.TargetTrm.position);
            SetIndicator(Mathf.Repeat(ElapsedTime * 8f, 1f) < 0.6f); // 깜빡임
            AbstractWeapon.SetLine(_indicator, from, from + to.normalized * (_dashSpeed * _dashTime), _indicatorWidth);
        }

        private void SetIndicator(bool active)
        {
            if (_indicator != null && _indicator.gameObject.activeSelf != active) _indicator.gameObject.SetActive(active);
        }
    }
}
