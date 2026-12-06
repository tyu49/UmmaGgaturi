using SUNFISHH.Scripts.Stage;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public sealed class BonziBoss : AbstractEnemy, IStageBoss
    {
        private float _hpRate = 1f;

        public BonziPatternRunner Patterns { get; private set; }
        public float Danger01 { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Patterns = GetComponentInChildren<BonziPatternRunner>(true);
        }

        public void Begin(StageContext context, BoxCollider2D range)
        {
            var settings = Patterns != null ? Patterns.Settings : null;
            float danger01 = context.Danger01;
            _hpRate = settings != null ? Mathf.Lerp(1f, settings.MaxHpRate, danger01) : 1f;

            Init(range, context.Player != null ? context.Player.transform : null);
            BindTarget(context.Player);
            SetDangerScale(danger01);
            if (Patterns != null) Patterns.Begin(this, context);
        }

        public void End()
        {
            if (Patterns == null) return;
            Patterns.StopAll();
            Patterns.ClearAll();
        }

        public void SetDangerScale(float danger01)
        {
            Danger01 = Mathf.Clamp01(danger01);
            var settings = Patterns != null ? Patterns.Settings : null;
            if (settings == null) return;
            SetAttackRate(Mathf.Lerp(1f, settings.MaxDamageRate, Danger01), Mathf.Lerp(1f, settings.MinCooldownRate, Danger01));
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            var move = new BonziMoveState(this, machine, "Idle");
            machine.AddState(EnemyStateType.Idle, move);
            machine.AddState(EnemyStateType.Chase, move);
            machine.AddState(EnemyStateType.Attack, move);
        }

        public override bool PerformAttack() => false; // 직접 공격 없음 (패턴 4종만)

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage / _hpRate, hitFrom, false, isCritical);
        }
    }
}
