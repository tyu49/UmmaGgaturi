using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    // 창 안을 천천히 배회
    public class BonziMoveState : EnemyState
    {
        private readonly BonziBoss _boss;
        private Vector2 _dest;
        private bool _hasDest;
        private float _waitUntil;

        public BonziMoveState(BonziBoss boss, EnemyStateMachine stateMachine, string animBoolName)
            : base(boss, stateMachine, animBoolName)
        {
            _boss = boss;
        }

        public override void Enter()
        {
            base.Enter();
            _hasDest = false;
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (!_hasDest)
            {
                if (Time.time < _waitUntil) return;
                _dest = _boss.RandomPointInRange();
                _hasDest = true;
            }

            if (!_boss.MoveToward(_dest)) return;
            _hasDest = false;
            _waitUntil = Time.time + Random.Range(_boss.Data.WanderWaitMin, _boss.Data.WanderWaitMax);
        }
    }
}
