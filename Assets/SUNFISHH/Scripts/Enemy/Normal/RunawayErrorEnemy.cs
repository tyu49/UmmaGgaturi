using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 폭주 오류: 접근 후 깜빡이다 자폭 (자폭 전에 처치되면 터지지 않음)
    public class RunawayErrorEnemy : AbstractEnemy
    {
        [Header("Self Destruct")]
        [SerializeField] private float fuseTime = 1.5f;
        [SerializeField] private float explodeRadius = 120f;
        [SerializeField] private Transform rangeVisual; // explodeRadius 크기로 맞춰둘 것

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Attack, new EnemySelfDestructState(this, machine, "Attack", fuseTime, rangeVisual));
        }

        public override bool PerformAttack()
        {
            return TryAttackTarget(explodeRadius);
        }

        // 점화 후엔 맞아도 멈추지 않음
        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            bool fusing = StateMachine != null && StateMachine.CurrentType == EnemyStateType.Attack;
            base.TakeDamage(damage, hitFrom, interrupt && !fusing, isCritical);
        }
    }
}
