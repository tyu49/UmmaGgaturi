using System.Collections.Generic;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class AdPopupPattern : AbstractBonziPattern
    {
        [SerializeField] private AdPopup popupPrefab;
        [SerializeField] private int prewarm = 3;

        private PoolManager<AdPopup> _pool;
        private readonly List<AdPopup> _actives = new();

        public override float Cooldown => Settings.AdCooldown;

        public override void Init(BonziPatternRunner runner)
        {
            base.Init(runner);
            if (popupPrefab != null && _pool == null)
                _pool = new PoolManager<AdPopup>(popupPrefab, prewarm, runner.PopupLayer);
        }

        public override bool CanUse() => base.CanUse() && _pool != null && _actives.Count < Settings.AdMaxActive;

        protected override void Execute()
        {
            int count = Random.Range(Settings.AdCount.x, Settings.AdCount.y + 1);

            for (int i = 0; i < count && _actives.Count < Settings.AdMaxActive; ++i)
            {
                var window = Runner.RandomRange();
                if (window == null) return;

                var popup = _pool.GetPoolItem();
                _actives.Add(popup);
                popup.Show(Runner, BonziPatternRunner.RandomPointIn(window, Vector2.zero), Despawn);
            }
        }

        private void Despawn(AdPopup popup)
        {
            _actives.Remove(popup);
            _pool.Return(popup);
        }

        public override void ClearSpawned()
        {
            foreach (var popup in _actives.ToArray())
                if (popup != null) popup.Close();
            _actives.Clear();
        }
    }
}
