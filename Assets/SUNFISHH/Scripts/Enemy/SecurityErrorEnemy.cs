using SUNFISHH.Scripts.Status;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    public class SecurityErrorEnemy : AbstractEnemy
    {
        [Header("Wave")]
        [SerializeField] private float waveWindup = 0.6f;
        [SerializeField] private float waveTime = 0.3f;
        [SerializeField] private Transform waveVisual; // 공격 범위(AttackRange) 크기로 맞춰둘 것

        [Header("Slow")]
        [SerializeField] private float slowDuration = 2f;
        [SerializeField, Range(0f, 1f)] private float slowAmount = 0.5f;

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Attack, new EnemyWaveAttackState(this, machine, "Attack", waveWindup, waveTime, waveVisual));
            if (waveVisual != null) waveVisual.gameObject.SetActive(false);
        }

        public override bool PerformAttack()
        {
            if (!base.PerformAttack()) return false;

            if (TargetTrm.TryGetComponent(out StatusEffectModule status))
                status.Apply(StatusType.Slow, slowDuration, slowAmount);
            return true;
        }
    }
}
