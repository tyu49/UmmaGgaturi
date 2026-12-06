using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Status;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage.Objects
{
    // 폴더: 이동 방해 장애물. 투사체는 통과, 지정 백신으로만 파괴
    [RequireComponent(typeof(BlockingArea))]
    public class FolderObstacle : AbstractEnemy
    {
        [SerializeField] private List<VaccineType> damageTypes = new() { VaccineType.Scanner };

        public BlockingArea Blocking { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Blocking = GetComponent<BlockingArea>();
        }

        private void OnEnable() => Status.OnApplied += HandleStatusApplied;
        private void OnDisable() => Status.OnApplied -= HandleStatusApplied;

        // 방화벽 화상도 지정 백신이 아니면 무시
        private void HandleStatusApplied(StatusType type)
        {
            if (type == StatusType.Burn && !damageTypes.Contains(VaccineType.Firewall)) Status.Remove(StatusType.Burn);
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            var stay = new StayState(this, machine, "Idle");
            machine.AddState(EnemyStateType.Idle, stay);
            machine.AddState(EnemyStateType.Chase, stay);
            machine.AddState(EnemyStateType.Attack, stay);
            machine.AddState(EnemyStateType.Hit, stay);
        }

        public void Place(BoxCollider2D range, Vector2 pos, Vector2 size)
        {
            Init(range, null);
            SetPosition(pos);
            Blocking.OwnerRange = range;
            Blocking.Size = size;
        }

        public override bool CanBeDamagedBy(VaccineType type) => damageTypes.Contains(type);

        public override bool PerformAttack() => false;

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage, hitFrom, false, isCritical);
        }

        private class StayState : EnemyState
        {
            public StayState(AbstractEnemy enemy, EnemyStateMachine stateMachine, string animBoolName)
                : base(enemy, stateMachine, animBoolName)
            {
            }
        }
    }
}
