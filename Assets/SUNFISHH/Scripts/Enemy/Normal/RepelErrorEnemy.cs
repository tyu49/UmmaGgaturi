using SUNFISHH.Scripts.Player;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 반발 오류: 충격파로 피해 + 밀쳐냄
    public class RepelErrorEnemy : AbstractEnemy
    {
        [Header("Wave")]
        [SerializeField] private float waveWindup = 0.5f;
        [SerializeField] private float waveTime = 0.3f;
        [SerializeField] private Transform waveVisual;

        [Header("Push")]
        [SerializeField] private float pushDistance = 120f;
        [SerializeField] private float pushDuration = 0.2f;

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Attack, new EnemyWaveAttackState(this, machine, "Attack", waveWindup, waveTime, waveVisual));
            if (waveVisual != null) waveVisual.gameObject.SetActive(false);
        }

        public override bool PerformAttack()
        {
            if (!base.PerformAttack()) return false;

            if (TargetTrm.TryGetComponent(out PlayerAgent player))
                player.Push(transform.position, pushDistance, pushDuration);
            return true;
        }
    }
}
