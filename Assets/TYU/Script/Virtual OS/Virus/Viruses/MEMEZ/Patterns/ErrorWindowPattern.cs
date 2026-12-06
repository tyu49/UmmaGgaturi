using System.Collections.Generic;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public class ErrorWindowPattern : AbstractMemezPattern
    {
        [SerializeField] private ErrorPopup popupPrefab;
        [SerializeField] private int prewarm = 3;

        private PoolManager<ErrorPopup> _pool;
        private readonly List<ErrorPopup> _actives = new();

        public override float Cooldown => Settings.ErrorCooldown;

        public override void Init(MemezPatternRunner runner)
        {
            base.Init(runner);
            if (popupPrefab != null && _pool == null)
                _pool = new PoolManager<ErrorPopup>(popupPrefab, prewarm, runner.PopupLayer);
        }

        public override bool CanUse() => base.CanUse() && _pool != null && _actives.Count < Settings.ErrorMaxActive;

        protected override void Execute()
        {
            Vector2Int range = Runner.Danger >= Settings.ErrorHighDanger ? Settings.ErrorHighCount : Settings.ErrorCount;
            int count = Random.Range(range.x, range.y + 1);

            for (int i = 0; i < count && _actives.Count < Settings.ErrorMaxActive; ++i)
            {
                var window = Runner.RandomRange();
                if (window == null) return;

                var popup = _pool.GetPoolItem();
                _actives.Add(popup);
                popup.Show(Runner, MemezPatternRunner.RandomPointIn(window, Vector2.zero), Despawn);
            }
        }

        private void Despawn(ErrorPopup popup)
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
