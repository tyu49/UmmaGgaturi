using System.Collections.Generic;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class HeyShockwavePattern : AbstractBonziPattern
    {
        [SerializeField] private HeyShockwave wavePrefab;
        [SerializeField] private int prewarm = 1;

        private PoolManager<HeyShockwave> _pool;
        private readonly List<HeyShockwave> _actives = new();

        public override float Cooldown => Settings.HeyCooldown;

        public override void Init(BonziPatternRunner runner)
        {
            base.Init(runner);
            if (wavePrefab != null && _pool == null)
                _pool = new PoolManager<HeyShockwave>(wavePrefab, prewarm, runner.EffectLayer);
        }

        public override bool CanUse() => base.CanUse() && _pool != null && Runner.Player != null;

        protected override void Execute()
        {
            Vector2 from = Runner.Boss.transform.position;
            Vector2 to = (Vector2)Runner.Player.transform.position - from;
            Vector2 dir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.left;
            Vector2 target = from + dir * Mathf.Min(Settings.HeyFlyDistance, to.magnitude);

            var wave = _pool.GetPoolItem();
            _actives.Add(wave);
            wave.Begin(Runner, from, target, Despawn);
        }

        private void Despawn(HeyShockwave wave)
        {
            _actives.Remove(wave);
            _pool.Return(wave);
        }

        public override void ClearSpawned()
        {
            foreach (var wave in _actives.ToArray())
                if (wave != null) wave.End();
            _actives.Clear();
        }
    }
}
