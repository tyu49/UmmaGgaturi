using System.Collections.Generic;
using SUNFISHH.Scripts.Feedback;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 공격하지 않고 아군 근처에 머물며 공격 간격마다 지원
    public abstract class AbstractSupportEnemy : AbstractEnemy
    {
        [Header("Support")]
        [SerializeField] private float supportRadius = 150f;
        [SerializeField] private float searchRadius = 600f; // 따라갈 아군 찾는 범위
        [SerializeField] private float followDistance = 80f;
        [SerializeField] private RingPulse supportRing; // 지원할 때 퍼지는 원

        private readonly List<AbstractEnemy> _allies = new();

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            var support = new EnemySupportState(this, machine, "Idle", searchRadius, followDistance);
            machine.AddState(EnemyStateType.Idle, support);
            machine.AddState(EnemyStateType.Chase, support);
        }

        public override bool PerformAttack()
        {
            bool done = false;
            FindAllies(supportRadius, _allies);
            foreach (var ally in _allies)
            {
                if (!CanSupport(ally)) continue;
                Support(ally);
                done = true;
            }

            if (done && supportRing != null) supportRing.Play(supportRadius);
            return done;
        }

        protected virtual bool CanSupport(AbstractEnemy ally) => true;
        protected abstract void Support(AbstractEnemy ally);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, supportRadius);
        }
    }
}
