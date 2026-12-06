using System.Collections.Generic;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.Upgrade;
using TYU.Script;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class MiniBuddyPattern : AbstractBonziPattern
    {
        [SerializeField] private MiniBuddyEnemy buddyPrefab;
        [SerializeField] private int prewarm = 2;

        private PoolManager<AbstractEnemy> _pool;
        private readonly List<AbstractEnemy> _alive = new();

        public override float Cooldown => Settings.MiniCooldown;

        public override void Init(BonziPatternRunner runner)
        {
            base.Init(runner);
            if (buddyPrefab != null && _pool == null)
                _pool = new PoolManager<AbstractEnemy>(buddyPrefab, prewarm, PoolContainer.Get(runner.Boss.transform, "MiniBuddy"));
        }

        public override bool CanUse() => base.CanUse() && _pool != null && Runner.Boss.Range != null
                                         && _alive.Count < Settings.MiniMaxAliveOf(Runner.Danger);

        protected override void Execute()
        {
            var boss = Runner.Boss;
            var range = boss.Range;
            Transform window = range.transform.parent != null ? range.transform.parent : range.transform;
            var player = Runner.Player;

            var enemy = _pool.GetPoolItem();
            enemy.transform.SetParent(window, false);
            enemy.SetDespawnHandler(_pool.Return);
            enemy.Init(range, player != null ? player.transform : null);
            enemy.SetPosition(enemy.ClampInRange((Vector2)boss.transform.position + Random.insideUnitCircle * Settings.MiniSpawnOffset));
            enemy.SetAttackRate(Runner.DamageRate, Runner.CooldownRate);
            enemy.BindTarget(player);
            enemy.Died -= HandleDied;
            enemy.Died += HandleDied;
            _alive.Add(enemy);
            SoundManager.Play(SoundType.BossSummon);
        }

        private void HandleDied(AbstractEnemy enemy)
        {
            enemy.Died -= HandleDied;
            enemy.UnbindTarget(Runner.Player);
            _alive.Remove(enemy);
            if (enemy.KilledByPlayer) EventBus<EnemyKilledEvent>.Publish(new EnemyKilledEvent(enemy));
        }

        public override void ClearSpawned()
        {
            foreach (var enemy in _alive.ToArray())
                if (enemy != null && !enemy.IsDead && enemy.StateMachine != null) enemy.SelfDestruct();
            _alive.RemoveAll(e => e == null);
        }
    }
}
