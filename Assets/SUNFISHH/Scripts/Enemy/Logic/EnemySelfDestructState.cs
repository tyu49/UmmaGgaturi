using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 제자리에서 깜빡이다가 범위 피해 후 자폭
    public class EnemySelfDestructState : EnemyState
    {
        private readonly float _fuseTime;
        private readonly Transform _rangeVisual;

        public EnemySelfDestructState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName,
            float fuseTime, Transform rangeVisual)
            : base(enemy, stateMachine, animBoolName)
        {
            _fuseTime = fuseTime;
            _rangeVisual = rangeVisual;
            SetVisual(false);
        }

        public override void Enter()
        {
            base.Enter();
            _enemy.LastAttackTime = Time.time;
        }

        public override void Exit()
        {
            base.Exit();
            SetVisual(false);
        }

        public override void UpdateState()
        {
            base.UpdateState();

            // 터질수록 빠르게 깜빡임
            float t = _fuseTime <= 0f ? 1f : Mathf.Clamp01(ElapsedTime / _fuseTime);
            SetVisual(Mathf.Sin(ElapsedTime * Mathf.Lerp(8f, 40f, t)) > 0f);

            if (t < 1f) return;

            _enemy.PerformAttack();
            _enemy.SelfDestruct();
        }

        private void SetVisual(bool active)
        {
            if (_rangeVisual != null && _rangeVisual.gameObject.activeSelf != active) _rangeVisual.gameObject.SetActive(active);
        }
    }
}
