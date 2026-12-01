using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    public class EnemyWaveAttackState : EnemyState
    {
        private readonly float _windup;
        private readonly float _waveTime;
        private readonly Transform _waveVisual;

        private bool _attacked;

        public EnemyWaveAttackState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName,
            float windup, float waveTime, Transform waveVisual)
            : base(enemy, stateMachine, animBoolName)
        {
            _windup = windup;
            _waveTime = waveTime;
            _waveVisual = waveVisual;
        }

        public override void Enter()
        {
            base.Enter();
            _attacked = false;
            _enemy.LastAttackTime = Time.time;
            if (_enemy.TargetTrm != null) _enemy.FaceTo(_enemy.TargetTrm.position);
        }

        public override void Exit()
        {
            base.Exit();
            if (_waveVisual != null) _waveVisual.gameObject.SetActive(false);
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (ElapsedTime < _windup) return;

            if (!_attacked)
            {
                _attacked = true;
                _enemy.PerformAttack();
                if (_waveVisual != null) _waveVisual.gameObject.SetActive(true);
            }

            float t = _waveTime <= 0f ? 1f : Mathf.Clamp01((ElapsedTime - _windup) / _waveTime);
            if (_waveVisual != null) _waveVisual.localScale = Vector3.one * t;

            if (t >= 1f)
                _stateMachine.ChangeState(EnemyStateType.Chase);
        }
    }
}
