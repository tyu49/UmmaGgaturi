using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Stage;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezBoss : AbstractEnemy, IStageBoss
    {
        [Header("MEMZ")]
        [SerializeField] private float wanderRadius = 90f; 
        [SerializeField] private float contactRange = 60f;

        private float _hpRate = 1f;
        private MemezMoveState _move;

        public MemezPatternRunner Patterns { get; private set; }
        public float Danger01 { get; private set; }
        
        public float Infection => Mathf.Max(0f, Hp) * _hpRate;
        public float MaxInfection => Data.MaxHp * _hpRate;

        protected override void Awake()
        {
            base.Awake();
            Patterns = GetComponentInChildren<MemezPatternRunner>(true);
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
        
        public void MoveToWindow(BoxCollider2D range)
        {
            Transform window = range.transform.parent != null ? range.transform.parent : range.transform;
            transform.SetParent(window, true);
            transform.SetAsLastSibling();
            ChangeRange(range);
            SetPosition(GetWorldRect(range).center);
            _move?.ResetDestination();
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            _move = new MemezMoveState(this, machine, "Idle");
            machine.AddState(EnemyStateType.Idle, _move);
            machine.AddState(EnemyStateType.Chase, _move);
            machine.AddState(EnemyStateType.Attack, _move);
        }

        public Vector2 RandomPointNearCenter()
        {
            if (Range == null) return transform.position;
            Vector2 center = GetWorldRect(Range).center;
            return ClampInRange(center + Random.insideUnitCircle * wanderRadius);
        }

        public override bool PerformAttack() => TryAttackTarget(contactRange);
        
        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage / _hpRate, hitFrom, false, isCritical);
        }
    }
}
