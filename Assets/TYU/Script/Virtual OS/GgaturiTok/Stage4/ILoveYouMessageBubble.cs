using SUNFISHH.Scripts.Enemy;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    [RequireComponent(typeof(BoxCollider2D), typeof(Image))]
    public sealed class ILoveYouMessageBubble : AbstractEnemy
    {
        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage, hitFrom, interrupt: false, isCritical);
            if (IsDead)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Idle, new WaitingState(this, machine));
        }

        private sealed class WaitingState : EnemyState
        {
            public WaitingState(AbstractEnemy enemy, EnemyStateMachine machine) : base(enemy, machine, "Idle") { }
        }
    }
}
