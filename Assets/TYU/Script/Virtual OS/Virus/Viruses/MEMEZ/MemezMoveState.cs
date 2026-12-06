using SUNFISHH.Scripts.Enemy;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public class MemezMoveState : EnemyState
    {
        private readonly MemezBoss _boss;
        private Vector2 _dest;
        private bool _hasDest;
        private float _waitUntil;

        public MemezMoveState(MemezBoss boss, EnemyStateMachine stateMachine, string animBoolName)
            : base(boss, stateMachine, animBoolName)
        {
            _boss = boss;
        }

        public override void Enter()
        {
            base.Enter();
            _hasDest = false;
        }

        public void ResetDestination()
        {
            _hasDest = false;
            _waitUntil = 0f;
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (_boss.CanAttack && _boss.PerformAttack()) _boss.LastAttackTime = Time.time;

            if (!_hasDest)
            {
                if (Time.time < _waitUntil) return;
                _dest = _boss.RandomPointNearCenter();
                _hasDest = true;
            }

            if (!_boss.MoveToward(_dest)) return;
            _hasDest = false;
            _waitUntil = Time.time + Random.Range(_boss.Data.WanderWaitMin, _boss.Data.WanderWaitMax);
        }
    }
}
