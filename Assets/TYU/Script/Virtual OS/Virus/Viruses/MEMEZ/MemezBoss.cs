using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class MemezBoss : AbstractEnemy
    {
        private CircleCollider2D _hitbox;
        private float _healthMultiplier = 1f;

        public float Infection => Mathf.Max(0f, Hp) * _healthMultiplier;
        public float MaxInfection => Data.MaxHp * _healthMultiplier;

        protected override void Awake()
        {
            base.Awake();
            _hitbox = GetComponent<CircleCollider2D>();
        }

        public void Begin(BoxCollider2D range, PlayerAgent player, float healthMultiplier)
        {
            _healthMultiplier = Mathf.Max(1f, healthMultiplier);
            Init(range, player.transform);
        }

        protected override void Update()
        {
            if (Range == null || IsDead)
                return;

            _hitbox.enabled = !AbstractWindow.IsBlockedBy(Range.GetComponentInParent<AbstractWindow>());
            SetPosition(ClampInRange(AbstractAgent.GetWorldRect(Range).center));
        }

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage / _healthMultiplier, hitFrom, false, isCritical);
        }
    }
}
